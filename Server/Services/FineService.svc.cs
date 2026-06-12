using System;
using System.Collections.Generic;
using System.Linq;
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
    public class FineService : IFineService
    {
        private readonly MongoContext _db = new MongoContext();

        private static FineUserDto BuildUserDto(Fine fine)
        {
            return new FineUserDto
            {
                Id = fine?.UserSnapshot?.Id ?? string.Empty,
                Name = fine?.UserSnapshot?.Name ?? string.Empty,
                Email = fine?.UserSnapshot?.Email ?? string.Empty
            };
        }

        private static FineBookDto BuildBookDto(Fine fine)
        {
            return new FineBookDto
            {
                Id = fine?.BookSnapshot?.Id ?? string.Empty,
                Title = fine?.BookSnapshot?.Title ?? string.Empty,
                Author = fine?.BookSnapshot?.Author ?? string.Empty,
                Isbn = fine?.BookSnapshot?.Isbn ?? string.Empty,
                Price = fine?.BookSnapshot?.Price ?? 0
            };
        }

        private static FineMetadata CloneMetadata(FineMetadata metadata)
        {
            return new FineMetadata
            {
                DaysOverdue = metadata?.DaysOverdue ?? 0,
                LevelDrop = metadata?.LevelDrop ?? 0,
                Notes = metadata?.Notes ?? string.Empty
            };
        }

        private static int ResolveOverdueDays(Fine fine, BorrowBook borrow)
        {
            if (!string.Equals(fine?.FineType, "OVERDUE", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if ((fine?.Metadata?.DaysOverdue ?? 0) > 0)
            {
                return fine.Metadata.DaysOverdue;
            }

            if (borrow == null)
            {
                return 0;
            }

            return LibraryWorkflowService.CalculateOverdueDays(
                borrow.DueDate,
                borrow.ReturnDate ?? DateTime.UtcNow);
        }

        private static FineRecordDto SerializeFine(Fine fine, BorrowBook borrow)
        {
            DateTime? borrowDate = borrow == null ? (DateTime?)null : borrow.BorrowDate;
            DateTime? dueDate = borrow == null ? (DateTime?)null : borrow.DueDate;
            DateTime? returnDate = borrow?.ReturnDate;
            double fineAmount = fine?.Amount ?? 0;
            int overdueDays = ResolveOverdueDays(fine, borrow);

            return new FineRecordDto
            {
                Id = fine?.Id,
                FineId = fine?.FineId,
                UserId = fine?.UserId,
                BorrowId = fine?.BorrowId,
                BookId = fine?.BookId,
                CopyId = fine?.CopyId,
                FineType = fine?.FineType,
                Amount = fineAmount,
                IsPaid = fine?.IsPaid ?? false,
                PaidAt = fine?.PaidAt,
                CollectedBy = fine?.CollectedBy,
                CreatedAt = fine?.CreatedAt ?? DateTime.MinValue,
                UpdatedAt = fine?.UpdatedAt ?? DateTime.MinValue,
                Metadata = CloneMetadata(fine?.Metadata),
                User = BuildUserDto(fine),
                Book = BuildBookDto(fine),
                Borrow = borrow == null
                    ? null
                    : new FineBorrowDto
                    {
                        Id = borrow.Id,
                        Status = borrow.Status ?? string.Empty,
                        BorrowDate = borrow.BorrowDate,
                        DueDate = borrow.DueDate,
                        ReturnDate = borrow.ReturnDate,
                        ConditionAtBorrow = borrow.ConditionAtBorrow,
                        ConditionAtReturn = borrow.ConditionAtReturn
                    },
                BorrowDate = borrowDate,
                DueDate = dueDate,
                ReturnDate = returnDate,
                OverdueDays = overdueDays,
                FineAmount = fineAmount,
                OverdueFine = string.Equals(fine?.FineType, "OVERDUE", StringComparison.OrdinalIgnoreCase) ? fineAmount : 0,
                DamageFine = string.Equals(fine?.FineType, "DAMAGE", StringComparison.OrdinalIgnoreCase) ? fineAmount : 0,
                LostFine = string.Equals(fine?.FineType, "LOST", StringComparison.OrdinalIgnoreCase) ? fineAmount : 0,
                PaymentMethod = fine?.IsPaid == true ? "cash" : null
            };
        }

        private async Task<List<FineRecordDto>> SerializeFineRowsWithBorrowAsync(List<Fine> fineRows)
        {
            if (fineRows == null || fineRows.Count == 0)
            {
                return new List<FineRecordDto>();
            }

            var borrowIds = fineRows
                .Where(row => !string.IsNullOrWhiteSpace(row.BorrowId))
                .Select(row => row.BorrowId)
                .Distinct()
                .ToList();

            var borrowMap = new Dictionary<string, BorrowBook>();
            if (borrowIds.Count > 0)
            {
                var borrowRows = await _db.BorrowBooks
                    .Find(b => borrowIds.Contains(b.Id))
                    .ToListAsync();

                borrowMap = borrowRows
                    .GroupBy(b => b.Id)
                    .ToDictionary(group => group.Key, group => group.First());
            }

            return fineRows
                .Select(row =>
                {
                    BorrowBook borrow = null;
                    if (!string.IsNullOrWhiteSpace(row.BorrowId))
                    {
                        borrowMap.TryGetValue(row.BorrowId, out borrow);
                    }

                    return SerializeFine(row, borrow);
                })
                .ToList();
        }

        public async Task<FineActionResponse> PayFineAsync(PayFineRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");

                if (request == null || string.IsNullOrWhiteSpace(request.FineId))
                {
                    return new FineActionResponse { Success = false, Message = "Fine ID is required." };
                }

                var fine = await _db.Fines.Find(f => f.FineId == request.FineId || f.Id == request.FineId).FirstOrDefaultAsync();
                if (fine == null)
                {
                    return new FineActionResponse { Success = false, Message = "Fine record not found." };
                }

                if (fine.IsPaid)
                {
                    return new FineActionResponse { Success = false, Message = "Fine is already paid." };
                }

                var paidAt = DateTime.UtcNow;
                var collector = new ActorSnapshot
                {
                    Id = user.Id,
                    Name = user.Name,
                    Role = user.Role,
                    Email = user.Email
                };

                var update = Builders<Fine>.Update
                    .Set(f => f.IsPaid, true)
                    .Set(f => f.PaidAt, paidAt)
                    .Set(f => f.CollectedBy, collector)
                    .Set(f => f.UpdatedAt, paidAt);

                await _db.Fines.UpdateOneAsync(f => f.Id == fine.Id, update);

                fine.IsPaid = true;
                fine.PaidAt = paidAt;
                fine.CollectedBy = collector;
                fine.UpdatedAt = paidAt;

                await ActivityLogger.LogAsync(_db, "COLLECT_FINE_PAYMENT", "fine", "Fine", fine.Id, user);

                return new FineActionResponse
                {
                    Success = true,
                    Message = "Fine marked as paid.",
                    Fine = fine
                };
            }
            catch (Exception ex)
            {
                return new FineActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<FineListResponse> GetFineHistoryAsync(string status, string userId, string fineType)
        {
            try
            {
                var actorId = AuthValidator.ValidateAndGetUserId();
                var actor = await _db.Users.Find(u => u.Id == actorId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(actor, "admin", "librarian", "librarianAssistant");

                var builder = Builders<Fine>.Filter;
                var filter = builder.Empty;
                var normalizedStatus = (status ?? string.Empty).Trim().ToUpperInvariant();
                var normalizedFineType = (fineType ?? string.Empty).Trim().ToUpperInvariant();

                if (string.IsNullOrWhiteSpace(normalizedStatus) || normalizedStatus == "PAID")
                {
                    filter &= builder.Eq(f => f.IsPaid, true);
                }
                else if (normalizedStatus == "UNPAID")
                {
                    filter &= builder.Eq(f => f.IsPaid, false);
                }

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    filter &= builder.Eq(f => f.UserId, userId.Trim());
                }

                if (!string.IsNullOrWhiteSpace(normalizedFineType))
                {
                    filter &= builder.Eq(f => f.FineType, normalizedFineType);
                }

                var fines = await _db.Fines
                    .Find(filter)
                    .SortByDescending(f => f.CreatedAt)
                    .ToListAsync();

                var rows = await SerializeFineRowsWithBorrowAsync(fines);
                return new FineListResponse
                {
                    Success = true,
                    Count = rows.Count,
                    Fines = rows
                };
            }
            catch (Exception ex)
            {
                return new FineListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<FineListResponse> GetMyFineRecordsAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                var builder = Builders<Fine>.Filter;
                var filter = builder.Or(
                    builder.Eq(f => f.UserId, userId),
                    builder.Eq("userSnapshot.id", userId));

                var fines = await _db.Fines
                    .Find(filter)
                    .SortByDescending(f => f.CreatedAt)
                    .ToListAsync();

                var rows = await SerializeFineRowsWithBorrowAsync(fines);
                return new FineListResponse
                {
                    Success = true,
                    Count = rows.Count,
                    Fines = rows
                };
            }
            catch (Exception ex)
            {
                return new FineListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<FineListResponse> GetOutstandingFinesAsync()
        {
            try
            {
                var actorId = AuthValidator.ValidateAndGetUserId();
                var actor = await _db.Users.Find(u => u.Id == actorId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(actor, "admin", "librarian", "librarianAssistant");

                var fines = await _db.Fines
                    .Find(f => !f.IsPaid)
                    .SortByDescending(f => f.CreatedAt)
                    .ToListAsync();

                var rows = await SerializeFineRowsWithBorrowAsync(fines);
                return new FineListResponse
                {
                    Success = true,
                    Count = rows.Count,
                    Fines = rows
                };
            }
            catch (Exception ex)
            {
                return new FineListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<CollectFineResponse> CollectFineByBorrowIdAsync(CollectFineByBorrowIdRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.BorrowId) || !ObjectId.TryParse(request.BorrowId, out _))
                {
                    return new CollectFineResponse { Success = false, Message = "Invalid borrow ID." };
                }

                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");

                var unpaidFines = await _db.Fines
                    .Find(f => f.BorrowId == request.BorrowId && !f.IsPaid)
                    .ToListAsync();

                if (unpaidFines.Count == 0)
                {
                    return new CollectFineResponse { Success = false, Message = "No unpaid fines found for this borrow record." };
                }

                var paidAt = DateTime.UtcNow;
                var collector = new ActorSnapshot
                {
                    Id = user.Id,
                    Name = user.Name,
                    Role = user.Role,
                    Email = user.Email
                };

                double totalAmount = unpaidFines.Sum(f => f.Amount);
                var update = Builders<Fine>.Update
                    .Set(f => f.IsPaid, true)
                    .Set(f => f.PaidAt, paidAt)
                    .Set(f => f.CollectedBy, collector)
                    .Set(f => f.UpdatedAt, paidAt);

                await _db.Fines.UpdateManyAsync(
                    f => f.BorrowId == request.BorrowId && !f.IsPaid,
                    update);

                await ActivityLogger.LogAsync(_db, "COLLECT_FINE_PAYMENT", "fine", "BorrowBook", request.BorrowId, user);

                return new CollectFineResponse
                {
                    Success = true,
                    PaidRows = unpaidFines.Count,
                    TotalAmount = totalAmount,
                    Message = "All unpaid fines for the borrow record were marked as paid."
                };
            }
            catch (Exception ex)
            {
                return new CollectFineResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
