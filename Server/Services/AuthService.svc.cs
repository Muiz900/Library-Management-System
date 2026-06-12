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
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;

        public AuthService()
        {
            var context = new MongoContext();
            _userRepository = new UserRepository(context);
        }

        public async Task<LoginResponse> LoginAsync(LoginRequest request)
        {
            try
            {
                var normalizedEmail = ValidationHelper.NormalizeEmail(request.Email);
                if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return new LoginResponse { Success = false, Message = "Please enter all required fields." };
                }

                var user = await _userRepository.GetUserByEmailAsync(normalizedEmail);
                if (user == null || !user.AccountVerified || string.IsNullOrWhiteSpace(user.Password))
                {
                    return new LoginResponse { Success = false, Message = "Invalid email or password." };
                }


                if (!user.IsActive)
                {
                    return new LoginResponse { Success = false, Message = "This account is deactivated. Please contact admin." };
                }

                if (!PasswordHelper.VerifyPassword(request.Password, user.Password))
                {
                    return new LoginResponse { Success = false, Message = "Invalid email or password." };
                }

                var context = new MongoContext();
                await SubscriptionHelper.EnsureDefaultSubscriptionAsync(context, user.Id);

                var token = JwtHelper.GenerateToken(user.Id);
                return new LoginResponse 
                { 
                    Success = true, 
                    Message = "User logged in successfully.", 
                    Role = user.Role,
                    Token = token,
                    UserName = user.Name
                };
            }
            catch (Exception ex)
            {
                return new LoginResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BaseResponse> LogoutAsync()
        {
            try
            {
                AuthValidator.ValidateAndGetUserId();
                return await Task.FromResult(new BaseResponse { Success = true, Message = "Logged out successfully." });
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new BaseResponse { Success = false, Message = ex.Message });
            }
        }

        public async Task<GetUserResponse> GetUserAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _userRepository.GetUserByIdAsync(userId);
                if (user != null) user.Password = null;
                
                return new GetUserResponse { Success = true, User = user };
            }
            catch (Exception ex)
            {
                return new GetUserResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BaseResponse> UpdatePasswordAsync(UpdatePasswordRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _userRepository.GetUserByIdAsync(userId);
                
                if (user == null)
                {
                    return new BaseResponse { Success = false, Message = "No user record was found for this request." };
                }

                if (string.IsNullOrWhiteSpace(request.CurrentPassword) || 
                    string.IsNullOrWhiteSpace(request.NewPassword) || 
                    string.IsNullOrWhiteSpace(request.ConfirmNewPassword))
                {
                    return new BaseResponse { Success = false, Message = "Please enter all fields" };
                }

                if (request.NewPassword != request.ConfirmNewPassword)
                {
                    return new BaseResponse { Success = false, Message = "Password and confirmation password do not match." };
                }

                if (request.NewPassword.Length < 8 || request.NewPassword.Length > 16)
                {
                    return new BaseResponse { Success = false, Message = "Password must be between 8 and 16 characters." };
                }

                if (!PasswordHelper.VerifyPassword(request.CurrentPassword, user.Password))
                {
                    return new BaseResponse { Success = false, Message = "Current password is incorrect." };
                }

                var context = new MongoContext();
                var update = Builders<User>.Update.Set(u => u.Password, PasswordHelper.HashPassword(request.NewPassword));
                await context.Users.UpdateOneAsync(u => u.Id == userId, update);

                return new BaseResponse { Success = true, Message = "Password updated successfully." };
            }
            catch (Exception ex)
            {
                return new BaseResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
