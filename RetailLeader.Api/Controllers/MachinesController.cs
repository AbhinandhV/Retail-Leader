using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RetailLeader.Api.Data;
using RetailLeader.Api.Dtos;
using RetailLeader.Api.Models;

namespace RetailLeader.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MachinesController : ControllerBase
{
    private readonly AppDbContext _db;

    public MachinesController(AppDbContext db)
    {
        _db = db;
    }

    // ──────────────────────────────────────────────
    // GET /api/machines?officeId=OFFICE-101
    // List all machines, optionally filtered by office.
    // ──────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetMachines([FromQuery] string? officeId)
    {
        IQueryable<Machine> query = _db.Machines;

        if (!string.IsNullOrWhiteSpace(officeId))
            query = query.Where(m => m.OfficeId == officeId);

        var machines = await query.OrderBy(m => m.MachineName).ToListAsync();
        var now = DateTime.UtcNow;
        var staleThreshold = TimeSpan.FromSeconds(30); // 3 missed heartbeats

        var response = machines.Select(m => new MachineResponse
        {
            MachineId = m.MachineId,
            MachineName = m.MachineName,
            OfficeId = m.OfficeId,
            MachineType = m.MachineType,
            IsEligible = m.IsEligible,
            LastHeartbeatUtc = m.LastHeartbeatUtc,
            IsActive = m.IsActive,
            IsOnline = m.IsActive && (now - m.LastHeartbeatUtc) <= staleThreshold
        });

        return Ok(response);
    }

    // ──────────────────────────────────────────────
    // GET /api/machines/{machineId}
    // Get a single machine by ID.
    // ──────────────────────────────────────────────
    [HttpGet("{machineId:guid}")]
    public async Task<IActionResult> GetMachine(Guid machineId)
    {
        var machine = await _db.Machines.FindAsync(machineId);

        if (machine is null)
            return NotFound(new MachineResponse { Message = "Machine not found." });

        return Ok(new MachineResponse
        {
            MachineId = machine.MachineId,
            MachineName = machine.MachineName,
            OfficeId = machine.OfficeId,
            MachineType = machine.MachineType,
            IsEligible = machine.IsEligible,
            LastHeartbeatUtc = machine.LastHeartbeatUtc,
            IsActive = machine.IsActive,
            Message = "OK"
        });
    }

    // ──────────────────────────────────────────────
    // POST /api/machines/register
    // Register a new machine for an office.
    // Idempotent: if same MachineName + OfficeId exists,
    // returns the existing record instead of duplicating.
    // ──────────────────────────────────────────────
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterMachineRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.MachineName))
            return BadRequest(new MachineResponse { Message = "MachineName is required." });

        if (string.IsNullOrWhiteSpace(request.OfficeId))
            return BadRequest(new MachineResponse { Message = "OfficeId is required." });

        if (string.IsNullOrWhiteSpace(request.MachineType))
            return BadRequest(new MachineResponse { Message = "MachineType is required." });

        // Check if machine already registered for this office
        var existing = await _db.Machines.FirstOrDefaultAsync(m =>
            m.MachineName == request.MachineName && m.OfficeId == request.OfficeId);

        if (existing is not null)
        {
            // Idempotent: reactivate if previously deactivated
            existing.IsActive = true;
            existing.IsEligible = request.IsEligible;
            existing.MachineType = request.MachineType;
            existing.LastHeartbeatUtc = DateTime.UtcNow;
            existing.UpdatedUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return Ok(new MachineResponse
            {
                MachineId = existing.MachineId,
                MachineName = existing.MachineName,
                OfficeId = existing.OfficeId,
                MachineType = existing.MachineType,
                IsEligible = existing.IsEligible,
                LastHeartbeatUtc = existing.LastHeartbeatUtc,
                IsActive = existing.IsActive,
                Message = "Machine already registered. Record updated."
            });
        }

        var now = DateTime.UtcNow;
        var machine = new Machine
        {
            MachineId = Guid.NewGuid(),
            MachineName = request.MachineName,
            OfficeId = request.OfficeId,
            MachineType = request.MachineType,
            IsEligible = request.IsEligible,
            LastHeartbeatUtc = now,
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        _db.Machines.Add(machine);
        await _db.SaveChangesAsync();

        return Created($"/api/machines/{machine.MachineId}", new MachineResponse
        {
            MachineId = machine.MachineId,
            MachineName = machine.MachineName,
            OfficeId = machine.OfficeId,
            MachineType = machine.MachineType,
            IsEligible = machine.IsEligible,
            LastHeartbeatUtc = machine.LastHeartbeatUtc,
            IsActive = machine.IsActive,
            Message = "Machine registered successfully."
        });
    }

    // ──────────────────────────────────────────────
    // POST /api/machines/heartbeat
    // Machine sends periodic heartbeat to prove it's alive.
    // ──────────────────────────────────────────────
    [HttpPost("heartbeat")]
    public async Task<IActionResult> Heartbeat([FromBody] HeartbeatRequest request)
    {
        if (request.MachineId == Guid.Empty)
            return BadRequest(new MachineResponse { Message = "MachineId is required." });

        var machine = await _db.Machines.FindAsync(request.MachineId);

        if (machine is null)
            return NotFound(new MachineResponse { Message = "Machine not found. Register first." });

        if (!machine.IsActive)
            return Conflict(new MachineResponse
            {
                MachineId = machine.MachineId,
                Message = "Machine is deactivated. Re-register to reactivate."
            });

        machine.LastHeartbeatUtc = DateTime.UtcNow;
        machine.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(new MachineResponse
        {
            MachineId = machine.MachineId,
            MachineName = machine.MachineName,
            OfficeId = machine.OfficeId,
            MachineType = machine.MachineType,
            IsEligible = machine.IsEligible,
            LastHeartbeatUtc = machine.LastHeartbeatUtc,
            IsActive = machine.IsActive,
            Message = "Heartbeat recorded."
        });
    }

    // ──────────────────────────────────────────────
    // POST /api/machines/{machineId}/deactivate
    // Mark a machine as inactive (soft delete).
    // ──────────────────────────────────────────────
    [HttpPost("{machineId:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid machineId)
    {
        var machine = await _db.Machines.FindAsync(machineId);

        if (machine is null)
            return NotFound(new MachineResponse { Message = "Machine not found." });

        machine.IsActive = false;
        machine.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(new MachineResponse
        {
            MachineId = machine.MachineId,
            MachineName = machine.MachineName,
            OfficeId = machine.OfficeId,
            IsActive = false,
            Message = "Machine deactivated."
        });
    }
}
