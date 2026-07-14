using Microsoft.EntityFrameworkCore;
using RetailLeader.Api.Models;

namespace RetailLeader.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<Leadership> Leaderships => Set<Leadership>();
    public DbSet<TaskExecution> TaskExecutions => Set<TaskExecution>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Machine>(entity =>
        {
            entity.HasKey(m => m.MachineId);
            entity.HasIndex(m => new { m.OfficeId, m.MachineName }).IsUnique();
            entity.HasIndex(m => m.OfficeId);
        });

        modelBuilder.Entity<Leadership>(entity =>
        {
            entity.HasKey(l => l.OfficeId);
            entity.HasIndex(l => l.LeaderMachineId);
        });

        modelBuilder.Entity<TaskExecution>(entity =>
        {
            entity.HasKey(t => t.TaskExecutionId);
            entity.HasIndex(t => new { t.OfficeId, t.ExecutionDate });
            entity.HasIndex(t => t.LeaderMachineId);
        });
    }
}
