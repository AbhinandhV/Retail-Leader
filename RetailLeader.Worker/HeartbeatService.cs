using Microsoft.Extensions.Options;

namespace RetailLeader.Worker;

/// <summary>
/// Registers this machine on startup and sends heartbeats every N seconds.
/// </summary>
public class HeartbeatService : BackgroundService
{
    private readonly LeaderApiClient _api;
    private readonly WorkerSettings _settings;
    private readonly WorkerState _state;
    private readonly ILogger<HeartbeatService> _logger;

    public HeartbeatService(
        LeaderApiClient api,
        IOptions<WorkerSettings> settings,
        WorkerState state,
        ILogger<HeartbeatService> logger)
    {
        _api = api;
        _settings = settings.Value;
        _state = state;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // ── Resolve machine name: config value takes priority, fallback to OS hostname ──
        var machineName = !string.IsNullOrWhiteSpace(_settings.MachineName)
            ? _settings.MachineName
            : Environment.MachineName;

        // ── Register on startup ──
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await _api.RegisterAsync(
                    machineName,
                    _settings.OfficeId,
                    _settings.MachineType,
                    _settings.IsEligible);

                if (result is not null && result.MachineId != Guid.Empty)
                {
                    _state.SetRegistered(result.MachineId);
                    _logger.LogInformation(
                        "Registered as {MachineId} in office {OfficeId}",
                        result.MachineId, _settings.OfficeId);
                    break;
                }

                _logger.LogWarning("Registration failed: {Message}", result?.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to register with API. Retrying in 5s...");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }

        // ── Heartbeat loop ──
        var interval = TimeSpan.FromSeconds(_settings.HeartbeatIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await _api.HeartbeatAsync(_state.MachineId);
                _logger.LogDebug("Heartbeat sent. Response: {Message}", result?.Message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Heartbeat failed.");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}
