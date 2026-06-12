using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class SubscriptionActionResponse : BaseResponse
    {
        [DataMember]
        public Subscription Subscription { get; set; }
    }

    [DataContract]
    public class SubscriptionListResponse : BaseResponse
    {
        [DataMember]
        public int Count { get; set; }

        [DataMember]
        public List<Subscription> Subscriptions { get; set; }
    }

    [DataContract]
    public class UpsertSubscriptionRequest
    {
        [DataMember]
        public string UserId { get; set; }

        [DataMember]
        public string Type { get; set; } // none, normal, standard, premium
    }
}
