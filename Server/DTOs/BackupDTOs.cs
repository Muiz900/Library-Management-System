using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Server.Models;

namespace Server.DTOs
{
    [DataContract]
    public class BackupActionResponse : BaseResponse
    {
        [DataMember]
        public Backup Backup { get; set; }
    }

    [DataContract]
    public class BackupListResponse : BaseResponse
    {
        [DataMember]
        public List<Backup> Backups { get; set; }
    }

    [DataContract]
    public class RestoreBackupRequest
    {
        [DataMember]
        public string BackupId { get; set; }

        [DataMember]
        public string Mode { get; set; } // replace
    }
}
