namespace RetailLeader.Worker;

/// <summary>
/// Configuration for this worker machine — loaded from appsettings.json.
/// </summary>
public class WorkerSettings
{
    public string MachineName { get; set; } = string.Empty;
    public string OfficeId { get; set; } = string.Empty;
    public string MachineType { get; set; } = "Workstation";
    public bool IsEligible { get; set; } = true;
    public string ApiBaseUrl { get; set; } = "http://localhost:5174";
    public int HeartbeatIntervalSeconds { get; set; } = 5;
    public int LeaseRenewalIntervalSeconds { get; set; } = 10;

    /// <summary>
    /// List of tasks this worker can execute when it is the leader.
    /// Each task has its own interval and name.
    /// </summary>
    public List<TaskDefinition> Tasks { get; set; } = new();
}

/// <summary>
/// Defines a scheduled task that the leader executes.
/// </summary>
public class TaskDefinition
{
    public string TaskName { get; set; } = string.Empty;
    public int IntervalSeconds { get; set; } = 60;
    public bool Enabled { get; set; } = true;
}
