using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IAuthService
    {
        [OperationContract]
        Task<LoginResponse> LoginAsync(LoginRequest request);

        [OperationContract]
        Task<BaseResponse> LogoutAsync();

        [OperationContract]
        Task<GetUserResponse> GetUserAsync();

        [OperationContract]
        Task<BaseResponse> UpdatePasswordAsync(UpdatePasswordRequest request);
    }
}
