using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IReservationService
    {
        [OperationContract]
        Task<ReservationActionResponse> CreateReservationAsync(CreateReservationRequest request);

        [OperationContract]
        Task<ReservationListResponse> GetMyReservationsAsync();

        [OperationContract]
        Task<ReservationListResponse> GetAllReservationsAsync();

        [OperationContract]
        Task<ReservationActionResponse> UpdateReservationStatusAsync(UpdateReservationStatusRequest request);
    }
}
