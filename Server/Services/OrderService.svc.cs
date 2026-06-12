using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Driver;
using Server.Contracts;
using Server.Database;
using Server.DTOs;
using Server.Helpers;
using Server.Models;

namespace Server.Services
{
    public class OrderService : IOrderService
    {
        private readonly MongoContext _db = new MongoContext();
        private static readonly object RandomLock = new object();
        private static readonly Random Random = new Random();

        public async Task<OrderActionResponse> CreateOrderAsync(CreateOrderRequest request)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var admin = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(admin, "admin");

                if (request == null ||
                    (string.IsNullOrWhiteSpace(request.SupplierId) &&
                     string.IsNullOrWhiteSpace(request.SupplierEmail) &&
                     string.IsNullOrWhiteSpace(request.SupplierName)) ||
                    request.OrderItems == null ||
                    request.OrderItems.Count == 0)
                {
                    return new OrderActionResponse { Success = false, Message = "supplierId and orderItems are required." };
                }

                User supplier = null;
                if (!string.IsNullOrWhiteSpace(request.SupplierId))
                {
                    supplier = await _db.Users.Find(u => u.Id == request.SupplierId).FirstOrDefaultAsync();
                }
                else if (!string.IsNullOrWhiteSpace(request.SupplierEmail))
                {
                    var normalizedEmail = request.SupplierEmail.Trim().ToLowerInvariant();
                    supplier = await _db.Users.Find(u => u.Email.ToLower() == normalizedEmail && u.Role == "supplier").FirstOrDefaultAsync();
                }
                else if (!string.IsNullOrWhiteSpace(request.SupplierName))
                {
                    var nameFilter = Builders<User>.Filter.Regex(
                        u => u.Name,
                        new BsonRegularExpression("^" + EscapeRegex(request.SupplierName.Trim()) + "$", "i"));
                    var roleFilter = Builders<User>.Filter.Eq(u => u.Role, "supplier");
                    supplier = await _db.Users.Find(roleFilter & nameFilter).FirstOrDefaultAsync();
                }

                if (supplier == null || !string.Equals(supplier.Role, "supplier", StringComparison.OrdinalIgnoreCase))
                {
                    return new OrderActionResponse { Success = false, Message = "Supplier account not found." };
                }

                if (!supplier.IsActive)
                {
                    return new OrderActionResponse { Success = false, Message = "Supplier account is deactivated." };
                }

                var normalizedItems = new List<OrderItem>();
                foreach (var item in request.OrderItems)
                {
                    var title = item?.Title?.Trim() ?? string.Empty;
                    var author = item?.Author?.Trim() ?? string.Empty;
                    var requestedQuantity = item?.RequestedQuantity ?? 0;

                    if (string.IsNullOrWhiteSpace(title) ||
                        string.IsNullOrWhiteSpace(author) ||
                        requestedQuantity < 1)
                    {
                        return new OrderActionResponse
                        {
                            Success = false,
                            Message = "Each order item must include title, author, and requestedQuantity >= 1."
                        };
                    }

                    normalizedItems.Add(new OrderItem
                    {
                        Title = title,
                        Author = author,
                        RequestedQuantity = requestedQuantity,
                        AvailableQuantity = 0,
                        PricePerUnit = 0,
                        ItemStatus = "PENDING",
                        Note = string.Empty
                    });
                }

                var order = new Order
                {
                    SupplierId = supplier.Id,
                    Status = "PENDING",
                    OrderItems = normalizedItems,
                    PayableTotal = 0,
                    CreatedByAdmin = new ActorSnapshot
                    {
                        Id = admin?.Id,
                        Name = admin?.Name,
                        Role = admin?.Role,
                        Email = admin?.Email
                    },
                    SupplierSnapshot = new ActorSnapshot
                    {
                        Id = supplier.Id,
                        Name = supplier.Name,
                        Role = supplier.Role,
                        Email = supplier.Email
                    },
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _db.Orders.InsertOneAsync(order);
                await ActivityLogger.LogAsync(_db, "CREATE_ORDER", "order", "Order", order.Id, admin);

                return new OrderActionResponse
                {
                    Success = true,
                    Message = "Order created successfully.",
                    Order = order
                };
            }
            catch (Exception ex)
            {
                return new OrderActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<OrderListResponse> GetOrdersForAdminAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin");

                var list = await _db.Orders.Find(_ => true).SortByDescending(o => o.CreatedAt).ToListAsync();
                return new OrderListResponse { Success = true, Orders = list };
            }
            catch (Exception ex)
            {
                return new OrderListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<OrderListResponse> GetAssignedOrdersForSupplierAsync()
        {
            try
            {
                var supplierId = AuthValidator.ValidateAndGetUserId();
                var list = await _db.Orders.Find(o => o.SupplierId == supplierId).SortByDescending(o => o.CreatedAt).ToListAsync();
                return new OrderListResponse { Success = true, Orders = list };
            }
            catch (Exception ex)
            {
                return new OrderListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<OrderActionResponse> ProcessOrderBySupplierAsync(ProcessOrderRequest request)
        {
            try
            {
                var supplierId = AuthValidator.ValidateAndGetUserId();

                if (request == null || string.IsNullOrWhiteSpace(request.OrderId))
                {
                    return new OrderActionResponse { Success = false, Message = "orderId is required." };
                }

                var order = await _db.Orders.Find(o => o.Id == request.OrderId).FirstOrDefaultAsync();
                if (order == null)
                {
                    return new OrderActionResponse { Success = false, Message = "Order not found." };
                }

                if (order.SupplierId != supplierId)
                {
                    return new OrderActionResponse { Success = false, Message = "You are not authorized to process this order." };
                }

                if (order.Status != "PENDING")
                {
                    return new OrderActionResponse { Success = false, Message = "Only pending orders can be processed by supplier." };
                }

                if (request.OrderItems == null || request.OrderItems.Count == 0)
                {
                    return new OrderActionResponse { Success = false, Message = "orderItems are required." };
                }

                var incomingMap = new Dictionary<string, OrderItem>();
                foreach (var incoming in request.OrderItems)
                {
                    var title = incoming?.Title?.Trim() ?? string.Empty;
                    var author = incoming?.Author?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(author))
                    {
                        continue;
                    }

                    incomingMap[BuildOrderItemKey(title, author)] = incoming;
                }

                var processedItems = new List<OrderItem>();
                foreach (var existing in order.OrderItems ?? new List<OrderItem>())
                {
                    var key = BuildOrderItemKey(existing.Title, existing.Author);
                    if (!incomingMap.TryGetValue(key, out var incoming))
                    {
                        processedItems.Add(new OrderItem
                        {
                            Title = existing.Title,
                            Author = existing.Author,
                            RequestedQuantity = existing.RequestedQuantity,
                            AvailableQuantity = 0,
                            PricePerUnit = 0,
                            ItemStatus = "UNAVAILABLE",
                            Note = existing.Note ?? string.Empty
                        });
                        continue;
                    }

                    if (incoming.PricePerUnit < 0)
                    {
                        return new OrderActionResponse
                        {
                            Success = false,
                            Message = $"Invalid price for \"{existing.Title}\". Price must be a non-negative number."
                        };
                    }

                    if (incoming.AvailableQuantity < 0)
                    {
                        return new OrderActionResponse
                        {
                            Success = false,
                            Message = $"Invalid available quantity for \"{existing.Title}\". Quantity must be a non-negative number."
                        };
                    }

                    var boundedAvailable = Math.Min(existing.RequestedQuantity, incoming.AvailableQuantity);
                    var normalizedPrice = Round2(incoming.PricePerUnit);

                    processedItems.Add(new OrderItem
                    {
                        Title = existing.Title,
                        Author = existing.Author,
                        RequestedQuantity = existing.RequestedQuantity,
                        AvailableQuantity = boundedAvailable,
                        PricePerUnit = normalizedPrice,
                        ItemStatus = boundedAvailable > 0 ? "AVAILABLE" : "UNAVAILABLE",
                        Note = incoming.Note?.Trim() ?? string.Empty
                    });
                }

                var processedAt = DateTime.UtcNow;
                var payableTotal = CalculatePayableTotal(processedItems);
                var update = Builders<Order>.Update
                    .Set(o => o.Status, "PROCESSED")
                    .Set(o => o.OrderItems, processedItems)
                    .Set(o => o.PayableTotal, payableTotal)
                    .Set(o => o.ProcessedAt, processedAt)
                    .Set(o => o.UpdatedAt, processedAt);

                await _db.Orders.UpdateOneAsync(o => o.Id == request.OrderId, update);
                order.Status = "PROCESSED";
                order.OrderItems = processedItems;
                order.PayableTotal = payableTotal;
                order.ProcessedAt = processedAt;
                order.UpdatedAt = processedAt;

                var supplierUser = await _db.Users.Find(u => u.Id == supplierId).FirstOrDefaultAsync();
                await ActivityLogger.LogAsync(_db, "PROCESS_ORDER_BY_SUPPLIER", "order", "Order", order.Id, supplierUser);

                return new OrderActionResponse
                {
                    Success = true,
                    Message = "Order processed successfully.",
                    Order = order
                };
            }
            catch (Exception ex)
            {
                return new OrderActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<OrderActionResponse> MarkOrderDeliveredAsync(MarkOrderDeliveredRequest request)
        {
            try
            {
                var supplierId = AuthValidator.ValidateAndGetUserId();

                if (request == null || string.IsNullOrWhiteSpace(request.OrderId))
                {
                    return new OrderActionResponse { Success = false, Message = "orderId is required." };
                }

                var order = await _db.Orders.Find(o => o.Id == request.OrderId).FirstOrDefaultAsync();
                if (order == null)
                {
                    return new OrderActionResponse { Success = false, Message = "Order not found." };
                }

                if (order.SupplierId != supplierId)
                {
                    return new OrderActionResponse { Success = false, Message = "You are not authorized to update this order." };
                }

                if (order.Status != "PROCESSED")
                {
                    return new OrderActionResponse { Success = false, Message = "Only processed orders can be marked delivered." };
                }

                var deliveredAt = DateTime.UtcNow;
                var update = Builders<Order>.Update
                    .Set(o => o.Status, "DELIVERED")
                    .Set(o => o.DeliveredAt, deliveredAt)
                    .Set(o => o.UpdatedAt, deliveredAt);

                await _db.Orders.UpdateOneAsync(o => o.Id == request.OrderId, update);
                order.Status = "DELIVERED";
                order.DeliveredAt = deliveredAt;
                order.UpdatedAt = deliveredAt;

                var supplierUser = await _db.Users.Find(u => u.Id == supplierId).FirstOrDefaultAsync();
                await ActivityLogger.LogAsync(_db, "MARK_ORDER_DELIVERED", "order", "Order", order.Id, supplierUser);

                return new OrderActionResponse
                {
                    Success = true,
                    Message = "Order marked as delivered.",
                    Order = order
                };
            }
            catch (Exception ex)
            {
                return new OrderActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<OrderActionResponse> ConfirmOrderByAdminAsync(ConfirmOrderRequest request)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var admin = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(admin, "admin");

                if (request == null || string.IsNullOrWhiteSpace(request.OrderId))
                {
                    return new OrderActionResponse { Success = false, Message = "orderId is required." };
                }

                var order = await _db.Orders.Find(o => o.Id == request.OrderId).FirstOrDefaultAsync();
                if (order == null)
                {
                    return new OrderActionResponse { Success = false, Message = "Order not found." };
                }

                if (order.Status != "DELIVERED")
                {
                    return new OrderActionResponse { Success = false, Message = "Only delivered orders can be confirmed." };
                }

                foreach (var item in order.OrderItems ?? new List<OrderItem>())
                {
                    var quantity = Math.Max(0, item.AvailableQuantity);
                    if (quantity <= 0 || string.Equals(item.ItemStatus, "UNAVAILABLE", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var existingBook = await FindBookByTitleAuthorAsync(item.Title, item.Author);
                    var supplierPrice = Math.Max(0, item.PricePerUnit);
                    string bookId;

                    if (existingBook != null)
                    {
                        if (supplierPrice > 0)
                        {
                            existingBook.Price = Round2((existingBook.Price + supplierPrice) / 2);
                        }

                        existingBook.UpdatedBy = new BookActor
                        {
                            Id = admin?.Id,
                            Name = admin?.Name,
                            Role = admin?.Role
                        };
                        existingBook.UpdatedAt = DateTime.UtcNow;

                        await _db.Books.ReplaceOneAsync(b => b.Id == existingBook.Id, existingBook);
                        bookId = existingBook.Id;
                    }
                    else
                    {
                        var isbn = await EnsureUniqueIsbnAsync();
                        var now = DateTime.UtcNow;
                        var newBook = new Book
                        {
                            Title = item.Title,
                            Author = item.Author,
                            Isbn = isbn,
                            Price = supplierPrice,
                            CreatedBy = new BookActor
                            {
                                Id = admin?.Id,
                                Name = admin?.Name,
                                Role = admin?.Role
                            },
                            UpdatedBy = new BookActor
                            {
                                Id = admin?.Id,
                                Name = admin?.Name,
                                Role = admin?.Role
                            },
                            CreatedAt = now,
                            UpdatedAt = now
                        };

                        await _db.Books.InsertOneAsync(newBook);
                        bookId = newBook.Id;
                    }

                    await CreateCopiesForBookAsync(bookId, quantity);
                }

                foreach (var item in order.OrderItems ?? new List<OrderItem>())
                {
                    if (string.Equals(item.ItemStatus, "AVAILABLE", StringComparison.OrdinalIgnoreCase))
                    {
                        item.ItemStatus = "CONFIRMED";
                    }
                }

                var confirmedAt = DateTime.UtcNow;
                var update = Builders<Order>.Update
                    .Set(o => o.Status, "CONFIRMED")
                    .Set(o => o.OrderItems, order.OrderItems)
                    .Set(o => o.ConfirmedAt, confirmedAt)
                    .Set(o => o.UpdatedAt, confirmedAt);

                await _db.Orders.UpdateOneAsync(o => o.Id == request.OrderId, update);
                order.Status = "CONFIRMED";
                order.ConfirmedAt = confirmedAt;
                order.UpdatedAt = confirmedAt;

                await ActivityLogger.LogAsync(_db, "CONFIRM_ORDER", "order", "Order", order.Id, admin);

                return new OrderActionResponse
                {
                    Success = true,
                    Message = "Order confirmed successfully.",
                    Order = order
                };
            }
            catch (Exception ex)
            {
                return new OrderActionResponse { Success = false, Message = ex.Message };
            }
        }

        private async Task<Book> FindBookByTitleAuthorAsync(string title, string author)
        {
            var titleFilter = Builders<Book>.Filter.Regex(
                b => b.Title,
                new BsonRegularExpression("^" + EscapeRegex(title?.Trim() ?? string.Empty) + "$", "i"));
            var authorFilter = Builders<Book>.Filter.Regex(
                b => b.Author,
                new BsonRegularExpression("^" + EscapeRegex(author?.Trim() ?? string.Empty) + "$", "i"));

            return await _db.Books.Find(titleFilter & authorFilter).FirstOrDefaultAsync();
        }

        private async Task<string> EnsureUniqueIsbnAsync()
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var isbn = GenerateIsbn13();
                var existing = await _db.Books.Find(b => b.Isbn == isbn).FirstOrDefaultAsync();
                if (existing == null)
                {
                    return isbn;
                }
            }

            throw new InvalidOperationException("Unable to generate a unique ISBN.");
        }

        private async Task<string> EnsureUniqueCopyCodeAsync(string bookId)
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var copyCode = GenerateCopyCode(bookId);
                var existing = await _db.Copies.Find(c => c.CopyCode == copyCode).FirstOrDefaultAsync();
                if (existing == null)
                {
                    return copyCode;
                }
            }

            throw new InvalidOperationException("Unable to generate a unique copy code.");
        }

        private async Task CreateCopiesForBookAsync(string bookId, int count)
        {
            if (count <= 0)
            {
                return;
            }

            var copies = new List<Copy>();
            for (var index = 0; index < count; index++)
            {
                var copyCode = await EnsureUniqueCopyCodeAsync(bookId);
                copies.Add(new Copy
                {
                    BookId = bookId,
                    CopyCode = copyCode,
                    ConditionLevel = 4,
                    Status = "AVAILABLE",
                    Section = "NOT_ASSIGNED",
                    ShelfNo = "NOT_ASSIGNED"
                });
            }

            await _db.Copies.InsertManyAsync(copies);
        }

        private static string BuildOrderItemKey(string title, string author)
        {
            return $"{title?.Trim().ToLowerInvariant()}__{author?.Trim().ToLowerInvariant()}";
        }

        private static double CalculatePayableTotal(IEnumerable<OrderItem> orderItems)
        {
            if (orderItems == null)
            {
                return 0;
            }

            return Round2(orderItems.Sum(item =>
            {
                var availableQuantity = Math.Max(0, item?.AvailableQuantity ?? 0);
                var pricePerUnit = Math.Max(0, item?.PricePerUnit ?? 0);
                return availableQuantity * pricePerUnit;
            }));
        }

        private static double Round2(double value)
        {
            return Math.Round(value, 2);
        }

        private static string EscapeRegex(string value)
        {
            return Regex.Escape(value ?? string.Empty);
        }

        private static string GenerateIsbn13()
        {
            var core = "978" + string.Concat(Enumerable.Range(0, 9).Select(_ => NextDigit().ToString()));
            var sum = 0;
            for (var index = 0; index < 12; index++)
            {
                var digit = int.Parse(core[index].ToString());
                sum += index % 2 == 0 ? digit : digit * 3;
            }

            var checkDigit = (10 - (sum % 10)) % 10;
            return core + checkDigit;
        }

        private static string GenerateCopyCode(string bookId)
        {
            var normalizedBookId = (bookId ?? string.Empty).ToUpperInvariant();
            var shortBookId = normalizedBookId.Length > 6
                ? normalizedBookId.Substring(normalizedBookId.Length - 6)
                : normalizedBookId.PadLeft(6, '0');
            var randomSuffix = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();

            return $"CP-{shortBookId}-{randomSuffix}";
        }

        private static int NextDigit()
        {
            lock (RandomLock)
            {
                return Random.Next(0, 10);
            }
        }
    }
}
