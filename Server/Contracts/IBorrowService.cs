using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IBorrowService
    {
        [OperationContract]
        Task<BorrowSummaryResponse> RecordBookAsync(RecordBookRequest request);

        [OperationContract]
        Task<BorrowSummaryResponse> UpdateRecordAsync(UpdateBorrowRecordRequest request);

        [OperationContract]
        Task<BorrowListResponse> GetAllBorrowRecordsAsync();

        [OperationContract]
        Task<BorrowListResponse> GetMyBorrowRecordsAsync();
    }
}
