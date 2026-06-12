using MongoDB.Driver;
using Server.Database;
using Server.Helpers;
using Server.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Server.Services
{
    public static class LibraryWorkflowService
    {
        public const int BORROW_DURATION_DAYS = 14;
        public const double DAMAGE_RATE_PER_LEVEL = 0.20;
        public const int LOST_AFTER_DAYS = 30;
        public const double LOST_RATE = 1.5;
        public const double OVERDUE_DAILY_RATE = 0.05;
        public const int RESERVATION_PICKUP_WINDOW_DAYS = 2;

        public static async Task RunMaintenanceAsync()
        {
            try
            {
                var db = new MongoContext();
                await SyncSubscriptionStatusesAsync(db);
                await SyncBorrowFinesAndLostStatusAsync(db);
                await ProcessDueSoonRemindersAsync(db);
                await ExpireReservationsAsync(db);
                await AssignPendingReservationsAcrossLibraryAsync(db);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Scheduler maintenance error: " + ex.Message);
            }
        }

        public static async Task SyncSubscriptionStatusesAsync(MongoContext db)
        {
            var now = DateTime.UtcNow;
            var update = Builders<Subscription>.Update.Set(s => s.Status, "EXPIRED");
            await db.Subscriptions.UpdateManyAsync(
                s => s.Type != "none" && s.Status == "ACTIVE" && s.EndDate <= now,
                update
            );
        }

        public static int CalculateOverdueDays(DateTime? dueDate, DateTime referenceDate)
        {
            if (!dueDate.HasValue || referenceDate <= dueDate.Value) return 0;
            return (int)Math.Ceiling((referenceDate - dueDate.Value).TotalDays);
        }

        public static double CalculateOverdueAmount(double bookPrice, int overdueDays)
        {
            return Math.Round(bookPrice * OVERDUE_DAILY_RATE * Math.Max(0, overdueDays), 2);
        }

        public static double CalculateDamageAmount(double bookPrice, int droppedLevels)
        {
            return Math.Round(bookPrice * DAMAGE_RATE_PER_LEVEL * Math.Max(0, droppedLevels), 2);
        }

        public static double CalculateLostAmount(double bookPrice)
        {
            return Math.Round(bookPrice * LOST_RATE, 2);
        }

        private static Fine BuildFinePayloadFromBorrow(BorrowBook borrow, string fineType, double amount, string notes, int daysOverdue = 0)
        {
            return new Fine
            {
                FineId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(),
                BorrowId = borrow.Id,
                UserId = borrow.UserId,
                UserSnapshot = borrow.UserSnapshot,
                BookId = borrow.BookId,
                CopyId = borrow.CopyId,
                BookSnapshot = borrow.BookSnapshot,
                FineType = fineType,
                Amount = amount,
                IsPaid = false,
                Metadata = new FineMetadata
                {
                    DaysOverdue = Math.Max(0, daysOverdue),
                    LevelDrop = 0,
                    Notes = notes ?? string.Empty
                },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public static async Task RemoveUnpaidOverdueFineRowsAsync(MongoContext db, string borrowId)
        {
            await db.Fines.DeleteManyAsync(f => f.BorrowId == borrowId && f.FineType == "OVERDUE" && f.IsPaid == false);
        }

        public static async Task<Fine> UpsertOverdueFineForBorrowAsync(MongoContext db, BorrowBook borrow, DateTime referenceDate)
        {
            if (borrow == null || borrow.Status != "ACTIVE") return null;
            int overdueDays = CalculateOverdueDays(borrow.DueDate, referenceDate);

            if (overdueDays <= 0)
            {
                await RemoveUnpaidOverdueFineRowsAsync(db, borrow.Id);
                return null;
            }

            double amount = CalculateOverdueAmount(borrow.BookSnapshot?.Price ?? 0, overdueDays);
            var fine = await db.Fines.Find(f => f.BorrowId == borrow.Id && f.FineType == "OVERDUE" && f.IsPaid == false).SortBy(f => f.CreatedAt).FirstOrDefaultAsync();

            if (fine == null)
            {
                fine = BuildFinePayloadFromBorrow(borrow, "OVERDUE", amount, "Auto-updated overdue fine.", overdueDays);
                await db.Fines.InsertOneAsync(fine);
            }
            else
            {
                fine.Amount = amount;
                fine.CopyId = borrow.CopyId;
                fine.UpdatedAt = DateTime.UtcNow;
                fine.Metadata = fine.Metadata ?? new FineMetadata();
                fine.Metadata.DaysOverdue = overdueDays;
                fine.Metadata.Notes = "Auto-updated overdue fine.";
                await db.Fines.ReplaceOneAsync(f => f.Id == fine.Id, fine);
                
                await db.Fines.DeleteManyAsync(f => f.Id != fine.Id && f.BorrowId == borrow.Id && f.FineType == "OVERDUE" && f.IsPaid == false);
            }
            return fine;
        }

        public static async Task<Fine> ConvertBorrowToLostAsync(MongoContext db, BorrowBook borrow, string reason)
        {
            if (borrow == null || borrow.Status == "LOST") return null;

            var effectiveReportedAt = DateTime.UtcNow;
            double lostAmount = CalculateLostAmount(borrow.BookSnapshot?.Price ?? 0);

            var fine = await db.Fines.Find(f => f.BorrowId == borrow.Id && f.FineType == "OVERDUE" && f.IsPaid == false).SortBy(f => f.CreatedAt).FirstOrDefaultAsync();

            if (fine != null)
            {
                fine.FineType = "LOST";
                fine.Amount = lostAmount;
                fine.CopyId = borrow.CopyId;
                fine.UpdatedAt = DateTime.UtcNow;
                fine.Metadata = fine.Metadata ?? new FineMetadata();
                fine.Metadata.DaysOverdue = 0;
                fine.Metadata.Notes = reason ?? string.Empty;
                await db.Fines.ReplaceOneAsync(f => f.Id == fine.Id, fine);
                
                await db.Fines.DeleteManyAsync(f => f.Id != fine.Id && f.BorrowId == borrow.Id && f.FineType == "OVERDUE" && f.IsPaid == false);
            }
            else
            {
                fine = await db.Fines.Find(f => f.BorrowId == borrow.Id && f.FineType == "LOST" && f.IsPaid == false).FirstOrDefaultAsync();
                if (fine == null)
                {
                    fine = BuildFinePayloadFromBorrow(borrow, "LOST", lostAmount, reason);
                    await db.Fines.InsertOneAsync(fine);
                }
                else
                {
                    fine.Amount = lostAmount;
                    fine.CopyId = borrow.CopyId;
                    fine.UpdatedAt = DateTime.UtcNow;
                    fine.Metadata = fine.Metadata ?? new FineMetadata();
                    fine.Metadata.DaysOverdue = 0;
                    fine.Metadata.Notes = reason ?? string.Empty;
                    await db.Fines.ReplaceOneAsync(f => f.Id == fine.Id, fine);
                }
            }

            await db.Fines.DeleteManyAsync(f => f.Id != fine.Id && f.BorrowId == borrow.Id && f.FineType == "LOST" && f.IsPaid == false);
            await RemoveUnpaidOverdueFineRowsAsync(db, borrow.Id);

            borrow.Status = "LOST";
            borrow.ReturnDate = effectiveReportedAt;
            borrow.LostAt = effectiveReportedAt;
            await db.BorrowBooks.ReplaceOneAsync(b => b.Id == borrow.Id, borrow);

            if (!string.IsNullOrEmpty(borrow.CopyId))
            {
                await db.Copies.UpdateOneAsync(c => c.Id == borrow.CopyId, Builders<Copy>.Update.Set(c => c.Status, "LOST"));
            }
            
            return fine;
        }

        public static async Task SyncBorrowFinesAndLostStatusAsync(MongoContext db)
        {
            var now = DateTime.UtcNow;
            var activeBorrows = await db.BorrowBooks.Find(b => b.Status == "ACTIVE").ToListAsync();

            foreach (var borrow in activeBorrows)
            {
                int overdueDays = CalculateOverdueDays(borrow.DueDate, now);

                if (overdueDays > LOST_AFTER_DAYS)
                {
                    await ConvertBorrowToLostAsync(db, borrow, "Auto marked as lost after 30 overdue days.");
                    continue;
                }

                await UpsertOverdueFineForBorrowAsync(db, borrow, now);
            }
        }

        public static async Task ProcessDueSoonRemindersAsync(MongoContext db)
        {
            var now = DateTime.UtcNow;
            var next24h = now.AddDays(1);

            var dueSoonBorrows = await db.BorrowBooks.Find(b => b.Status == "ACTIVE" && b.DueDate > now && b.DueDate <= next24h && b.DueSoonReminderSentAt == null).ToListAsync();

            foreach (var borrow in dueSoonBorrows)
            {
                if (!string.IsNullOrEmpty(borrow.UserSnapshot?.Email))
                {
                    string body = $"<p>Dear {borrow.UserSnapshot.Name ?? "User"},</p><p>This is a reminder that your borrowed book is due in less than 24 hours.</p><p><strong>{borrow.BookSnapshot?.Title}</strong></p><p>Due at: <strong>{borrow.DueDate.ToString("g")}</strong>.</p>";
                    try {
                        await EmailHelper.SendEmailAsync(borrow.UserSnapshot.Email, "Library Management System - Due Date Reminder", body);
                    } catch {}
                }
                
                borrow.DueSoonReminderSentAt = now;
                await db.BorrowBooks.ReplaceOneAsync(b => b.Id == borrow.Id, borrow);
            }
        }

        public static async Task ExpireReservationsAsync(MongoContext db)
        {
            var now = DateTime.UtcNow;
            
            var pendingToExpire = await db.Reservations.Find(r => r.Status == "PENDING" && r.PendingExpiresAt <= now).ToListAsync();
            if (pendingToExpire.Count > 0)
            {
                var ids = pendingToExpire.Select(r => r.Id).ToList();
                await db.Reservations.UpdateManyAsync(r => ids.Contains(r.Id), Builders<Reservation>.Update.Set(r => r.Status, "EXPIRED"));
            }

            var reservedToExpire = await db.Reservations.Find(r => r.Status == "RESERVED" && r.ReservedUntil <= now).ToListAsync();
            foreach (var res in reservedToExpire)
            {
                if (!string.IsNullOrEmpty(res.CopyId))
                {
                    await db.Copies.UpdateOneAsync(c => c.Id == res.CopyId && c.Status == "UNAVAILABLE", Builders<Copy>.Update.Set(c => c.Status, "AVAILABLE"));
                }
                await db.Reservations.UpdateOneAsync(r => r.Id == res.Id, Builders<Reservation>.Update.Set(r => r.Status, "EXPIRED"));
            }
        }

        public static async Task AssignPendingReservationsAcrossLibraryAsync(MongoContext db)
        {
            var availableCopies = await db.Copies.Find(c => c.Status == "AVAILABLE").ToListAsync();
            var distinctBookIds = availableCopies.Select(c => c.BookId).Distinct().ToList();

            foreach (var bookId in distinctBookIds)
            {
                bool assigned = true;
                while (assigned)
                {
                    assigned = await AssignNextReservationForBookAsync(db, bookId);
                }
            }
        }

        public static async Task<bool> AssignNextReservationForBookAsync(MongoContext db, string bookId)
        {
            var now = DateTime.UtcNow;
            var availableCopy = await db.Copies.Find(c => c.BookId == bookId && c.Status == "AVAILABLE").SortBy(c => c.Id).FirstOrDefaultAsync();
            if (availableCopy == null) return false;

            var nextReservation = await db.Reservations.Find(r => r.BookId == bookId && r.Status == "PENDING" && r.PendingExpiresAt > now).SortBy(r => r.RequestedAt).FirstOrDefaultAsync();
            if (nextReservation == null) return false;

            var reservedUntil = now.AddDays(RESERVATION_PICKUP_WINDOW_DAYS);
            
            var updateRes = Builders<Reservation>.Update
                .Set(r => r.Status, "RESERVED")
                .Set(r => r.CopyId, availableCopy.Id)
                .Set(r => r.ReservedAt, now)
                .Set(r => r.ReservedUntil, reservedUntil)
                .Set(r => r.PickupNotifiedAt, now);

            await db.Reservations.UpdateOneAsync(r => r.Id == nextReservation.Id, updateRes);
            await db.Copies.UpdateOneAsync(c => c.Id == availableCopy.Id, Builders<Copy>.Update.Set(c => c.Status, "UNAVAILABLE"));

            var user = await db.Users.Find(u => u.Id == nextReservation.UserId).FirstOrDefaultAsync();
            if (user != null && !string.IsNullOrEmpty(user.Email))
            {
                string body = $"<p>Dear {user.Name ?? "User"},</p><p>Your reserved book is ready for pickup.</p><p><strong>{nextReservation.BookSnapshot?.Title}</strong></p><p>Please collect it before <strong>{reservedUntil.ToString("g")}</strong>.</p><p>Thank you.</p>";
                try {
                    await EmailHelper.SendEmailAsync(user.Email, "Library Management System - Reservation Ready for Pickup", body);
                } catch {}
            }

            return true;
        }
    }
}
