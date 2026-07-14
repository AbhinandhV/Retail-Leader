namespace RetailLeader.Worker;

/// <summary>
/// Thread-safe shared state between background services.
/// Holds the machine's registration ID and current leadership status.
/// </summary>
public class WorkerState
{
    private readonly object _lock = new();

    public Guid MachineId { get; private set; }
    public bool IsRegistered => MachineId != Guid.Empty;
    public bool IsLeader { get; private set; }
    public long LeadershipVersion { get; private set; }

    public void SetRegistered(Guid machineId)
    {
        lock (_lock)
        {
            MachineId = machineId;
        }
    }

    public void SetLeader(long version)
    {
        lock (_lock)
        {
            IsLeader = true;
            LeadershipVersion = version;
        }
    }

    public void ClearLeader()
    {
        lock (_lock)
        {
            IsLeader = false;
            LeadershipVersion = 0;
        }
    }
}
