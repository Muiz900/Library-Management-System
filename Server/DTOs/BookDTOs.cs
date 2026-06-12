using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class GetAllBooksResponse : BaseResponse
    {
        [DataMember]
        public List<Book> Books { get; set; }
    }

    [DataContract]
    public class CreateBookRequest
    {
        [DataMember]
        public string Title { get; set; }

        [DataMember]
        public string Author { get; set; }

        [DataMember]
        public string Isbn { get; set; }

        [DataMember]
        public double Price { get; set; }

        [DataMember]
        public int InitialCopies { get; set; }

        [DataMember]
        public string Section { get; set; }

        [DataMember]
        public string ShelfNo { get; set; }
    }

    [DataContract]
    public class UpdateBookRequest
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
    public class BookActionResponse : BaseResponse
    {
        [DataMember]
        public Book Book { get; set; }
    }

    [DataContract]
    public class CopyActionResponse : BaseResponse
    {
        [DataMember]
        public Copy Copy { get; set; }
    }

    [DataContract]
    public class CopyDeleteResponse : BaseResponse
    {
        [DataMember]
        public bool BookDeleted { get; set; }
    }

    [DataContract]
    public class AddBookCopiesRequest
    {
        [DataMember]
        public string BookId { get; set; }

        [DataMember]
        public int Count { get; set; }

        [DataMember]
        public int ConditionLevel { get; set; }

        [DataMember]
        public string Section { get; set; }

        [DataMember]
        public string ShelfNo { get; set; }
    }

    [DataContract]
    public class UpdateCopyConditionRequest
    {
        [DataMember]
        public string CopyId { get; set; }

        [DataMember]
        public int ConditionLevel { get; set; }

        [DataMember]
        public string Status { get; set; }
    }

    [DataContract]
    public class UpdateCopyLocationRequest
    {
        [DataMember]
        public string CopyId { get; set; }

        [DataMember]
        public string Section { get; set; }

        [DataMember]
        public string ShelfNo { get; set; }
    }
}
