namespace RetailLeader.Api.Dtos;

// ───── Request DTOs ─────

public class StartTaskRequest
{
    public string OfficeId { get; set; } = string.Empty;
    public Guid MachineId { get; set; }
    public long LeadershipVersion { get; set; }
    public string TaskName { get; set; } = string.Empty;
}

public class CompleteTaskRequest
{
    public Guid TaskExecutionId { get; set; }
    public Guid MachineId { get; set; }
    public long LeadershipVersion { get; set; }
    public string? ResultPayload { get; set; }
}

public class FailTaskRequest
{
    public Guid TaskExecutionId { get; set; }
    public Guid MachineId { get; set; }
    public long LeadershipVersion { get; set; }
    public string? ErrorMessage { get; set; }
}

// ───── Response DTO ─────

public class TaskExecutionResponse
{
    public Guid TaskExecutionId { get; set; }
    public string OfficeId { get; set; } = string.Empty;
    public DateTime ExecutionDate { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public Guid LeaderMachineId { get; set; }
    public long LeadershipVersion { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? ResultPayload { get; set; }
    public string? ErrorMessage { get; set; }
    public string Message { get; set; } = string.Empty;
}
