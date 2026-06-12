using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Runtime.Serialization;
using System;
using System.Collections.Generic;

namespace Server.Models
{
    [DataContract]
    public class Book
    {
        [DataMember]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        public string Title { get; set; }

        [DataMember]
        public string Author { get; set; }

        [DataMember]
        public string Isbn { get; set; }

        [DataMember]
        public double Price { get; set; }

        [DataMember]
        public BookActor CreatedBy { get; set; }

        [DataMember]
        public BookActor UpdatedBy { get; set; }

        [DataMember]
        public DateTime CreatedAt { get; set; }

        [DataMember]
        public DateTime UpdatedAt { get; set; }

        [DataMember]
        [BsonIgnore]
        public string DisplayStatus { get; set; }

        [DataMember]
        [BsonIgnore]
        public int TotalCopies { get; set; }

        [DataMember]
        [BsonIgnore]
        public int AvailableCopies { get; set; }

        [DataMember]
        [BsonIgnore]
        public int UnavailableCopies { get; set; }

        [DataMember]
        [BsonIgnore]
        public int ActiveReservations { get; set; }

        [DataMember]
        [BsonIgnore]
        public List<Copy> Copies { get; set; }

        public Book()
        {
            Price = 0;
            CreatedBy = new BookActor();
            UpdatedBy = new BookActor();
            DisplayStatus = "UNAVAILABLE";
            Copies = new List<Copy>();
        }
    }

    [DataContract]
    public class BookActor
    {
        [DataMember]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public string Role { get; set; }

        public BookActor()
        {
            Name = "";
            Role = "";
        }
    }
}
