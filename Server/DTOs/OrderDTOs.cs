using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class OrderActionResponse : BaseResponse
    {
        [DataMember]
        public Order Order { get; set; }
    }

    [DataContract]
    public class OrderListResponse : BaseResponse
    {
        [DataMember]
        public List<Order> Orders { get; set; }
    }

    [DataContract]
    public class CreateOrderRequest
    {
        [DataMember]
        public string SupplierId { get; set; }

        [DataMember]
        public string SupplierEmail { get; set; }

        [DataMember]
        public string SupplierName { get; set; }

        [DataMember]
        public List<OrderItem> OrderItems { get; set; }
    }

    [DataContract]
    public class ProcessOrderRequest
    {
        [DataMember]
        public string OrderId { get; set; }

        [DataMember]
        public List<OrderItem> OrderItems { get; set; }
    }

    [DataContract]
    public class MarkOrderDeliveredRequest
    {
        [DataMember]
        public string OrderId { get; set; }
    }

    [DataContract]
    public class ConfirmOrderRequest
    {
        [DataMember]
        public string OrderId { get; set; }
    }
}
