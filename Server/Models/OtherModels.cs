using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Server.Models
{
    [DataContract]
    public class Subscription
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        [DataMember]
        [BsonElement("type")]
        public string Type { get; set; } // none, normal, standard, premium

        [DataMember]
        [BsonElement("status")]
        public string Status { get; set; }

        [DataMember]
        [BsonElement("maxBorrowLimit")]
        public int MaxBorrowLimit { get; set; }

        [DataMember]
        [BsonElement("maxReservationLimit")]
        public int MaxReservationLimit { get; set; }

        [DataMember]
        [BsonElement("planPrice")]
        public double PlanPrice { get; set; }

        [DataMember]
        [BsonElement("startDate")]
        public DateTime? StartDate { get; set; }

        [DataMember]
        [BsonElement("endDate")]
        public DateTime? EndDate { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UpdatedByStaffId { get; set; }

        [DataMember]
        [BsonElement("updatedByStaffName")]
        public string UpdatedByStaffName { get; set; }

        [DataMember]
        [BsonElement("updatedByRole")]
        public string UpdatedByRole { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember]
        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    [DataContract]
    public class Order
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string SupplierId { get; set; }

        [DataMember]
        [BsonElement("supplierSnapshot")]
        public ActorSnapshot SupplierSnapshot { get; set; }

        [DataMember]
        [BsonElement("createdByAdmin")]
        public ActorSnapshot CreatedByAdmin { get; set; }

        [DataMember]
        [BsonElement("status")]
        public string Status { get; set; } // PENDING, PROCESSED, DELIVERED, CONFIRMED

        [DataMember]
        [BsonElement("payableTotal")]
        public double PayableTotal { get; set; }

        [DataMember]
        [BsonElement("orderItems")]
        public List<OrderItem> OrderItems { get; set; }

        [DataMember]
        [BsonElement("processedAt")]
        public DateTime? ProcessedAt { get; set; }

        [DataMember]
        [BsonElement("deliveredAt")]
        public DateTime? DeliveredAt { get; set; }

        [DataMember]
        [BsonElement("confirmedAt")]
        public DateTime? ConfirmedAt { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember]
        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    [DataContract]
    public class OrderItem
    {
        [DataMember]
        [BsonElement("title")]
        public string Title { get; set; }

        [DataMember]
        [BsonElement("author")]
        public string Author { get; set; }

        [DataMember]
        [BsonElement("requestedQuantity")]
        public int RequestedQuantity { get; set; }

        [DataMember]
        [BsonElement("availableQuantity")]
        public int AvailableQuantity { get; set; }

        [DataMember]
        [BsonElement("pricePerUnit")]
        public double PricePerUnit { get; set; }

        [DataMember]
        [BsonElement("itemStatus")]
        public string ItemStatus { get; set; }

        [DataMember]
        [BsonElement("note")]
        public string Note { get; set; }
    }

    [DataContract]
    public class ActivityLog
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonElement("action")]
        public string Action { get; set; }

        [DataMember]
        [BsonElement("module")]
        public string Module { get; set; }

        [DataMember]
        [BsonElement("entityType")]
        public string EntityType { get; set; }

        [DataMember]
        [BsonElement("entityId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string EntityId { get; set; }

        [DataMember]
        [BsonElement("performedBy")]
        public ActorSnapshot PerformedBy { get; set; }

        [DataMember]
        [BsonElement("ipAddress")]
        public string IpAddress { get; set; }

        [DataMember]
        [BsonElement("userAgent")]
        public string UserAgent { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    [DataContract]
    public class Backup
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonElement("backupName")]
        public string BackupName { get; set; }

        [DataMember]
        [BsonElement("status")]
        public string Status { get; set; }

        [DataMember]
        [BsonElement("sizeBytes")]
        public long SizeBytes { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember]
        [BsonElement("restoredAt")]
        public DateTime? RestoredAt { get; set; }
    }
}
