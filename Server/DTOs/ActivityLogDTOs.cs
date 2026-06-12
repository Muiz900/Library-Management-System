using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class ActivityLogListResponse : BaseResponse
    {
        [DataMember]
        public int Count { get; set; }

        [DataMember]
        public List<ActivityLog> Logs { get; set; }
    }
}
