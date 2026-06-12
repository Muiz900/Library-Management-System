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
    public class ReservationService : IReservationService
    {
        private readonly MongoContext _db = new MongoContext();

        public async Task<ReservationActionResponse> CreateReservationAsync(CreateReservationRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                var book = await _db.Books.Find(b => b.Id == request.BookId).FirstOrDefaultAsync();
                if (book == null)
                    return new ReservationActionResponse { Success = false, Message = "Book not found." };

                var sub = await _db.Subscriptions.Find(s => s.UserId == userId).FirstOrDefaultAsync();
                var expired = await SubscriptionHelper.ExpireIfNeededAsync(_db, sub);
                if (sub == null || expired || !string.Equals(sub.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
                {
                    return new ReservationActionResponse { Success = false, Message = "Active subscription is required to reserve books." };
                }

                var unpaidFinesCount = await _db.Fines.CountDocumentsAsync(f => f.UserId == userId && f.IsPaid == false);
                if (unpaidFinesCount > 0)
                {
                    return new ReservationActionResponse { Success = false, Message = "User has unpaid fines and cannot reserve books." };
                }

                var copies = await _db.Copies.Find(c => c.BookId == request.BookId).ToListAsync();
                bool hasAvailableCopy = copies.Exists(c => c.Status == "AVAILABLE");
                if (hasAvailableCopy)
                {
                    return new ReservationActionResponse { Success = false, Message = "Reservation is allowed only when all copies are unavailable." };
                }

                var duplicate = await _db.Reservations.Find(r => r.UserId == userId && r.BookId == request.BookId && (r.Status == "PENDING" || r.Status == "RESERVED")).FirstOrDefaultAsync();
                if (duplicate != null)
                {
                    return new ReservationActionResponse { Success = false, Message = "You already have an active reservation for this book." };
                }

                var activeResCount = await _db.Reservations.CountDocumentsAsync(r => r.UserId == userId && (r.Status == "PENDING" || r.Status == "RESERVED"));
                if (activeResCount >= sub.MaxReservationLimit)
                {
                    return new ReservationActionResponse { Success = false, Message = "User has reached subscription reservation limit." };
                }

                var reservation = new Reservation
                {
                    UserId = userId,
                    BookId = book.Id,
                    Status = "PENDING",
                    RequestedAt = DateTime.UtcNow,
                    PendingExpiresAt = DateTime.UtcNow.AddDays(14),
                    UserSnapshot = new UserSnapshot { Id = user.Id, Name = user.Name, Email = user.Email },
                    BookSnapshot = new BookSnapshot { Id = book.Id, Title = book.Title, Author = book.Author, Isbn = book.Isbn, Price = book.Price },
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _db.Reservations.InsertOneAsync(reservation);

                // Assuming IActivityLogService would be called here. Omitted for brevity or we can add it directly:
                var log = new ActivityLog
                {
                    Action = "CREATE_RESERVATION",
                    Module = "reservation",
                    EntityType = "Reservation",
                    EntityId = reservation.Id,
                    PerformedBy = new ActorSnapshot { Id = user.Id, Name = user.Name, Role = user.Role },
                    CreatedAt = DateTime.UtcNow
                };
                await _db.ActivityLogs.InsertOneAsync(log);

                return new ReservationActionResponse { Success = true, Message = "Reservation created successfully.", Reservation = reservation };
            }
            catch (Exception ex)
            {
                return new ReservationActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ReservationListResponse> GetMyReservationsAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var list = await _db.Reservations.Find(r => r.UserId == userId).SortByDescending(r => r.CreatedAt).ToListAsync();
                return new ReservationListResponse { Success = true, Count = list.Count, Reservations = list };
            }
            catch (Exception ex)
            {
                return new ReservationListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ReservationListResponse> GetAllReservationsAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");

                var list = await _db.Reservations.Find(_ => true).SortByDescending(r => r.CreatedAt).ToListAsync();
                return new ReservationListResponse { Success = true, Count = list.Count, Reservations = list };
            }
            catch (Exception ex)
            {
                return new ReservationListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<ReservationActionResponse> UpdateReservationStatusAsync(UpdateReservationStatusRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (request.Status != "RESERVED" && request.Status != "FULFILLED" && request.Status != "CANCELLED")
                {
                    return new ReservationActionResponse { Success = false, Message = "Status must be RESERVED, FULFILLED, or CANCELLED." };
                }

                var reservation = await _db.Reservations.Find(r => r.Id == request.Id).FirstOrDefaultAsync();
                if (reservation == null)
                    return new ReservationActionResponse { Success = false, Message = "Reservation not found." };

                var isStaff = string.Equals(user?.Role, "admin", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(user?.Role, "librarian", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(user?.Role, "librarianAssistant", StringComparison.OrdinalIgnoreCase);

                if (request.Status == "FULFILLED" && !isStaff)
                {
                    return new ReservationActionResponse { Success = false, Message = "Only library staff can fulfill reservations." };
                }

                if (request.Status == "CANCELLED" && !isStaff && reservation.UserId != userId)
                {
                    return new ReservationActionResponse { Success = false, Message = "You are not authorized to cancel this reservation." };
                }

                if (reservation.Status == "FULFILLED" || reservation.Status == "CANCELLED" || reservation.Status == "EXPIRED")
                {
                    return new ReservationActionResponse { Success = false, Message = "Finalized reservations cannot be changed." };
                }

                if (request.Status == "RESERVED")
                {
                    return new ReservationActionResponse { Success = false, Message = "RESERVED status is assigned automatically by system FIFO." };
                }

                if (request.Status == "CANCELLED" && !string.IsNullOrEmpty(reservation.CopyId))
                {
                    var copyUpdate = Builders<Copy>.Update.Set(c => c.Status, "AVAILABLE");
                    await _db.Copies.UpdateOneAsync(c => c.Id == reservation.CopyId && c.Status == "UNAVAILABLE", copyUpdate);
                }

                var update = Builders<Reservation>.Update
                    .Set(r => r.Status, request.Status)
                    .Set(r => r.UpdatedAt, DateTime.UtcNow)
                    .Set(r => r.ManagedBy, new ActorSnapshot { Id = user.Id, Name = user.Name, Role = user.Role });

                if (request.Status == "FULFILLED")
                    update = update.Set(r => r.FulfilledAt, DateTime.UtcNow);
                if (request.Status == "CANCELLED")
                    update = update.Set(r => r.CancelReason, (request.CancelReason ?? "").Trim());

                await _db.Reservations.UpdateOneAsync(r => r.Id == request.Id, update);
                reservation.Status = request.Status;

                var log = new ActivityLog
                {
                    Action = "UPDATE_RESERVATION_STATUS",
                    Module = "reservation",
                    EntityType = "Reservation",
                    EntityId = reservation.Id,
                    PerformedBy = new ActorSnapshot { Id = user.Id, Name = user.Name, Role = user.Role },
                    CreatedAt = DateTime.UtcNow
                };
                await _db.ActivityLogs.InsertOneAsync(log);

                return new ReservationActionResponse { Success = true, Message = "Reservation status updated successfully.", Reservation = reservation };
            }
            catch (Exception ex)
            {
                return new ReservationActionResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
