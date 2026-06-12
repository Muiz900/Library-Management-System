using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IUserService
    {
        [OperationContract]
        Task<GetAllUsersResponse> GetAllUsersAsync();

        [OperationContract]
        Task<UserActionResponse> CreateUserAccountByAdminAsync(CreateUserAccountRequest request);

        [OperationContract]
        Task<UserActionResponse> UpdateUserAccountByAdminAsync(UpdateUserAccountRequest request);

        [OperationContract]
        Task<UserActionResponse> ToggleUserStatusAsync(ToggleUserStatusRequest request);

        [OperationContract]
        Task<BaseResponse> DeleteUserAccountAsync(string id);
    }
}
