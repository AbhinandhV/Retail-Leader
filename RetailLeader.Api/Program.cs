using Microsoft.EntityFrameworkCore;
using RetailLeader.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Resolve the db path relative to the content root so it works regardless of CWD
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "RetailLeader.db");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseAuthorization();
app.MapControllers();

// Auto-apply migrations on startup (creates DB + tables if missing)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.Run();