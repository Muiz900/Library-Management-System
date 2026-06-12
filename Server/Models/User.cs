using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Runtime.Serialization;
using System;

namespace Server.Models
{
    [DataContract]
    public class User
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public string Email { get; set; }

        [DataMember]
        public string Password { get; set; }

        [DataMember]
        public string Role { get; set; }

        [DataMember]
        public bool AccountVerified { get; set; }

        [DataMember]
        public bool IsActive { get; set; }

        [DataMember]
        public int? VerificationCode { get; set; }

        [DataMember]
        public DateTime? VerificationCodeExpire { get; set; }

        [DataMember]
        public string ResetPasswordToken { get; set; }

        [DataMember]
        public DateTime? ResetPasswordExpire { get; set; }

        [DataMember]
        public DateTime CreatedAt { get; set; }

        [DataMember]
        public DateTime UpdatedAt { get; set; }

        public User()
        {
            Role = "user";
            AccountVerified = false;
            IsActive = true;
        }
    }
}
