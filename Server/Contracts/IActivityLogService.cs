using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IActivityLogService
    {
        [OperationContract]
        Task<ActivityLogListResponse> GetActivityLogsAsync(string module, string action, string fromDate, string toDate, int limit);
    }
}
