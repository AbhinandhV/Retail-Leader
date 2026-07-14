using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RetailLeader.Api.Data;
using RetailLeader.Api.Dtos;
using RetailLeader.Api.Models;

namespace RetailLeader.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly AppDbContext _db;

    public TasksController(AppDbContext db)
    {
        _db = db;
    }

    // ──────────────────────────────────────────────
    // GET /api/tasks/{officeId}/latest
    // Get the most recent task execution for an office.
    // ──────────────────────────────────────────────
    [HttpGet("{officeId}/latest")]
    public async Task<IActionResult> GetLatest(string officeId)
    {
        var task = await _db.TaskExecutions
            .Where(t => t.OfficeId == officeId)
            .OrderByDescending(t => t.StartedUtc)
            .FirstOrDefaultAsync();

        if (task is null)
            return NotFound(new TaskExecutionResponse
            {
                OfficeId = officeId,
                Message = "No task executions found for this office."
            });

        return Ok(MapToResponse(task, "OK"));
    }

    // ──────────────────────────────────────────────
    // GET /api/tasks/{officeId}/history?count=10
    // Get recent task execution history for an office.
    // ──────────────────────────────────────────────
    [HttpGet("{officeId}/history")]
    public async Task<IActionResult> GetHistory(string officeId, [FromQuery] int count = 10)
    {
        if (count < 1) count = 1;
        if (count > 100) count = 100;

        var tasks = await _db.TaskExecutions
            .Where(t => t.OfficeId == officeId)
            .OrderByDescending(t => t.StartedUtc)
            .Take(count)
            .ToListAsync();

        return Ok(tasks.Select(t => MapToResponse(t, "OK")));
    }

    // ──────────────────────────────────────────────
    // POST /api/tasks/start
    // Leader reports it is beginning a scheduled task.
    // Validates that the caller is the current leader
    // and the leadership version matches (fencing token).
    // ──────────────────────────────────────────────
    [HttpPost("start")]
    public async Task<IActionResult> StartTask([FromBody] StartTaskRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OfficeId))
            return BadRequest(new TaskExecutionResponse { Message = "OfficeId is required." });

        if (request.MachineId == Guid.Empty)
            return BadRequest(new TaskExecutionResponse { Message = "MachineId is required." });

        if (string.IsNullOrWhiteSpace(request.TaskName))
            return BadRequest(new TaskExecutionResponse { Message = "TaskName is required." });

        // ── Verify machine exists ──
        var machine = await _db.Machines.FindAsync(request.MachineId);
        if (machine is null)
            return NotFound(new TaskExecutionResponse { Message = "Machine not found." });

        // ── Verify leadership ──
        var leadership = await _db.Leaderships.FindAsync(request.OfficeId);
        if (leadership is null)
            return Conflict(new TaskExecutionResponse
            {
                OfficeId = request.OfficeId,
                Message = "No leadership record exists for this office."
            });

        // Must be the current leader
        if (leadership.LeaderMachineId != request.MachineId)
            return Conflict(new TaskExecutionResponse
            {
                OfficeId = request.OfficeId,
                Message = "Task start rejected. You are not the current leader."
            });

        // Fencing token must match
        if (leadership.Version != request.LeadershipVersion)
            return Conflict(new TaskExecutionResponse
            {
                OfficeId = request.OfficeId,
                Message = $"Task start rejected. Leadership version mismatch (yours: {request.LeadershipVersion}, current: {leadership.Version})."
            });

        // Lease must still be active
        if (leadership.LeaseExpiryUtc is null || leadership.LeaseExpiryUtc <= DateTime.UtcNow)
            return Conflict(new TaskExecutionResponse
            {
                OfficeId = request.OfficeId,
                Message = "Task start rejected. Your lease has expired."
            });

        // ── Create task execution record ──
        var now = DateTime.UtcNow;
        var taskExecution = new TaskExecution
        {
            TaskExecutionId = Guid.NewGuid(),
            OfficeId = request.OfficeId,
            ExecutionDate = now.Date,
            TaskName = request.TaskName,
            LeaderMachineId = request.MachineId,
            LeadershipVersion = request.LeadershipVersion,
            Status = "Started",
            StartedUtc = now
        };

        _db.TaskExecutions.Add(taskExecution);
        await _db.SaveChangesAsync();

        return Ok(MapToResponse(taskExecution, "Task started successfully."));
    }

    // ──────────────────────────────────────────────
    // POST /api/tasks/complete
    // Leader reports task completed successfully.
    // ──────────────────────────────────────────────
    [HttpPost("complete")]
    public async Task<IActionResult> CompleteTask([FromBody] CompleteTaskRequest request)
    {
        if (request.TaskExecutionId == Guid.Empty)
            return BadRequest(new TaskExecutionResponse { Message = "TaskExecutionId is required." });

        if (request.MachineId == Guid.Empty)
            return BadRequest(new TaskExecutionResponse { Message = "MachineId is required." });

        var task = await _db.TaskExecutions.FindAsync(request.TaskExecutionId);
        if (task is null)
            return NotFound(new TaskExecutionResponse { Message = "Task execution not found." });

        // Must be the same machine that started it
        if (task.LeaderMachineId != request.MachineId)
            return Conflict(new TaskExecutionResponse
            {
                TaskExecutionId = task.TaskExecutionId,
                Message = "Complete rejected. You did not start this task."
            });

        // Fencing token must match what was recorded at start
        if (task.LeadershipVersion != request.LeadershipVersion)
            return Conflict(new TaskExecutionResponse
            {
                TaskExecutionId = task.TaskExecutionId,
                Message = $"Complete rejected. Leadership version mismatch (yours: {request.LeadershipVersion}, recorded: {task.LeadershipVersion})."
            });

        // Task must be in Started status
        if (task.Status != "Started")
            return Conflict(new TaskExecutionResponse
            {
                TaskExecutionId = task.TaskExecutionId,
                Status = task.Status,
                Message = $"Complete rejected. Task is in '{task.Status}' status, not 'Started'."
            });

        task.Status = "Completed";
        task.CompletedUtc = DateTime.UtcNow;
        task.ResultPayload = request.ResultPayload;
        await _db.SaveChangesAsync();

        return Ok(MapToResponse(task, "Task completed successfully."));
    }

    // ──────────────────────────────────────────────
    // POST /api/tasks/fail
    // Leader reports task failed.
    // ──────────────────────────────────────────────
    [HttpPost("fail")]
    public async Task<IActionResult> FailTask([FromBody] FailTaskRequest request)
    {
        if (request.TaskExecutionId == Guid.Empty)
            return BadRequest(new TaskExecutionResponse { Message = "TaskExecutionId is required." });

        if (request.MachineId == Guid.Empty)
            return BadRequest(new TaskExecutionResponse { Message = "MachineId is required." });

        var task = await _db.TaskExecutions.FindAsync(request.TaskExecutionId);
        if (task is null)
            return NotFound(new TaskExecutionResponse { Message = "Task execution not found." });

        // Must be the same machine that started it
        if (task.LeaderMachineId != request.MachineId)
            return Conflict(new TaskExecutionResponse
            {
                TaskExecutionId = task.TaskExecutionId,
                Message = "Fail rejected. You did not start this task."
            });

        // Fencing token must match
        if (task.LeadershipVersion != request.LeadershipVersion)
            return Conflict(new TaskExecutionResponse
            {
                TaskExecutionId = task.TaskExecutionId,
                Message = $"Fail rejected. Leadership version mismatch (yours: {request.LeadershipVersion}, recorded: {task.LeadershipVersion})."
            });

        // Task must be in Started status
        if (task.Status != "Started")
            return Conflict(new TaskExecutionResponse
            {
                TaskExecutionId = task.TaskExecutionId,
                Status = task.Status,
                Message = $"Fail rejected. Task is in '{task.Status}' status, not 'Started'."
            });

        task.Status = "Failed";
        task.CompletedUtc = DateTime.UtcNow;
        task.ErrorMessage = request.ErrorMessage;
        await _db.SaveChangesAsync();

        return Ok(MapToResponse(task, "Task failure recorded."));
    }

    // ───── Helper ─────
    private static TaskExecutionResponse MapToResponse(TaskExecution t, string message)
    {
        return new TaskExecutionResponse
        {
            TaskExecutionId = t.TaskExecutionId,
            OfficeId = t.OfficeId,
            ExecutionDate = t.ExecutionDate,
            TaskName = t.TaskName,
            LeaderMachineId = t.LeaderMachineId,
            LeadershipVersion = t.LeadershipVersion,
            Status = t.Status,
            StartedUtc = t.StartedUtc,
            CompletedUtc = t.CompletedUtc,
            ResultPayload = t.ResultPayload,
            ErrorMessage = t.ErrorMessage,
            Message = message
        };
    }
}
