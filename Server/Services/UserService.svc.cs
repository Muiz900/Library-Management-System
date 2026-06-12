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
    public class UserService : IUserService
    {
        private readonly MongoContext _db = new MongoContext();

        public async Task<GetAllUsersResponse> GetAllUsersAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(user, "admin", "librarian", "librarianAssistant");
                
                var users = await _db.Users.Find(_ => true).SortByDescending(u => u.CreatedAt).ToListAsync();
                foreach(var u in users) u.Password = null;

                return new GetAllUsersResponse { Success = true, Users = users };
            }
            catch (Exception ex)
            {
                return new GetAllUsersResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<UserActionResponse> CreateUserAccountByAdminAsync(CreateUserAccountRequest request)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var adminUser = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(adminUser, "admin");

                var normalizedEmail = ValidationHelper.NormalizeEmail(request.Email);
                var normalizedRole = request.Role?.Trim();

                if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(normalizedRole))
                {
                    return new UserActionResponse { Success = false, Message = "Please fill in all required fields." };
                }

                if (!ValidationHelper.IsValidEmailFormat(normalizedEmail))
                {
                    return new UserActionResponse { Success = false, Message = "Please provide a valid email address." };
                }

                if (normalizedRole != "librarian" && normalizedRole != "librarianAssistant" && normalizedRole != "supplier" && normalizedRole != "user")
                {
                    return new UserActionResponse { Success = false, Message = "Invalid role for account creation. Allowed roles: librarian, librarianAssistant, supplier, user." };
                }

                if (request.Password.Length < 8 || request.Password.Length > 16)
                {
                    return new UserActionResponse { Success = false, Message = "Password must be between 8 and 16 characters." };
                }

                var exists = await _db.Users.Find(u => u.Email == normalizedEmail).FirstOrDefaultAsync();
                if (exists != null)
                {
                    return new UserActionResponse { Success = false, Message = "A user with this email already exists." };
                }

                var hashedPassword = PasswordHelper.HashPassword(request.Password);
                var account = new User
                {
                    Name = request.Name.Trim(),
                    Email = normalizedEmail,
                    Password = hashedPassword,
                    Role = normalizedRole,
                    AccountVerified = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _db.Users.InsertOneAsync(account);
                await SubscriptionHelper.EnsureDefaultSubscriptionAsync(_db, account.Id, adminUser);
                await ActivityLogger.LogAsync(_db, "CREATE_USER_ACCOUNT", "user", "User", account.Id, adminUser);
                account.Password = null;

                return new UserActionResponse { Success = true, Message = "User account created successfully.", Account = account };
            }
            catch (Exception ex)
            {
                return new UserActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<UserActionResponse> UpdateUserAccountByAdminAsync(UpdateUserAccountRequest request)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var adminUser = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(adminUser, "admin");

                var user = await _db.Users.Find(u => u.Id == request.Id).FirstOrDefaultAsync();
                if (user == null) return new UserActionResponse { Success = false, Message = "User not found." };

                if (user.Role == "admin")
                {
                    return new UserActionResponse { Success = false, Message = "Admin account cannot be updated from this route." };
                }

                var update = Builders<User>.Update.Set(u => u.UpdatedAt, DateTime.UtcNow);

                if (!string.IsNullOrWhiteSpace(request.Name))
                {
                    update = update.Set(u => u.Name, request.Name.Trim());
                }

                if (!string.IsNullOrWhiteSpace(request.Email))
                {
                    var normalizedEmail = ValidationHelper.NormalizeEmail(request.Email);
                    if (!ValidationHelper.IsValidEmailFormat(normalizedEmail))
                        return new UserActionResponse { Success = false, Message = "Please provide a valid email address." };

                    var duplicate = await _db.Users.Find(u => u.Email == normalizedEmail && u.Id != user.Id).FirstOrDefaultAsync();
                    if (duplicate != null) return new UserActionResponse { Success = false, Message = "Email is already in use." };

                    update = update.Set(u => u.Email, normalizedEmail);
                }

                if (!string.IsNullOrWhiteSpace(request.Role))
                {
                    var normalizedRole = request.Role.Trim();
                    if (normalizedRole != "librarian" && normalizedRole != "librarianAssistant" && normalizedRole != "supplier" && normalizedRole != "user")
                    {
                        return new UserActionResponse { Success = false, Message = "Invalid role. Allowed roles: librarian, librarianAssistant, supplier, user." };
                    }
                    update = update.Set(u => u.Role, normalizedRole);
                }

                if (!string.IsNullOrWhiteSpace(request.Password))
                {
                    if (request.Password.Length < 8 || request.Password.Length > 16)
                    {
                        return new UserActionResponse { Success = false, Message = "Password must be between 8 and 16 characters." };
                    }
                    update = update.Set(u => u.Password, PasswordHelper.HashPassword(request.Password));
                }

                await _db.Users.UpdateOneAsync(u => u.Id == request.Id, update);
                await SubscriptionHelper.EnsureDefaultSubscriptionAsync(_db, request.Id, adminUser);
                var updatedUser = await _db.Users.Find(u => u.Id == request.Id).FirstOrDefaultAsync();
                await ActivityLogger.LogAsync(_db, "UPDATE_USER_ACCOUNT", "user", "User", updatedUser.Id, adminUser);
                updatedUser.Password = null;

                return new UserActionResponse { Success = true, Message = "User account updated successfully.", Account = updatedUser };
            }
            catch (Exception ex)
            {
                return new UserActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<UserActionResponse> ToggleUserStatusAsync(ToggleUserStatusRequest request)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var adminUser = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(adminUser, "admin");

                var user = await _db.Users.Find(u => u.Id == request.Id).FirstOrDefaultAsync();
                if (user == null) return new UserActionResponse { Success = false, Message = "User not found." };
                if (user.Role == "admin") return new UserActionResponse { Success = false, Message = "Admin account status cannot be changed." };

                var update = Builders<User>.Update
                    .Set(u => u.IsActive, request.IsActive)
                    .Set(u => u.UpdatedAt, DateTime.UtcNow);

                await _db.Users.UpdateOneAsync(u => u.Id == request.Id, update);
                user.IsActive = request.IsActive;
                await ActivityLogger.LogAsync(_db, request.IsActive ? "ACTIVATE_USER_ACCOUNT" : "DEACTIVATE_USER_ACCOUNT", "user", "User", user.Id, adminUser);
                user.Password = null;

                return new UserActionResponse { Success = true, Message = request.IsActive ? "User account activated successfully." : "User account deactivated successfully.", Account = user };
            }
            catch (Exception ex)
            {
                return new UserActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BaseResponse> DeleteUserAccountAsync(string id)
        {
            try
            {
                var adminId = AuthValidator.ValidateAndGetUserId();
                var adminUser = await _db.Users.Find(u => u.Id == adminId).FirstOrDefaultAsync();
                AuthValidator.AuthorizeRole(adminUser, "admin");

                var user = await _db.Users.Find(u => u.Id == id).FirstOrDefaultAsync();
                if (user == null) return new BaseResponse { Success = false, Message = "User not found." };
                if (user.Role == "admin") return new BaseResponse { Success = false, Message = "Admin account cannot be deleted." };

                var now = DateTime.UtcNow;

                var activeBorrows = await _db.BorrowBooks.Find(b => b.UserId == user.Id && b.Status == "ACTIVE").ToListAsync();
                foreach (var borrow in activeBorrows)
                {
                    borrow.Status = "LOST";
                    borrow.ReturnDate = now;
                    await _db.BorrowBooks.ReplaceOneAsync(b => b.Id == borrow.Id, borrow);

                    if (!string.IsNullOrEmpty(borrow.CopyId))
                        await _db.Copies.UpdateOneAsync(c => c.Id == borrow.CopyId, Builders<Copy>.Update.Set(c => c.Status, "LOST"));

                    double lostAmount = LibraryWorkflowService.CalculateLostAmount(borrow.BookSnapshot?.Price ?? 0);
                    var existingOverdue = await _db.Fines.Find(f => f.BorrowId == borrow.Id && f.FineType == "OVERDUE" && f.IsPaid == false).FirstOrDefaultAsync();
                    
                    if (existingOverdue != null)
                    {
                        existingOverdue.FineType = "LOST";
                        existingOverdue.Amount = lostAmount;
                        existingOverdue.CopyId = borrow.CopyId;
                        existingOverdue.Metadata = existingOverdue.Metadata ?? new FineMetadata();
                        existingOverdue.Metadata.DaysOverdue = 0;
                        existingOverdue.Metadata.LevelDrop = 0;
                        existingOverdue.Metadata.Notes = "Lost fine generated due to account deletion with active borrow.";
                        await _db.Fines.ReplaceOneAsync(f => f.Id == existingOverdue.Id, existingOverdue);
                    }
                    else
                    {
                        var fine = new Fine
                        {
                            FineId = Guid.NewGuid().ToString("N").Substring(0, 8),
                            BorrowId = borrow.Id,
                            UserId = null,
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
                                Notes = "Lost fine generated due to account deletion with active borrow."
                            },
                            CreatedAt = now,
                            UpdatedAt = now
                        };
                        await _db.Fines.InsertOneAsync(fine);
                    }
                }

                await _db.Reservations.DeleteManyAsync(r => r.UserId == user.Id);
                await _db.Subscriptions.DeleteManyAsync(s => s.UserId == user.Id);

                await _db.BorrowBooks.UpdateManyAsync(b => b.UserId == user.Id, Builders<BorrowBook>.Update.Set(b => b.UserId, null));
                await _db.Fines.UpdateManyAsync(f => f.UserId == user.Id, Builders<Fine>.Update.Set(f => f.UserId, null));

                if (user.Role == "supplier")
                {
                    await _db.Orders.DeleteManyAsync(o => o.SupplierId == user.Id && o.Status != "CONFIRMED");
                    await _db.Orders.UpdateManyAsync(o => o.SupplierId == user.Id && o.Status == "CONFIRMED", Builders<Order>.Update.Set(o => o.SupplierId, null));
                }
                else
                {
                    await _db.Orders.UpdateManyAsync(o => o.SupplierId == user.Id, Builders<Order>.Update.Set(o => o.SupplierId, null));
                }

                await _db.Users.DeleteOneAsync(u => u.Id == id);
                await ActivityLogger.LogAsync(_db, "DELETE_USER_ACCOUNT", "user", "User", id, adminUser);

                return new BaseResponse { Success = true, Message = "User account deleted successfully." };
            }
            catch (Exception ex)
            {
                return new BaseResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
