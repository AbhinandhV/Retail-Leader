using System;

namespace RetailLeader.Api.Models
{
    public class TaskExecution
    {
        public Guid TaskExecutionId { get; set; }
        public string OfficeId { get; set; } = string.Empty;
        public DateTime ExecutionDate { get; set; }
        public string TaskName { get; set; } = string.Empty;
        public Guid LeaderMachineId { get; set; }
        public long LeadershipVersion { get; set; }
        public string Status { get; set; } = string.Empty; // Started, Completed, Failed
        public DateTime StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public string? ResultPayload { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
