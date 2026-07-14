using System;

namespace RetailLeader.Api.Models
{
    public class Leadership
    {
        public string OfficeId { get; set; } = string.Empty;
        public Guid? LeaderMachineId { get; set; }
        public DateTime? LeaseExpiryUtc { get; set; }
        public long Version { get; set; } = 0;
        public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    }
}
