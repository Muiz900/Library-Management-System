using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Server.Models
{
    [DataContract]
    public class BorrowBook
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
        [BsonElement("copySnapshot")]
        public CopySnapshot CopySnapshot { get; set; }

        [DataMember]
        [BsonElement("borrowDate")]
        public DateTime BorrowDate { get; set; }

        [DataMember]
        [BsonElement("dueDate")]
        public DateTime DueDate { get; set; }

        [DataMember]
        [BsonElement("returnDate")]
        public DateTime? ReturnDate { get; set; }

        [DataMember]
        [BsonElement("dueSoonReminderSentAt")]
        public DateTime? DueSoonReminderSentAt { get; set; }

        [DataMember]
        [BsonElement("lostAt")]
        public DateTime? LostAt { get; set; }

        [DataMember]
        [BsonElement("status")]
        public string Status { get; set; } = "ACTIVE"; // ACTIVE, RETURNED, LOST

        [DataMember]
        [BsonElement("conditionAtBorrow")]
        public int ConditionAtBorrow { get; set; }

        [DataMember]
        [BsonElement("conditionAtReturn")]
        public int? ConditionAtReturn { get; set; }

        [DataMember]
        [BsonElement("issuedBy")]
        public ActorSnapshot IssuedBy { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember]
        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    [DataContract]
    public class UserSnapshot
    {
        [DataMember]
        [BsonElement("id")]
        public string Id { get; set; }
        [DataMember]
        [BsonElement("name")]
        public string Name { get; set; }
        [DataMember]
        [BsonElement("email")]
        public string Email { get; set; }
    }

    [DataContract]
    public class BookSnapshot
    {
        [DataMember]
        [BsonElement("id")]
        public string Id { get; set; }
        [DataMember]
        [BsonElement("title")]
        public string Title { get; set; }
        [DataMember]
        [BsonElement("author")]
        public string Author { get; set; }
        [DataMember]
        [BsonElement("isbn")]
        public string Isbn { get; set; }
        [DataMember]
        [BsonElement("price")]
        public double Price { get; set; }
    }

    [DataContract]
    public class CopySnapshot
    {
        [DataMember]
        [BsonElement("id")]
        public string Id { get; set; }
        [DataMember]
        [BsonElement("copyCode")]
        public string CopyCode { get; set; }
    }

    [DataContract]
    public class ActorSnapshot
    {
        [DataMember]
        [BsonElement("id")]
        public string Id { get; set; }
        [DataMember]
        [BsonElement("name")]
        public string Name { get; set; }
        [DataMember]
        [BsonElement("role")]
        public string Role { get; set; }
        [DataMember]
        [BsonElement("email")]
        public string Email { get; set; }
    }

    [DataContract]
    public class Copy
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string BookId { get; set; }

        [DataMember]
        [BsonElement("copyCode")]
        public string CopyCode { get; set; }

        [DataMember]
        [BsonElement("status")]
        public string Status { get; set; } = "AVAILABLE"; // AVAILABLE, UNAVAILABLE, LOST

        [DataMember]
        [BsonElement("conditionLevel")]
        public int ConditionLevel { get; set; } = 4;

        [DataMember]
        [BsonElement("section")]
        public string Section { get; set; }

        [DataMember]
        [BsonElement("shelfNo")]
        public string ShelfNo { get; set; }
        
        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember]
        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
