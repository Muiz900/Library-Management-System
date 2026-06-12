using System;
using System.Threading.Tasks;
using MongoDB.Driver;
using Server.Contracts;
using Server.Database;
using Server.DTOs;
using Server.Helpers;

namespace Server.Services
{
    public class ActivityLogService : IActivityLogService
    {
        private readonly MongoContext _db = new MongoContext();

        public async Task<ActivityLogListResponse> GetActivityLogsAsync(string module, string action, string fromDate, string toDate, int limit)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");
                
                var builder = Builders<Models.ActivityLog>.Filter;
                var filter = builder.Empty;

                if (!string.IsNullOrEmpty(module))
                    filter &= builder.Eq(l => l.Module, module);

                if (!string.IsNullOrEmpty(action))
                    filter &= builder.Eq(l => l.Action, action);

                if (limit <= 0) limit = 200;

                var list = await _db.ActivityLogs.Find(filter).SortByDescending(l => l.CreatedAt).Limit(limit).ToListAsync();
                return new ActivityLogListResponse { Success = true, Count = list.Count, Logs = list };
            }
            catch (Exception ex)
            {
                return new ActivityLogListResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
