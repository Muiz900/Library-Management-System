using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class FineActionResponse : BaseResponse
    {
        [DataMember]
        public Fine Fine { get; set; }
    }

    [DataContract]
    public class FineListResponse : BaseResponse
    {
        [DataMember]
        public int Count { get; set; }

        [DataMember]
        public List<FineRecordDto> Fines { get; set; }
    }

    [DataContract]
    public class FineRecordDto
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string FineId { get; set; }

        [DataMember]
        public string UserId { get; set; }

        [DataMember]
        public string BorrowId { get; set; }

        [DataMember]
        public string BookId { get; set; }

        [DataMember]
        public string CopyId { get; set; }

        [DataMember]
        public string FineType { get; set; }

        [DataMember]
        public double Amount { get; set; }

        [DataMember]
        public bool IsPaid { get; set; }

        [DataMember]
        public DateTime? PaidAt { get; set; }

        [DataMember]
        public ActorSnapshot CollectedBy { get; set; }

        [DataMember]
        public DateTime CreatedAt { get; set; }

        [DataMember]
        public DateTime UpdatedAt { get; set; }

        [DataMember]
        public FineMetadata Metadata { get; set; }

        [DataMember]
        public FineUserDto User { get; set; }

        [DataMember]
        public FineBookDto Book { get; set; }

        [DataMember]
        public FineBorrowDto Borrow { get; set; }

        [DataMember]
        public DateTime? BorrowDate { get; set; }

        [DataMember]
        public DateTime? DueDate { get; set; }

        [DataMember]
        public DateTime? ReturnDate { get; set; }

        [DataMember]
        public int OverdueDays { get; set; }

        [DataMember]
        public double FineAmount { get; set; }

        [DataMember]
        public double OverdueFine { get; set; }

        [DataMember]
        public double DamageFine { get; set; }

        [DataMember]
        public double LostFine { get; set; }

        [DataMember]
        public string PaymentMethod { get; set; }
    }

    [DataContract]
    public class FineUserDto
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public string Email { get; set; }
    }

    [DataContract]
    public class FineBookDto
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Title { get; set; }

        [DataMember]
        public string Author { get; set; }

        [DataMember]
        public string Isbn { get; set; }

        [DataMember]
        public double Price { get; set; }
    }

    [DataContract]
    public class FineBorrowDto
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Status { get; set; }

        [DataMember]
        public DateTime? BorrowDate { get; set; }

        [DataMember]
        public DateTime? DueDate { get; set; }

        [DataMember]
        public DateTime? ReturnDate { get; set; }

        [DataMember]
        public int ConditionAtBorrow { get; set; }

        [DataMember]
        public int? ConditionAtReturn { get; set; }
    }

    [DataContract]
    public class PayFineRequest
    {
        [DataMember]
        public string FineId { get; set; }
    }

    [DataContract]
    public class CollectFineByBorrowIdRequest
    {
        [DataMember]
        public string BorrowId { get; set; }
    }

    [DataContract]
    public class CollectFineResponse : BaseResponse
    {
        [DataMember]
        public int PaidRows { get; set; }

        [DataMember]
        public double TotalAmount { get; set; }
    }
}
