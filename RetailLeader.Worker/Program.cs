using RetailLeader.Worker;

var builder = Host.CreateApplicationBuilder(args);

// ── Configuration ──
builder.Services.Configure<WorkerSettings>(
    builder.Configuration.GetSection("WorkerSettings"));

// ── Shared state (singleton) ──
builder.Services.AddSingleton<WorkerState>();

// ── Typed HTTP client for the Leadership API ──
builder.Services.AddHttpClient<LeaderApiClient>(client =>
{
    var baseUrl = builder.Configuration["WorkerSettings:ApiBaseUrl"] ?? "https://localhost:5001";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

// ── Background services ──
builder.Services.AddHostedService<HeartbeatService>();
builder.Services.AddHostedService<LeaderElectionService>();
builder.Services.AddHostedService<TaskExecutionService>();

var host = builder.Build();
host.Run();
