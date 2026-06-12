using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Runtime.Serialization;

namespace Server.Models
{
    [DataContract]
    public class DamageRecord
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string BorrowId { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string FineId { get; set; }

        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        [DataMember]
        [BsonElement("userSnapshot")]
        public ActorSnapshot UserSnapshot { get; set; }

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
        [BsonElement("previousCondition")]
        public int PreviousCondition { get; set; }

        [DataMember]
        [BsonElement("newCondition")]
        public int NewCondition { get; set; }

        [DataMember]
        [BsonElement("levelDrop")]
        public int LevelDrop { get; set; }

        [DataMember]
        [BsonElement("fineAmount")]
        public double FineAmount { get; set; }

        [DataMember]
        [BsonElement("description")]
        public string Description { get; set; }

        [DataMember]
        [BsonElement("recordedBy")]
        public ActorSnapshot RecordedBy { get; set; }

        [DataMember]
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
