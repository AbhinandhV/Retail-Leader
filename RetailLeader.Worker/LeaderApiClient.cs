using System.Net.Http.Json;

namespace RetailLeader.Worker;

/// <summary>
/// Typed HTTP client that wraps all calls to the RetailLeader API.
/// </summary>
public class LeaderApiClient
{
    private readonly HttpClient _http;

    public LeaderApiClient(HttpClient http)
    {
        _http = http;
    }

    // ───── Machines ─────

    public async Task<MachineResponse?> RegisterAsync(string machineName, string officeId, string machineType, bool isEligible)
    {
        var response = await _http.PostAsJsonAsync("api/machines/register", new
        {
            machineName,
            officeId,
            machineType,
            isEligible
        });

        return await response.Content.ReadFromJsonAsync<MachineResponse>();
    }

    public async Task<MachineResponse?> HeartbeatAsync(Guid machineId)
    {
        var response = await _http.PostAsJsonAsync("api/machines/heartbeat", new
        {
            machineId
        });

        return await response.Content.ReadFromJsonAsync<MachineResponse>();
    }

    // ───── Leadership ─────

    public async Task<LeadershipResponse?> GetLeadershipAsync(string officeId)
    {
        var response = await _http.GetAsync($"api/leadership/{officeId}");
        return await response.Content.ReadFromJsonAsync<LeadershipResponse>();
    }

    public async Task<LeadershipResponse?> AcquireLeadershipAsync(string officeId, Guid machineId)
    {
        var response = await _http.PostAsJsonAsync("api/leadership/acquire", new
        {
            officeId,
            machineId
        });

        return await response.Content.ReadFromJsonAsync<LeadershipResponse>();
    }

    public async Task<LeadershipResponse?> RenewLeadershipAsync(string officeId, Guid machineId, long version)
    {
        var response = await _http.PostAsJsonAsync("api/leadership/renew", new
        {
            officeId,
            machineId,
            version
        });

        return await response.Content.ReadFromJsonAsync<LeadershipResponse>();
    }

    // ───── Tasks ─────

    public async Task<TaskExecutionResponse?> StartTaskAsync(string officeId, Guid machineId, long leadershipVersion, string taskName)
    {
        var response = await _http.PostAsJsonAsync("api/tasks/start", new
        {
            officeId,
            machineId,
            leadershipVersion,
            taskName
        });

        return await response.Content.ReadFromJsonAsync<TaskExecutionResponse>();
    }

    public async Task<TaskExecutionResponse?> CompleteTaskAsync(Guid taskExecutionId, Guid machineId, long leadershipVersion, string? resultPayload)
    {
        var response = await _http.PostAsJsonAsync("api/tasks/complete", new
        {
            taskExecutionId,
            machineId,
            leadershipVersion,
            resultPayload
        });

        return await response.Content.ReadFromJsonAsync<TaskExecutionResponse>();
    }

    public async Task<TaskExecutionResponse?> FailTaskAsync(Guid taskExecutionId, Guid machineId, long leadershipVersion, string? errorMessage)
    {
        var response = await _http.PostAsJsonAsync("api/tasks/fail", new
        {
            taskExecutionId,
            machineId,
            leadershipVersion,
            errorMessage
        });

        return await response.Content.ReadFromJsonAsync<TaskExecutionResponse>();
    }
}

// ───── Response models (mirroring API DTOs) ─────

public class MachineResponse
{
    public Guid MachineId { get; set; }
    public string MachineName { get; set; } = string.Empty;
    public string OfficeId { get; set; } = string.Empty;
    public string MachineType { get; set; } = string.Empty;
    public bool IsEligible { get; set; }
    public DateTime LastHeartbeatUtc { get; set; }
    public bool IsActive { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class LeadershipResponse
{
    public string OfficeId { get; set; } = string.Empty;
    public Guid? LeaderMachineId { get; set; }
    public DateTime? LeaseExpiryUtc { get; set; }
    public long Version { get; set; }
    public bool IsExpired { get; set; }
    public string Message { get; set; } = string.Empty;
}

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
