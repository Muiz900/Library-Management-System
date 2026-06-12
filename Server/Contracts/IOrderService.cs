using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IOrderService
    {
        [OperationContract]
        Task<OrderActionResponse> CreateOrderAsync(CreateOrderRequest request);

        [OperationContract]
        Task<OrderListResponse> GetOrdersForAdminAsync();

        [OperationContract]
        Task<OrderListResponse> GetAssignedOrdersForSupplierAsync();

        [OperationContract]
        Task<OrderActionResponse> ProcessOrderBySupplierAsync(ProcessOrderRequest request);

        [OperationContract]
        Task<OrderActionResponse> MarkOrderDeliveredAsync(MarkOrderDeliveredRequest request);

        [OperationContract]
        Task<OrderActionResponse> ConfirmOrderByAdminAsync(ConfirmOrderRequest request);
    }
}
