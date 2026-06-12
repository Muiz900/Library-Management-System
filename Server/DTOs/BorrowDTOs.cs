using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class BorrowActionResponse : BaseResponse
    {
        [DataMember]
        public BorrowBook Borrow { get; set; }
    }

    [DataContract]
    public class BorrowListResponse : BaseResponse
    {
        [DataMember]
        public List<BorrowBook> Borrows { get; set; }
    }

    [DataContract]
    public class RecordBookRequest
    {
        [DataMember]
        public string UserId { get; set; }

        [DataMember]
        public string BookId { get; set; }

        [DataMember]
        public string Email { get; set; } // for legacy support
    }

    [DataContract]
    public class UpdateBorrowRecordRequest
    {
        [DataMember]
        public string BorrowId { get; set; }

        [DataMember]
        public string BookId { get; set; } // for legacy support

        [DataMember]
        public string Email { get; set; } // for legacy support

        [DataMember]
        public int? ConditionAtReturn { get; set; }

        [DataMember]
        public string Description { get; set; }

        [DataMember]
        public string ReturnOutcome { get; set; } // RETURNED or LOST
    }

    [DataContract]
    public class BorrowSummaryResponse : BorrowActionResponse
    {
        [DataMember]
        public FineSummary Fine { get; set; }

        [DataMember]
        public FineBreakdown FineBreakdown { get; set; }
    }

    [DataContract]
    public class FineSummary
    {
        [DataMember]
        public double Total { get; set; }
        [DataMember]
        public double OverdueFine { get; set; }
        [DataMember]
        public double DamageFine { get; set; }
        [DataMember]
        public double LostFine { get; set; }
        [DataMember]
        public int DamageLevelDrop { get; set; }
    }

    [DataContract]
    public class FineBreakdown
    {
        [DataMember]
        public string ReturnOutcome { get; set; }
        [DataMember]
        public int OverdueDays { get; set; }
        [DataMember]
        public double OverdueAmount { get; set; }
        [DataMember]
        public double DamageAmount { get; set; }
        [DataMember]
        public double LostAmount { get; set; }
        [DataMember]
        public int DroppedLevels { get; set; }
    }
}
