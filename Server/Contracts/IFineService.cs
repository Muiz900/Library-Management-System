using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IFineService
    {
        [OperationContract]
        Task<FineActionResponse> PayFineAsync(PayFineRequest request);

        [OperationContract]
        Task<FineListResponse> GetFineHistoryAsync(string status, string userId, string fineType);

        [OperationContract]
        Task<FineListResponse> GetMyFineRecordsAsync();

        [OperationContract]
        Task<FineListResponse> GetOutstandingFinesAsync();

        [OperationContract]
        Task<CollectFineResponse> CollectFineByBorrowIdAsync(CollectFineByBorrowIdRequest request);
    }
}
