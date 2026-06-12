using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Runtime.Serialization;

namespace Server.Models
{
    [DataContract]
    public class Fine
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonElement("fineId")]
        public string FineId { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        [DataMember]
        [BsonElement("userSnapshot")]
        public UserSnapshot UserSnapshot { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string BorrowId { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("bookId")]
        public string BookId { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("copyId")]
        public string CopyId { get; set; }

        [DataMember]
        [BsonElement("bookSnapshot")]
        public BookSnapshot BookSnapshot { get; set; }

        [DataMember]
        [BsonElement("fineType")]
        public string FineType { get; set; } // OVERDUE, DAMAGE, LOST

        [DataMember]
        [BsonElement("amount")]
        public double Amount { get; set; }

        [DataMember]
        [BsonElement("isPaid")]
        public bool IsPaid { get; set; }

        [DataMember]
        [BsonElement("paidAt")]
        public DateTime? PaidAt { get; set; }

        [DataMember]
        [BsonElement("collectedBy")]
        public ActorSnapshot CollectedBy { get; set; }

        [DataMember]
        [BsonElement("metadata")]
        public FineMetadata Metadata { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember]
        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    [DataContract]
    public class FineMetadata
    {
        [DataMember]
        [BsonElement("daysOverdue")]
        public int DaysOverdue { get; set; }

        [DataMember]
        [BsonElement("levelDrop")]
        public int LevelDrop { get; set; }

        [DataMember]
        [BsonElement("notes")]
        public string Notes { get; set; }
    }

    [DataContract]
    public class Reservation
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        [DataMember]
        [BsonElement("userSnapshot")]
        public UserSnapshot UserSnapshot { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string BookId { get; set; }

        [DataMember]
        [BsonElement("bookSnapshot")]
        public BookSnapshot BookSnapshot { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string CopyId { get; set; }

        [DataMember]
        [BsonElement("reservedAt")]
        public DateTime? ReservedAt { get; set; }

        [DataMember]
        [BsonElement("pickupNotifiedAt")]
        public DateTime? PickupNotifiedAt { get; set; }

        [DataMember]
        [BsonElement("status")]
        public string Status { get; set; } // PENDING, RESERVED, FULFILLED, CANCELLED, EXPIRED

        [DataMember]
        [BsonElement("requestedAt")]
        public DateTime RequestedAt { get; set; }

        [DataMember]
        [BsonElement("pendingExpiresAt")]
        public DateTime? PendingExpiresAt { get; set; }

        [DataMember]
        [BsonElement("reservedUntil")]
        public DateTime? ReservedUntil { get; set; }

        [DataMember]
        [BsonElement("fulfilledAt")]
        public DateTime? FulfilledAt { get; set; }

        [DataMember]
        [BsonElement("managedBy")]
        public ActorSnapshot ManagedBy { get; set; }

        [DataMember]
        [BsonElement("cancelReason")]
        public string CancelReason { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember]
        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
