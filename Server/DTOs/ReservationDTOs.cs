using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class ReservationActionResponse : BaseResponse
    {
        [DataMember]
        public Reservation Reservation { get; set; }
    }

    [DataContract]
    public class ReservationListResponse : BaseResponse
    {
        [DataMember]
        public int Count { get; set; }

        [DataMember]
        public List<Reservation> Reservations { get; set; }
    }

    [DataContract]
    public class CreateReservationRequest
    {
        [DataMember]
        public string BookId { get; set; }
    }

    [DataContract]
    public class UpdateReservationStatusRequest
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Status { get; set; }

        [DataMember]
        public string CancelReason { get; set; }
    }
}
