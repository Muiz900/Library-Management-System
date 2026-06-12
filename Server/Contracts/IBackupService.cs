using System.ServiceModel;
using System.Threading.Tasks;
using Server.DTOs;

namespace Server.Contracts
{
    [ServiceContract]
    public interface IBackupService
    {
        [OperationContract]
        Task<BackupActionResponse> CreateDatabaseBackupAsync();

        [OperationContract]
        Task<BackupListResponse> GetDatabaseBackupsAsync();

        [OperationContract]
        Task<BackupActionResponse> RestoreDatabaseBackupAsync(RestoreBackupRequest request);

        [OperationContract]
        Task<BaseResponse> DeleteDatabaseBackupAsync(string backupId);
    }
}
