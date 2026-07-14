namespace RetailLeader.Api.Dtos;

// ───── Request DTOs ─────

public class RegisterMachineRequest
{
    public string MachineName { get; set; } = string.Empty;
    public string OfficeId { get; set; } = string.Empty;
    public string MachineType { get; set; } = string.Empty;
    public bool IsEligible { get; set; }
}

public class HeartbeatRequest
{
    public Guid MachineId { get; set; }
}

// ───── Response DTO ─────

public class MachineResponse
{
    public Guid MachineId { get; set; }
    public string MachineName { get; set; } = string.Empty;
    public string OfficeId { get; set; } = string.Empty;
    public string MachineType { get; set; } = string.Empty;
    public bool IsEligible { get; set; }
    public DateTime LastHeartbeatUtc { get; set; }
    public bool IsActive { get; set; }
    /// <summary>True if a heartbeat was received within the last 30 seconds.</summary>
    public bool IsOnline { get; set; }
    public string Message { get; set; } = string.Empty;
}
