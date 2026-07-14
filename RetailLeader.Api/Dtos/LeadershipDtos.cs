namespace RetailLeader.Api.Dtos;

// ───── Request DTOs ─────

public class AcquireLeadershipRequest
{
    public string OfficeId { get; set; } = string.Empty;
    public Guid MachineId { get; set; }
}

public class RenewLeadershipRequest
{
    public string OfficeId { get; set; } = string.Empty;
    public Guid MachineId { get; set; }
    public long Version { get; set; }
}

// ───── Response DTO ─────

public class LeadershipResponse
{
    public string OfficeId { get; set; } = string.Empty;
    public Guid? LeaderMachineId { get; set; }
    public DateTime? LeaseExpiryUtc { get; set; }
    public long Version { get; set; }
    public bool IsExpired { get; set; }
    public string Message { get; set; } = string.Empty;
}
