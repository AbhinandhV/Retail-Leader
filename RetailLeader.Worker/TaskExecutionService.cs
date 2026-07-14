using Microsoft.Extensions.Options;

namespace RetailLeader.Worker;

/// <summary>
/// Runs scheduled tasks when this machine is the leader.
/// Supports multiple tasks with independent intervals.
/// Only executes if IsLeader is true.
/// </summary>
public class TaskExecutionService : BackgroundService
{
    private readonly LeaderApiClient _api;
    private readonly WorkerSettings _settings;
    private readonly WorkerState _state;
    private readonly ILogger<TaskExecutionService> _logger;

    public TaskExecutionService(
        LeaderApiClient api,
        IOptions<WorkerSettings> settings,
        WorkerState state,
        ILogger<TaskExecutionService> logger)
    {
        _api = api;
        _settings = settings.Value;
        _state = state;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for registration
        while (!_state.IsRegistered && !stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }

        var tasks = _settings.Tasks.Where(t => t.Enabled).ToList();

        if (tasks.Count == 0)
        {
            _logger.LogWarning("No tasks configured. Task execution service idle.");
            return;
        }

        _logger.LogInformation(
            "Task execution service started. Tasks: {Tasks}",
            string.Join(", ", tasks.Select(t => $"{t.TaskName} ({t.IntervalSeconds}s)")));

        // Run each task on its own independent timer
        var taskLoops = tasks.Select(t => RunTaskLoopAsync(t, stoppingToken));
        await Task.WhenAll(taskLoops);
    }

    private async Task RunTaskLoopAsync(TaskDefinition taskDef, CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(taskDef.IntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            if (_state.IsLeader)
            {
                await RunTaskAsync(taskDef, stoppingToken);
            }
            else
            {
                _logger.LogDebug("Not leader. Skipping task {TaskName}.", taskDef.TaskName);
            }

            await Task.Delay(interval, stoppingToken);
        }
    }

    private async Task RunTaskAsync(TaskDefinition taskDef, CancellationToken stoppingToken)
    {
        Guid taskId = Guid.Empty;
        var version = _state.LeadershipVersion;

        try
        {
            // ── 1. Tell the API we are starting ──
            var startResult = await _api.StartTaskAsync(
                _settings.OfficeId,
                _state.MachineId,
                version,
                taskDef.TaskName);

            if (startResult is null || startResult.TaskExecutionId == Guid.Empty)
            {
                _logger.LogWarning("Failed to start task {TaskName}: {Message}",
                    taskDef.TaskName, startResult?.Message);

                // If rejected because we're not leader, clear local state
                if (startResult?.Message.Contains("not the current leader") == true
                    || startResult?.Message.Contains("expired") == true)
                {
                    _state.ClearLeader();
                }
                return;
            }

            taskId = startResult.TaskExecutionId;
            _logger.LogInformation(
                "Task {TaskName} started (id: {TaskId})", taskDef.TaskName, taskId);

            // ── 2. Do the actual work ──
            var result = await ExecuteBusinessLogicAsync(taskDef.TaskName, stoppingToken);

            // ── 3. Report success ──
            var completeResult = await _api.CompleteTaskAsync(
                taskId, _state.MachineId, version, result);

            _logger.LogInformation(
                "Task {TaskName} ({TaskId}) completed. API response: {Message}",
                taskDef.TaskName, taskId, completeResult?.Message);
        }
        catch (OperationCanceledException)
        {
            if (taskId != Guid.Empty)
            {
                await _api.FailTaskAsync(taskId, _state.MachineId, version, "Worker shutdown requested.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Task {TaskName} execution failed.", taskDef.TaskName);

            if (taskId != Guid.Empty)
            {
                await _api.FailTaskAsync(taskId, _state.MachineId, version, ex.Message);
                _logger.LogInformation("Task {TaskName} ({TaskId}) marked as failed.",
                    taskDef.TaskName, taskId);
            }
        }
    }

    /// <summary>
    /// Dispatches to the appropriate business logic based on task name.
    /// Add new task implementations here.
    /// </summary>
    private async Task<string> ExecuteBusinessLogicAsync(string taskName, CancellationToken stoppingToken)
    {
        _logger.LogInformation("Executing task: {TaskName}...", taskName);

        return taskName switch
        {
            "DailyNetworkSync" => await RunDailyNetworkSyncAsync(stoppingToken),
            "InventoryCheck" => await RunInventoryCheckAsync(stoppingToken),
            "PriceUpdate" => await RunPriceUpdateAsync(stoppingToken),
            _ => await RunGenericTaskAsync(taskName, stoppingToken)
        };
    }

    // ───── Task Implementations ─────

    private async Task<string> RunDailyNetworkSyncAsync(CancellationToken stoppingToken)
    {
        // Replace with real network sync logic
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        return $"Completed at {DateTime.Now:yyyy-MM-dd HH:mm:ss}. Records synced: {Random.Shared.Next(10, 500)}";
    }

    private async Task<string> RunInventoryCheckAsync(CancellationToken stoppingToken)
    {
        // Replace with real inventory check logic
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        return $"Completed at {DateTime.Now:yyyy-MM-dd HH:mm:ss}. Items checked: {Random.Shared.Next(50, 1000)}";
    }

    private async Task<string> RunPriceUpdateAsync(CancellationToken stoppingToken)
    {
        // Replace with real price update logic
        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        return $"Completed at {DateTime.Now:yyyy-MM-dd HH:mm:ss}. Prices updated: {Random.Shared.Next(5, 200)}";
    }

    private async Task<string> RunGenericTaskAsync(string taskName, CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        return $"Task '{taskName}' completed at {DateTime.Now:yyyy-MM-dd HH:mm:ss}.";
    }
}
