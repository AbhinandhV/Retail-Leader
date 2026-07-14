using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RetailLeader.Api.Data;
using RetailLeader.Api.Dtos;
using RetailLeader.Api.Models;

namespace RetailLeader.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LeadershipController : ControllerBase
{
    private readonly AppDbContext _db;

    // Default lease duration: 30 seconds for prototype.
    // In production this might be 60–120 seconds depending on task frequency.
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(30);

    public LeadershipController(AppDbContext db)
    {
        _db = db;
    }

    // ──────────────────────────────────────────────
    // GET /api/leadership/{officeId}
    // Returns current leadership state for an office.
    // ──────────────────────────────────────────────
    [HttpGet("{officeId}")]
    public async Task<IActionResult> GetLeadership(string officeId)
    {
        var leadership = await _db.Leaderships.FindAsync(officeId);

        if (leadership is null)
        {
            return NotFound(new LeadershipResponse
            {
                OfficeId = officeId,
                Message = "No leadership record exists for this office."
            });
        }

        var now = DateTime.UtcNow;
        var isExpired = leadership.LeaseExpiryUtc is null
                        || leadership.LeaseExpiryUtc <= now;

        return Ok(new LeadershipResponse
        {
            OfficeId = leadership.OfficeId,
            LeaderMachineId = leadership.LeaderMachineId,
            LeaseExpiryUtc = leadership.LeaseExpiryUtc,
            Version = leadership.Version,
            IsExpired = isExpired,
            Message = isExpired ? "Lease expired. Leadership is available." : "Leadership active."
        });
    }

    // ──────────────────────────────────────────────
    // POST /api/leadership/acquire
    // Allows an eligible machine to take leadership
    // when no valid leader exists or lease is expired.
    // ──────────────────────────────────────────────
    [HttpPost("acquire")]
    public async Task<IActionResult> AcquireLeadership([FromBody] AcquireLeadershipRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OfficeId))
            return BadRequest(new LeadershipResponse { Message = "OfficeId is required." });

        if (request.MachineId == Guid.Empty)
            return BadRequest(new LeadershipResponse { Message = "MachineId is required." });

        // ── Step 1: Verify machine exists ──
        var machine = await _db.Machines.FindAsync(request.MachineId);

        if (machine is null)
            return NotFound(new LeadershipResponse
            {
                OfficeId = request.OfficeId,
                Message = "Machine not found."
            });

        // ── Step 2: Verify machine belongs to same office ──
        if (!string.Equals(machine.OfficeId, request.OfficeId, StringComparison.OrdinalIgnoreCase))
            return Conflict(new LeadershipResponse
            {
                OfficeId = request.OfficeId,
                Message = "Machine does not belong to this office."
            });

        // ── Step 3: Verify machine is eligible ──
        if (!machine.IsEligible)
            return Conflict(new LeadershipResponse
            {
                OfficeId = request.OfficeId,
                Message = "Machine is not eligible for leadership."
            });

        var now = DateTime.UtcNow;

        // ── Step 4: Load or create leadership record ──
        var leadership = await _db.Leaderships.FindAsync(request.OfficeId);

        if (leadership is null)
        {
            // No leadership record yet — create one
            leadership = new Leadership
            {
                OfficeId = request.OfficeId,
                LeaderMachineId = request.MachineId,
                LeaseExpiryUtc = now.Add(LeaseDuration),
                Version = 1,
                UpdatedUtc = now
            };
            _db.Leaderships.Add(leadership);
        }
        else
        {
            // ── Step 5: Check if current lease is still valid ──
            bool leaseActive = leadership.LeaderMachineId.HasValue
                               && leadership.LeaseExpiryUtc.HasValue
                               && leadership.LeaseExpiryUtc > now;

            if (leaseActive)
            {
                // Leadership is currently held by someone else (or even by us)
                return Conflict(new LeadershipResponse
                {
                    OfficeId = leadership.OfficeId,
                    LeaderMachineId = leadership.LeaderMachineId,
                    LeaseExpiryUtc = leadership.LeaseExpiryUtc,
                    Version = leadership.Version,
                    IsExpired = false,
                    Message = "Leadership is already held by another machine. Lease is still active."
                });
            }

            // Lease expired or no leader — acquire it
            leadership.LeaderMachineId = request.MachineId;
            leadership.LeaseExpiryUtc = now.Add(LeaseDuration);
            leadership.Version++;
            leadership.UpdatedUtc = now;
        }

        // ── Step 6: Save with concurrency guard ──
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another machine won the race
            return Conflict(new LeadershipResponse
            {
                OfficeId = request.OfficeId,
                Message = "Conflict: another machine acquired leadership simultaneously. Retry later."
            });
        }

        return Ok(new LeadershipResponse
        {
            OfficeId = leadership.OfficeId,
            LeaderMachineId = leadership.LeaderMachineId,
            LeaseExpiryUtc = leadership.LeaseExpiryUtc,
            Version = leadership.Version,
            IsExpired = false,
            Message = "Leadership acquired successfully."
        });
    }

    // ──────────────────────────────────────────────
    // POST /api/leadership/renew
    // Current leader extends its lease.
    // Requires matching Version (fencing token).
    // ──────────────────────────────────────────────
    [HttpPost("renew")]
    public async Task<IActionResult> RenewLeadership([FromBody] RenewLeadershipRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OfficeId))
            return BadRequest(new LeadershipResponse { Message = "OfficeId is required." });

        if (request.MachineId == Guid.Empty)
            return BadRequest(new LeadershipResponse { Message = "MachineId is required." });

        var leadership = await _db.Leaderships.FindAsync(request.OfficeId);

        if (leadership is null)
            return NotFound(new LeadershipResponse
            {
                OfficeId = request.OfficeId,
                Message = "No leadership record exists for this office."
            });

        // ── Check: Is this machine the current leader? ──
        if (leadership.LeaderMachineId != request.MachineId)
            return Conflict(new LeadershipResponse
            {
                OfficeId = leadership.OfficeId,
                LeaderMachineId = leadership.LeaderMachineId,
                LeaseExpiryUtc = leadership.LeaseExpiryUtc,
                Version = leadership.Version,
                IsExpired = leadership.LeaseExpiryUtc <= DateTime.UtcNow,
                Message = "Renewal rejected. You are not the current leader."
            });

        // ── Check: Does the Version / fencing token match? ──
        if (leadership.Version != request.Version)
            return Conflict(new LeadershipResponse
            {
                OfficeId = leadership.OfficeId,
                LeaderMachineId = leadership.LeaderMachineId,
                LeaseExpiryUtc = leadership.LeaseExpiryUtc,
                Version = leadership.Version,
                IsExpired = leadership.LeaseExpiryUtc <= DateTime.UtcNow,
                Message = $"Renewal rejected. Version mismatch (yours: {request.Version}, current: {leadership.Version}). A newer leader term exists."
            });

        // ── Renew the lease ──
        var now = DateTime.UtcNow;
        leadership.LeaseExpiryUtc = now.Add(LeaseDuration);
        leadership.UpdatedUtc = now;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new LeadershipResponse
            {
                OfficeId = request.OfficeId,
                Message = "Conflict during renewal. Leadership may have changed."
            });
        }

        return Ok(new LeadershipResponse
        {
            OfficeId = leadership.OfficeId,
            LeaderMachineId = leadership.LeaderMachineId,
            LeaseExpiryUtc = leadership.LeaseExpiryUtc,
            Version = leadership.Version,
            IsExpired = false,
            Message = "Lease renewed successfully."
        });
    }
}
