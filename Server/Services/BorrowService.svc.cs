using System;
using System.Threading.Tasks;
using MongoDB.Driver;
using Server.Contracts;
using Server.Database;
using Server.DTOs;
using Server.Helpers;
using Server.Models;

namespace Server.Services
{
    public class BorrowService : IBorrowService
    {
        private readonly MongoContext _db = new MongoContext();

        private async Task<Tuple<bool, Subscription, string>> EnsureActiveSubscriptionAsync(string userId)
        {
            var subscription = await _db.Subscriptions.Find(s => s.UserId == userId).FirstOrDefaultAsync();
            if (subscription == null)
            {
                return Tuple.Create(false, (Subscription)null, "User has no subscription.");
            }

            if (!string.Equals(subscription.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                return Tuple.Create(false, subscription, "Subscription is " + (subscription.Status ?? "NONE") + ".");
            }

            if (await SubscriptionHelper.ExpireIfNeededAsync(_db, subscription))
            {
                return Tuple.Create(false, subscription, "Subscription is EXPIRED.");
            }

            return Tuple.Create(true, subscription, string.Empty);
        }

        public async Task<BorrowSummaryResponse> RecordBookAsync(RecordBookRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");

                var targetUserId = request.UserId;
                if (string.IsNullOrEmpty(targetUserId) && !string.IsNullOrEmpty(request.Email))
                {
                    var u = await _db.Users.Find(x => x.Email == request.Email.ToLower()).FirstOrDefaultAsync();
                    if (u != null) targetUserId = u.Id;
                }

                if (string.IsNullOrEmpty(targetUserId))
                    return new BorrowSummaryResponse { Success = false, Message = "User not found." };
                var targetUser = await _db.Users.Find(u => u.Id == targetUserId).FirstOrDefaultAsync();
                if (targetUser == null || !targetUser.AccountVerified)
                {
                    return new BorrowSummaryResponse { Success = false, Message = "User not found or not verified." };
                }

                if (!targetUser.IsActive)
                {
                    return new BorrowSummaryResponse { Success = false, Message = "User account is deactivated." };
                }

                var book = await _db.Books.Find(b => b.Id == request.BookId).FirstOrDefaultAsync();
                if (book == null)
                    return new BorrowSummaryResponse { Success = false, Message = "Book not found." };

                var subscriptionCheck = await EnsureActiveSubscriptionAsync(targetUserId);
                if (!subscriptionCheck.Item1)
                {
                    return new BorrowSummaryResponse { Success = false, Message = subscriptionCheck.Item3 };
                }

                var sub = subscriptionCheck.Item2;

                var unpaidFinesCount = await _db.Fines.CountDocumentsAsync(f => f.UserId == targetUserId && f.IsPaid == false);
                if (unpaidFinesCount > 0)
                    return new BorrowSummaryResponse { Success = false, Message = "User has unpaid fines and cannot borrow books." };

                var activeBorrowCount = await _db.BorrowBooks.CountDocumentsAsync(b => b.UserId == targetUserId && b.Status == "ACTIVE");
                if (activeBorrowCount >= sub.MaxBorrowLimit)
                    return new BorrowSummaryResponse { Success = false, Message = "User has reached subscription borrow limit." };

                var activeBookBorrow = await _db.BorrowBooks.Find(b => b.UserId == targetUserId && b.BookId == request.BookId && b.Status == "ACTIVE").FirstOrDefaultAsync();
                if (activeBookBorrow != null)
                    return new BorrowSummaryResponse { Success = false, Message = "Same book cannot be borrowed twice by this user." };

                var now = DateTime.UtcNow;
                var reservedReservation = await _db.Reservations.Find(r => r.UserId == targetUserId && r.BookId == book.Id && r.Status == "RESERVED").FirstOrDefaultAsync();
                
                Copy chosenCopy = null;
                if (reservedReservation != null && !string.IsNullOrEmpty(reservedReservation.CopyId))
                    chosenCopy = await _db.Copies.Find(c => c.Id == reservedReservation.CopyId).FirstOrDefaultAsync();

                if (chosenCopy == null)
                    chosenCopy = await _db.Copies.Find(c => c.BookId == book.Id && c.Status == "AVAILABLE").FirstOrDefaultAsync();

                if (chosenCopy == null)
                    return new BorrowSummaryResponse { Success = false, Message = "All copies of this book are already borrowed." };

                var borrow = new BorrowBook
                {
                    UserId = targetUser.Id,
                    BookId = book.Id,
                    CopyId = chosenCopy.Id,
                    BorrowDate = now,
                    DueDate = now.AddDays(14),
                    Status = "ACTIVE",
                    ConditionAtBorrow = chosenCopy.ConditionLevel,
                    UserSnapshot = new UserSnapshot { Id = targetUser.Id, Name = targetUser.Name, Email = targetUser.Email },
                    BookSnapshot = new BookSnapshot { Id = book.Id, Title = book.Title, Author = book.Author, Isbn = book.Isbn, Price = book.Price },
                    CopySnapshot = new CopySnapshot { Id = chosenCopy.Id, CopyCode = chosenCopy.CopyCode },
                    IssuedBy = new ActorSnapshot { Id = user.Id, Name = user.Name, Role = user.Role },
                    CreatedAt = now,
                    UpdatedAt = now
                };

                await _db.BorrowBooks.InsertOneAsync(borrow);

                await _db.Copies.UpdateOneAsync(c => c.Id == chosenCopy.Id, Builders<Copy>.Update.Set(c => c.Status, "UNAVAILABLE"));

                if (reservedReservation != null)
                {
                    await _db.Reservations.UpdateOneAsync(r => r.Id == reservedReservation.Id, Builders<Reservation>.Update.Set(r => r.Status, "FULFILLED").Set(r => r.FulfilledAt, now));
                }

                await ActivityLogger.LogAsync(_db, "ISSUE_BOOK", "borrow", "BorrowBook", borrow.Id, user);

                return new BorrowSummaryResponse { Success = true, Message = "Book borrowed successfully.", Borrow = borrow };
            }
            catch (Exception ex)
            {
                return new BorrowSummaryResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BorrowSummaryResponse> UpdateRecordAsync(UpdateBorrowRecordRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");

                BorrowBook borrow = null;
                if (!string.IsNullOrEmpty(request.BorrowId))
                    borrow = await _db.BorrowBooks.Find(b => b.Id == request.BorrowId).FirstOrDefaultAsync();
                else if (!string.IsNullOrEmpty(request.BookId) && !string.IsNullOrEmpty(request.Email))
                {
                    var targetUser = await _db.Users.Find(u => u.Email == request.Email.ToLower()).FirstOrDefaultAsync();
                    if (targetUser != null)
                        borrow = await _db.BorrowBooks.Find(b => b.UserId == targetUser.Id && b.BookId == request.BookId && b.Status == "ACTIVE").SortBy(b => b.CreatedAt).FirstOrDefaultAsync();
                }

                if (borrow == null)
                    return new BorrowSummaryResponse { Success = false, Message = "Borrow record not found." };

                var now = DateTime.UtcNow;
                string outcome = string.IsNullOrEmpty(request.ReturnOutcome) ? "RETURNED" : request.ReturnOutcome.ToUpper();
                string description = (request.Description ?? string.Empty).Trim();
                
                var update = Builders<BorrowBook>.Update
                    .Set(b => b.Status, outcome)
                    .Set(b => b.ReturnDate, now)
                    .Set(b => b.UpdatedAt, now);

                if (outcome == "LOST")
                {
                    double lostAmount = LibraryWorkflowService.CalculateLostAmount(borrow.BookSnapshot?.Price ?? 0);
                    var fine = new Fine
                    {
                        FineId = Guid.NewGuid().ToString("N").Substring(0, 8),
                        BorrowId = borrow.Id,
                        UserId = borrow.UserId,
                        BookId = borrow.BookId,
                        CopyId = borrow.CopyId,
                        UserSnapshot = borrow.UserSnapshot,
                        BookSnapshot = borrow.BookSnapshot,
                        FineType = "LOST",
                        Amount = lostAmount,
                        Metadata = new FineMetadata
                        {
                            DaysOverdue = 0,
                            LevelDrop = 0,
                            Notes = string.IsNullOrWhiteSpace(description)
                                ? "Book reported lost by borrower during return process."
                                : description
                        },
                        CreatedAt = now,
                        UpdatedAt = now
                    };
                    await _db.Fines.DeleteManyAsync(f => f.BorrowId == borrow.Id && f.FineType == "OVERDUE" && f.IsPaid == false);
                    await _db.Fines.InsertOneAsync(fine);

                    if (!string.IsNullOrEmpty(borrow.CopyId))
                        await _db.Copies.UpdateOneAsync(c => c.Id == borrow.CopyId, Builders<Copy>.Update.Set(c => c.Status, "LOST"));
                }
                else
                {
                    int returnCondition = request.ConditionAtReturn ?? 4;
                    update = update.Set(b => b.ConditionAtReturn, returnCondition);

                    int overdueDays = LibraryWorkflowService.CalculateOverdueDays(borrow.DueDate, now);
                    if (overdueDays > 0)
                    {
                        double overdueAmount = LibraryWorkflowService.CalculateOverdueAmount(borrow.BookSnapshot?.Price ?? 0, overdueDays);
                        await _db.Fines.DeleteManyAsync(f => f.BorrowId == borrow.Id && f.FineType == "OVERDUE" && f.IsPaid == false);
                        await _db.Fines.InsertOneAsync(new Fine
                        {
                            FineId = Guid.NewGuid().ToString("N").Substring(0, 8),
                            BorrowId = borrow.Id,
                            UserId = borrow.UserId,
                            BookId = borrow.BookId,
                            CopyId = borrow.CopyId,
                            UserSnapshot = borrow.UserSnapshot,
                            BookSnapshot = borrow.BookSnapshot,
                            FineType = "OVERDUE",
                            Amount = overdueAmount,
                            Metadata = new FineMetadata
                            {
                                DaysOverdue = overdueDays,
                                LevelDrop = 0,
                                Notes = "Final overdue fine at return."
                            },
                            CreatedAt = now,
                            UpdatedAt = now
                        });
                    }

                    int droppedLevels = Math.Max(0, borrow.ConditionAtBorrow - returnCondition);
                    if (droppedLevels > 0)
                    {
                        double damageAmount = LibraryWorkflowService.CalculateDamageAmount(borrow.BookSnapshot?.Price ?? 0, droppedLevels);
                        await _db.Fines.InsertOneAsync(new Fine
                        {
                            FineId = Guid.NewGuid().ToString("N").Substring(0, 8),
                            BorrowId = borrow.Id,
                            UserId = borrow.UserId,
                            BookId = borrow.BookId,
                            CopyId = borrow.CopyId,
                            UserSnapshot = borrow.UserSnapshot,
                            BookSnapshot = borrow.BookSnapshot,
                            FineType = "DAMAGE",
                            Amount = damageAmount,
                            Metadata = new FineMetadata
                            {
                                DaysOverdue = 0,
                                LevelDrop = droppedLevels,
                                Notes = string.IsNullOrWhiteSpace(description)
                                    ? "Damage fine recorded at return."
                                    : description
                            },
                            CreatedAt = now,
                            UpdatedAt = now
                        });
                    }

                    if (!string.IsNullOrEmpty(borrow.CopyId))
                    {
                        var copyStatus = "AVAILABLE";
                        // Look for next pending reservation
                        var nextRes = await _db.Reservations.Find(r => r.BookId == borrow.BookId && r.Status == "PENDING").SortBy(r => r.RequestedAt).FirstOrDefaultAsync();
                        if (nextRes != null)
                        {
                            copyStatus = "UNAVAILABLE";
                            await _db.Reservations.UpdateOneAsync(r => r.Id == nextRes.Id, Builders<Reservation>.Update.Set(r => r.Status, "RESERVED").Set(r => r.CopyId, borrow.CopyId).Set(r => r.ReservedAt, now));
                        }

                        await _db.Copies.UpdateOneAsync(c => c.Id == borrow.CopyId, Builders<Copy>.Update.Set(c => c.Status, copyStatus).Set(c => c.ConditionLevel, returnCondition));
                    }
                }

                await _db.BorrowBooks.UpdateOneAsync(b => b.Id == borrow.Id, update);
                borrow.Status = outcome;
                borrow.ReturnDate = now;

                await ActivityLogger.LogAsync(_db, outcome == "LOST" ? "REPORT_LOST" : "RETURN_BOOK", "borrow", "BorrowBook", borrow.Id, user);

                return new BorrowSummaryResponse { Success = true, Message = outcome == "LOST" ? "Borrow record marked as lost." : "Borrow record updated.", Borrow = borrow };
            }
            catch (Exception ex)
            {
                return new BorrowSummaryResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BorrowListResponse> GetAllBorrowRecordsAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");

                var borrows = await _db.BorrowBooks.Find(_ => true).SortByDescending(b => b.CreatedAt).ToListAsync();
                return new BorrowListResponse { Success = true, Borrows = borrows };
            }
            catch (Exception ex)
            {
                return new BorrowListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BorrowListResponse> GetMyBorrowRecordsAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var borrows = await _db.BorrowBooks.Find(b => b.UserId == userId).SortByDescending(b => b.CreatedAt).ToListAsync();
                return new BorrowListResponse { Success = true, Borrows = borrows };
            }
            catch (Exception ex)
            {
                return new BorrowListResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
