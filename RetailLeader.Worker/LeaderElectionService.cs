using Microsoft.Extensions.Options;

namespace RetailLeader.Worker;

/// <summary>
/// Periodically tries to acquire or renew leadership.
/// - If not leader: attempts to acquire every renewal interval.
/// - If leader: renews lease every renewal interval.
/// </summary>
public class LeaderElectionService : BackgroundService
{
    private readonly LeaderApiClient _api;
    private readonly WorkerSettings _settings;
    private readonly WorkerState _state;
    private readonly ILogger<LeaderElectionService> _logger;

    public LeaderElectionService(
        LeaderApiClient api,
        IOptions<WorkerSettings> settings,
        WorkerState state,
        ILogger<LeaderElectionService> logger)
    {
        _api = api;
        _settings = settings.Value;
        _state = state;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(_settings.LeaseRenewalIntervalSeconds);

        // Wait for registration to complete
        while (!_state.IsRegistered && !stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }

        _logger.LogInformation("Leader election service started for office {OfficeId}", _settings.OfficeId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_state.IsLeader)
                {
                    await RenewLeaseAsync();
                }
                else
                {
                    await TryAcquireAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Leader election cycle failed.");
            }

            await Task.Delay(interval, stoppingToken);
        }

        _logger.LogInformation("Leader election service stopping.");
    }

    private async Task TryAcquireAsync()
    {
        var result = await _api.AcquireLeadershipAsync(_settings.OfficeId, _state.MachineId);

        if (result is null)
        {
            _logger.LogWarning("Acquire returned null response.");
            return;
        }

        if (result.LeaderMachineId == _state.MachineId && !result.IsExpired)
        {
            _state.SetLeader(result.Version);
            _logger.LogInformation(
                "Leadership ACQUIRED for office {OfficeId} (version {Version})",
                _settings.OfficeId, result.Version);
        }
        else
        {
            _logger.LogDebug(
                "Cannot acquire leadership: {Message}", result.Message);
        }
    }

    private async Task RenewLeaseAsync()
    {
        var result = await _api.RenewLeadershipAsync(
            _settings.OfficeId,
            _state.MachineId,
            _state.LeadershipVersion);

        if (result is null)
        {
            _logger.LogWarning("Renew returned null response. Assuming leadership lost.");
            _state.ClearLeader();
            return;
        }

        if (result.LeaderMachineId == _state.MachineId && !result.IsExpired)
        {
            _logger.LogDebug(
                "Lease renewed for office {OfficeId} (version {Version}, expires {Expiry})",
                _settings.OfficeId, result.Version, result.LeaseExpiryUtc);
        }
        else
        {
            // Lost leadership — version mismatch or another leader took over
            _state.ClearLeader();
            _logger.LogWarning(
                "Leadership LOST for office {OfficeId}. Reason: {Message}",
                _settings.OfficeId, result.Message);
        }
    }
}
