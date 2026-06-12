using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface ISubscriptionService
    {
        [OperationContract]
        Task<SubscriptionListResponse> GetAllSubscriptionsAsync();

        [OperationContract]
        Task<SubscriptionActionResponse> GetSubscriptionByUserAsync(string userId);

        [OperationContract]
        Task<SubscriptionActionResponse> UpsertSubscriptionAsync(UpsertSubscriptionRequest request);
    }
}
