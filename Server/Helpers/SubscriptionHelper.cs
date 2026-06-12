using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Driver;
using Server.Database;
using Server.Models;

namespace Server.Helpers
{
    public sealed class SubscriptionPlanDefinition
    {
        public SubscriptionPlanDefinition(int maxBorrowLimit, int maxReservationLimit, double planPrice)
        {
            MaxBorrowLimit = maxBorrowLimit;
            MaxReservationLimit = maxReservationLimit;
            PlanPrice = planPrice;
        }

        public int MaxBorrowLimit { get; private set; }

        public int MaxReservationLimit { get; private set; }

        public double PlanPrice { get; private set; }
    }

    public static class SubscriptionHelper
    {
        private static readonly IReadOnlyDictionary<string, SubscriptionPlanDefinition> Plans =
            new Dictionary<string, SubscriptionPlanDefinition>(StringComparer.OrdinalIgnoreCase)
            {
                { "none", new SubscriptionPlanDefinition(0, 0, 0) },
                { "normal", new SubscriptionPlanDefinition(2, 1, 500) },
                { "standard", new SubscriptionPlanDefinition(5, 3, 1200) },
                { "premium", new SubscriptionPlanDefinition(10, 6, 2200) }
            };

        public static bool IsSupportedType(string type)
        {
            return !string.IsNullOrWhiteSpace(type) && Plans.ContainsKey(type.Trim());
        }

        public static string NormalizeType(string type)
        {
            return (type ?? string.Empty).Trim().ToLowerInvariant();
        }

        public static Subscription CreateDefaultSubscription(string userId, User actor = null, DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;
            var subscription = new Subscription
            {
                UserId = userId,
                CreatedAt = now,
                UpdatedAt = now
            };

            ApplyPlan(subscription, "none", now, actor);
            return subscription;
        }

        public static void ApplyPlan(Subscription subscription, string type, DateTime? nowUtc = null, User actor = null)
        {
            if (subscription == null)
            {
                throw new ArgumentNullException("subscription");
            }

            var normalizedType = NormalizeType(type);
            if (!IsSupportedType(normalizedType))
            {
                throw new ArgumentException("Unsupported subscription type.", "type");
            }

            var now = nowUtc ?? DateTime.UtcNow;
            var plan = Plans[normalizedType];

            subscription.Type = normalizedType;
            subscription.MaxBorrowLimit = plan.MaxBorrowLimit;
            subscription.MaxReservationLimit = plan.MaxReservationLimit;
            subscription.PlanPrice = plan.PlanPrice;
            subscription.UpdatedByStaffId = actor != null ? actor.Id : null;
            subscription.UpdatedByStaffName = actor != null ? actor.Name : "SYSTEM";
            subscription.UpdatedByRole = actor != null ? actor.Role : "SYSTEM";

            if (normalizedType == "none")
            {
                subscription.StartDate = null;
                subscription.EndDate = null;
                subscription.Status = "NONE";
            }
            else
            {
                subscription.StartDate = now;
                subscription.EndDate = now.AddDays(30);
                subscription.Status = "ACTIVE";
            }

            if (subscription.CreatedAt == default(DateTime))
            {
                subscription.CreatedAt = now;
            }

            subscription.UpdatedAt = now;
        }

        public static async Task<Subscription> EnsureDefaultSubscriptionAsync(MongoContext db, string userId, User actor = null)
        {
            if (db == null)
            {
                throw new ArgumentNullException("db");
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            var existing = await db.Subscriptions.Find(s => s.UserId == userId).FirstOrDefaultAsync();
            if (existing != null)
            {
                return existing;
            }

            var subscription = CreateDefaultSubscription(userId, actor);
            await db.Subscriptions.InsertOneAsync(subscription);
            return subscription;
        }

        public static async Task<int> EnsureDefaultSubscriptionsAsync(MongoContext db, IEnumerable<User> users, User actor = null)
        {
            if (db == null)
            {
                throw new ArgumentNullException("db");
            }

            if (users == null)
            {
                return 0;
            }

            var userIds = users
                .Where(user => user != null && !string.IsNullOrWhiteSpace(user.Id))
                .Select(user => user.Id)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (userIds.Count == 0)
            {
                return 0;
            }

            var existingSubscriptions = await db.Subscriptions
                .Find(Builders<Subscription>.Filter.In(subscription => subscription.UserId, userIds))
                .ToListAsync();

            var existingUserIds = new HashSet<string>(
                existingSubscriptions
                    .Where(subscription => !string.IsNullOrWhiteSpace(subscription.UserId))
                    .Select(subscription => subscription.UserId),
                StringComparer.OrdinalIgnoreCase);

            var missingUserIds = userIds
                .Where(userId => !existingUserIds.Contains(userId))
                .ToList();

            if (missingUserIds.Count == 0)
            {
                return 0;
            }

            var now = DateTime.UtcNow;
            var defaults = missingUserIds
                .Select(userId => CreateDefaultSubscription(userId, actor, now))
                .ToList();

            await db.Subscriptions.InsertManyAsync(defaults);
            return defaults.Count;
        }

        public static async Task<bool> ExpireIfNeededAsync(MongoContext db, Subscription subscription, DateTime? nowUtc = null)
        {
            if (db == null || subscription == null || string.IsNullOrWhiteSpace(subscription.Id))
            {
                return false;
            }

            if (!string.Equals(subscription.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var now = nowUtc ?? DateTime.UtcNow;
            if (subscription.EndDate.HasValue && subscription.EndDate.Value > now)
            {
                return false;
            }

            subscription.Status = "EXPIRED";
            subscription.UpdatedAt = now;

            await db.Subscriptions.UpdateOneAsync(
                sub => sub.Id == subscription.Id,
                Builders<Subscription>.Update
                    .Set(sub => sub.Status, "EXPIRED")
                    .Set(sub => sub.UpdatedAt, now));

            return true;
        }
    }
}
