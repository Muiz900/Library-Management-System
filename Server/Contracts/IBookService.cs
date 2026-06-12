using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IBookService
    {
        [OperationContract]
        Task<GetAllBooksResponse> GetAllBooksAsync();

        [OperationContract]
        Task<BookActionResponse> CreateBookAsync(CreateBookRequest request);

        [OperationContract]
        Task<BookActionResponse> UpdateBookAsync(UpdateBookRequest request);

        [OperationContract]
        Task<BaseResponse> DeleteBookAsync(string id);

        [OperationContract]
        Task<BookActionResponse> AddBookCopiesAsync(AddBookCopiesRequest request);

        [OperationContract]
        Task<CopyActionResponse> UpdateCopyConditionAsync(UpdateCopyConditionRequest request);

        [OperationContract]
        Task<CopyActionResponse> UpdateCopyLocationAsync(UpdateCopyLocationRequest request);

        [OperationContract]
        Task<CopyDeleteResponse> DeleteBookCopyAsync(string copyId);
    }
}
