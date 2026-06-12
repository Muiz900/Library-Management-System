using System;
using System.Threading.Tasks;
using Server.Database;
using Server.Models;

namespace Server.Helpers
{
    public static class ActivityLogger
    {
        public static async Task LogAsync(MongoContext db, string action, string module, string entityType, string entityId, User actor, string ipAddress = null, string userAgent = null)
        {
            try
            {
                var log = new ActivityLog
                {
                    Action = action,
                    Module = module,
                    EntityType = entityType,
                    EntityId = entityId,
                    PerformedBy = actor == null ? null : new ActorSnapshot
                    {
                        Id = actor.Id,
                        Name = actor.Name,
                        Role = actor.Role,
                        Email = actor.Email
                    },
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    CreatedAt = DateTime.UtcNow
                };

                await db.ActivityLogs.InsertOneAsync(log);
            }
            catch
            {
                // Silently swallow logging exceptions so they don't break the main business flow
            }
        }
    }
}
