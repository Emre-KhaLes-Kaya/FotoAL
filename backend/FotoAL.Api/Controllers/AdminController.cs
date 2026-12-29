using FotoAL.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "PlatformAdmin")]
public class AdminController : ControllerBase
{
    private readonly FotoALDbContext _db;

    public AdminController(FotoALDbContext db)
    {
        _db = db;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview()
    {
        return Ok(new
        {
            totalUsers = await _db.Users.CountAsync(),
            totalStores = await _db.Stores.CountAsync(),
            totalAppointments = await _db.Appointments.CountAsync(),
            totalDeliveries = await _db.PhotoDeliveries.CountAsync(),
            totalOrders = await _db.Orders.CountAsync(),
            totalStorageBytes = await _db.FileAssets.SumAsync(f => (long?)f.SizeBytes) ?? 0L
        });
    }

    [HttpGet("stores")]
    public async Task<IActionResult> Stores()
    {
        var stores = await _db.Stores
            .Include(s => s.City)
            .Include(s => s.District)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Slug,
                City = s.City.Name,
                District = s.District.Name,
                s.IsActive,
                s.IsApproved,
                s.CreatedAt
            })
            .ToListAsync();
        return Ok(stores);
    }

    [HttpPatch("stores/{id:guid}/toggle-active")]
    public async Task<IActionResult> ToggleStoreActive(Guid id)
    {
        var store = await _db.Stores.FirstOrDefaultAsync(s => s.Id == id);
        if (store == null) return NotFound();
        store.IsActive = !store.IsActive;
        await _db.SaveChangesAsync();
        return Ok(new { store.Id, store.IsActive });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs()
    {
        var logs = await _db.AuditLogs
            .OrderByDescending(l => l.CreatedAt)
            .Take(100)
            .ToListAsync();
        return Ok(logs);
    }
}
