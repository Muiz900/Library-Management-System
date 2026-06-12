using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class BaseResponse
    {
        [DataMember]
        public bool Success { get; set; }

        [DataMember]
        public string Message { get; set; }
    }

    [DataContract]
    public class LoginResponse : BaseResponse
    {
        [DataMember]
        public string Role { get; set; }

        [DataMember]
        public string Token { get; set; }

        [DataMember]
        public string UserName { get; set; }
    }

    [DataContract]
    public class RegisterRequest
    {
        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public string Email { get; set; }

        [DataMember]
        public string Password { get; set; }
    }

    [DataContract]
    public class VerifyOtpRequest
    {
        [DataMember]
        public string Email { get; set; }

        [DataMember]
        public string Otp { get; set; }
    }

    [DataContract]
    public class LoginRequest
    {
        [DataMember]
        public string Email { get; set; }

        [DataMember]
        public string Password { get; set; }

        [DataMember]
        public string Role { get; set; }
    }

    [DataContract]
    public class ForgotPasswordRequest
    {
        [DataMember]
        public string Email { get; set; }
    }

    [DataContract]
    public class ResetPasswordRequest
    {
        [DataMember]
        public string Token { get; set; }

        [DataMember]
        public string Password { get; set; }

        [DataMember]
        public string ConfirmPassword { get; set; }
    }

    [DataContract]
    public class UpdatePasswordRequest
    {
        [DataMember]
        public string CurrentPassword { get; set; }

        [DataMember]
        public string NewPassword { get; set; }

        [DataMember]
        public string ConfirmNewPassword { get; set; }
    }

    [DataContract]
    public class GetUserResponse : BaseResponse
    {
        [DataMember]
        public User User { get; set; }
    }
}
