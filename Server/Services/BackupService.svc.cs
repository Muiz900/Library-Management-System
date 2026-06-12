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
    public class BackupService : IBackupService
    {
        private readonly MongoContext _db = new MongoContext();

        public async Task<BackupActionResponse> CreateDatabaseBackupAsync()
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var adminUser = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(adminUser, "admin");

                var (backupName, filePath, sizeBytes) = await BackupHelper.CreateDatabaseBackupAsync(_db);
                
                var backup = new Backup
                {
                    BackupName = backupName,
                    Status = "created",
                    SizeBytes = sizeBytes,
                    CreatedAt = DateTime.UtcNow
                };

                await _db.Backups.InsertOneAsync(backup);
                await ActivityLogger.LogAsync(_db, "CREATE_DATABASE_BACKUP", "backup", "Backup", backup.Id, adminUser);

                return new BackupActionResponse { Success = true, Message = "Database backup created successfully.", Backup = backup };
            }
            catch (Exception ex)
            {
                return new BackupActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BackupListResponse> GetDatabaseBackupsAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");

                var list = await _db.Backups.Find(_ => true).SortByDescending(b => b.CreatedAt).ToListAsync();
                return new BackupListResponse { Success = true, Backups = list };
            }
            catch (Exception ex)
            {
                return new BackupListResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BackupActionResponse> RestoreDatabaseBackupAsync(RestoreBackupRequest request)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var adminUser = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(adminUser, "admin");
                
                var backup = await _db.Backups.Find(b => b.Id == request.BackupId).FirstOrDefaultAsync();
                if (backup == null)
                    return new BackupActionResponse { Success = false, Message = "Backup not found." };

                var filePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "backups", backup.BackupName);
                await BackupHelper.RestoreDatabaseBackupAsync(_db, filePath, request.Mode ?? "replace");

                var update = Builders<Backup>.Update.Set(b => b.RestoredAt, DateTime.UtcNow);
                await _db.Backups.UpdateOneAsync(b => b.Id == request.BackupId, update);
                backup.RestoredAt = DateTime.UtcNow;

                await ActivityLogger.LogAsync(_db, "RESTORE_DATABASE_BACKUP", "backup", "Backup", backup.Id, adminUser);

                return new BackupActionResponse { Success = true, Message = "Database restored successfully.", Backup = backup };
            }
            catch (Exception ex)
            {
                return new BackupActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BaseResponse> DeleteDatabaseBackupAsync(string backupId)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var adminUser = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(adminUser, "admin");
                
                var backup = await _db.Backups.Find(b => b.Id == backupId).FirstOrDefaultAsync();
                if (backup != null)
                {
                    var filePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "backups", backup.BackupName);
                    BackupHelper.DeleteBackupSnapshot(filePath);
                }

                await _db.Backups.DeleteOneAsync(b => b.Id == backupId);
                await ActivityLogger.LogAsync(_db, "DELETE_DATABASE_BACKUP", "backup", "Backup", backupId, adminUser);

                return new BaseResponse { Success = true, Message = "Backup deleted successfully." };
            }
            catch (Exception ex)
            {
                return new BaseResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
