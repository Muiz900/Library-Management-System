using System;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Driver;
using Server.Contracts;
using Server.Database;
using Server.DTOs;
using Server.Helpers;
using Server.Models;

namespace Server.Services
{
    public class SubscriptionService : ISubscriptionService
    {
        private readonly MongoContext _db = new MongoContext();

        private static bool IsLibrarianRole(string role)
        {
            return string.Equals(role, "librarian", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<User> GetAuthorizedLibrarianAsync()
        {
            var userId = AuthValidator.ValidateAndGetUserId();
            var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
            if (user == null || !IsLibrarianRole(user.Role))
            {
                throw new InvalidOperationException("Unauthorized access.");
            }

            return user;
        }

        private static ActivityLog CreateSubscriptionLog(Subscription subscription, User actor)
        {
            return new ActivityLog
            {
                Action = "UPSERT_SUBSCRIPTION",
                Module = "subscription",
                EntityType = "Subscription",
                EntityId = subscription.Id,
                PerformedBy = actor == null
                    ? null
                    : new ActorSnapshot
                    {
                        Id = actor.Id,
                        Name = actor.Name,
                        Role = actor.Role
                    },
                CreatedAt = DateTime.UtcNow
            };
        }

        public async Task<SubscriptionListResponse> GetAllSubscriptionsAsync()
        {
            try
            {
                await GetAuthorizedLibrarianAsync();
                var users = await _db.Users.Find(_ => true).ToListAsync();
                await SubscriptionHelper.EnsureDefaultSubscriptionsAsync(_db, users);

                var list = await _db.Subscriptions.Find(_ => true).SortByDescending(s => s.CreatedAt).ToListAsync();
                foreach (var subscription in list.Where(subscription =>
                    string.Equals(subscription.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase)))
                {
                    await SubscriptionHelper.ExpireIfNeededAsync(_db, subscription);
                }

                return new SubscriptionListResponse { Success = true, Count = list.Count, Subscriptions = list };
            }
            catch (InvalidOperationException ex)
            {
                return new SubscriptionListResponse { Success = false, Message = ex.Message };
            }
            catch (Exception ex)
            {
                return new SubscriptionListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<SubscriptionActionResponse> GetSubscriptionByUserAsync(string userId)
        {
            try
            {
                await GetAuthorizedLibrarianAsync();
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return new SubscriptionActionResponse { Success = false, Message = "Invalid user ID." };
                }

                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                if (user == null)
                {
                    return new SubscriptionActionResponse { Success = false, Message = "User not found." };
                }

                var sub = await SubscriptionHelper.EnsureDefaultSubscriptionAsync(_db, userId);
                await SubscriptionHelper.ExpireIfNeededAsync(_db, sub);
                return new SubscriptionActionResponse { Success = true, Subscription = sub };
            }
            catch (InvalidOperationException ex)
            {
                return new SubscriptionActionResponse { Success = false, Message = ex.Message };
            }
            catch (Exception ex)
            {
                return new SubscriptionActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<SubscriptionActionResponse> UpsertSubscriptionAsync(UpsertSubscriptionRequest request)
        {
            try
            {
                var staff = await GetAuthorizedLibrarianAsync();
                if (request == null || string.IsNullOrWhiteSpace(request.UserId))
                {
                    return new SubscriptionActionResponse { Success = false, Message = "Invalid user ID." };
                }

                var normalizedType = SubscriptionHelper.NormalizeType(request.Type);
                if (!SubscriptionHelper.IsSupportedType(normalizedType))
                {
                    return new SubscriptionActionResponse
                    {
                        Success = false,
                        Message = "Subscription type must be none, normal, standard, or premium."
                    };
                }

                var user = await _db.Users.Find(u => u.Id == request.UserId).FirstOrDefaultAsync();
                if (user == null)
                {
                    return new SubscriptionActionResponse { Success = false, Message = "User not found." };
                }

                var sub = await SubscriptionHelper.EnsureDefaultSubscriptionAsync(_db, request.UserId, staff);
                var now = DateTime.UtcNow;

                SubscriptionHelper.ApplyPlan(sub, normalizedType, now, staff);
                await _db.Subscriptions.ReplaceOneAsync(s => s.Id == sub.Id, sub);
                await _db.ActivityLogs.InsertOneAsync(CreateSubscriptionLog(sub, staff));

                return new SubscriptionActionResponse
                {
                    Success = true,
                    Message = "Subscription updated successfully.",
                    Subscription = sub
                };
            }
            catch (InvalidOperationException ex)
            {
                return new SubscriptionActionResponse { Success = false, Message = ex.Message };
            }
            catch (Exception ex)
            {
                return new SubscriptionActionResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
