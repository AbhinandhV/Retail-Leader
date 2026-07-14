using System;

namespace RetailLeader.Api.Models
{
    public class Machine
    {
        public Guid MachineId { get; set; }
        public string MachineName { get; set; } = string.Empty;
        public string OfficeId { get; set; } = string.Empty;
        public string MachineType { get; set; } = string.Empty;
        public bool IsEligible { get; set; }
        public DateTime LastHeartbeatUtc { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    }
}
