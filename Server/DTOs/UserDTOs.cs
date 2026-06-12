using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class GetAllUsersResponse : BaseResponse
    {
        [DataMember]
        public List<User> Users { get; set; }
    }

    [DataContract]
    public class CreateUserAccountRequest
    {
        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public string Email { get; set; }

        [DataMember]
        public string Password { get; set; }

        [DataMember]
        public string Role { get; set; }
    }

    [DataContract]
    public class UpdateUserAccountRequest
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public string Email { get; set; }

        [DataMember]
        public string Role { get; set; }

        [DataMember]
        public string Password { get; set; }
    }

    [DataContract]
    public class ToggleUserStatusRequest
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public bool IsActive { get; set; }
    }

    [DataContract]
    public class UserActionResponse : BaseResponse
    {
        [DataMember]
        public User Account { get; set; }
    }
}
