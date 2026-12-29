using System.Security.Claims;
using FotoAL.Api.Data;
using FotoAL.Api.Domain.Entities;
using FotoAL.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly FotoALDbContext _db;
    private readonly IMockNotificationService _notifications;
    private static readonly TimeZoneInfo IstanbulTz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public AppointmentsController(FotoALDbContext db, IMockNotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    [HttpGet("slots")]
    public async Task<IActionResult> GetAvailableSlots([FromQuery] Guid storeId, [FromQuery] Guid serviceId, [FromQuery] DateTime date)
    {
        var service = await _db.StoreServices.FirstOrDefaultAsync(s => s.Id == serviceId && s.StoreId == storeId && s.IsActive);
        if (service == null) return NotFound(new { message = "Hizmet bulunamadı." });

        var localDate = date.Date;
        var isClosedDate = await _db.StoreClosures.AnyAsync(c => c.StoreId == storeId && c.Date.Date == localDate);
        if (isClosedDate) return Ok(Array.Empty<object>());

        var wh = await _db.StoreWorkingHours.FirstOrDefaultAsync(w => w.StoreId == storeId && w.DayOfWeek == localDate.DayOfWeek);
        if (wh == null || wh.IsClosed) return Ok(Array.Empty<object>());

        var dayStartUtc = TimeZoneInfo.ConvertTimeToUtc(localDate.Add(wh.OpenTime), IstanbulTz);
        var dayEndUtc = TimeZoneInfo.ConvertTimeToUtc(localDate.Add(wh.CloseTime), IstanbulTz);

        var existing = await _db.Appointments
            .Where(a => a.StoreId == storeId &&
                        a.Status != AppointmentStatus.Cancelled &&
                        a.Status != AppointmentStatus.Rejected &&
                        a.StartAtUtc >= dayStartUtc && a.StartAtUtc < dayEndUtc)
            .Select(a => new { a.StartAtUtc, a.EndAtUtc })
            .ToListAsync();

        var slots = new List<object>();
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        for (var cursor = dayStartUtc; cursor.Add(duration) <= dayEndUtc; cursor = cursor.AddMinutes(30))
        {
            var slotEnd = cursor.Add(duration);
            var overlappingCount = existing.Count(e => e.StartAtUtc < slotEnd && e.EndAtUtc > cursor);
            if (overlappingCount < service.MaxConcurrentBookings && cursor > DateTime.UtcNow)
            {
                var localStart = TimeZoneInfo.ConvertTimeFromUtc(cursor, IstanbulTz);
                slots.Add(new
                {
                    startAtUtc = cursor,
                    localTime = localStart.ToString("HH:mm")
                });
            }
        }

        return Ok(slots);
    }

    public record CreateAppointmentRequest(Guid StoreId, Guid ServiceId, DateTime StartAtUtc, string? CustomerNote);

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentRequest req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var service = await _db.StoreServices.FirstOrDefaultAsync(s => s.Id == req.ServiceId && s.StoreId == req.StoreId && s.IsActive);
        if (service == null) return NotFound(new { message = "Hizmet bulunamadı." });

        var startUtc = DateTime.SpecifyKind(req.StartAtUtc, DateTimeKind.Utc);
        var endUtc = startUtc.AddMinutes(service.DurationMinutes);

        var overlappingCount = await _db.Appointments.CountAsync(a =>
            a.StoreId == req.StoreId &&
            a.Status != AppointmentStatus.Cancelled &&
            a.Status != AppointmentStatus.Rejected &&
            a.StartAtUtc < endUtc && a.EndAtUtc > startUtc);

        if (overlappingCount >= service.MaxConcurrentBookings)
            return Conflict(new { message = "Seçilen saat dilimi dolu. Lütfen başka bir saat seçiniz." });

        var appointment = new Appointment
        {
            StoreId = req.StoreId,
            ServiceId = req.ServiceId,
            CustomerUserId = userId,
            StartAtUtc = startUtc,
            EndAtUtc = endUtc,
            Status = AppointmentStatus.Pending,
            CustomerNote = req.CustomerNote,
            QuotedPrice = service.Price
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();

        await _notifications.SendAsync(userId, null, "Randevu Talebiniz Alındı", $"Randevunuz oluşturuldu. Durum: Onay Bekliyor.");
        return Ok(new { appointment.Id, appointment.Status, appointment.StartAtUtc, appointment.EndAtUtc, appointment.QuotedPrice });
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> MyAppointments()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var items = await _db.Appointments
            .Where(a => a.CustomerUserId == userId)
            .Include(a => a.Store)
            .Include(a => a.Service)
            .OrderByDescending(a => a.StartAtUtc)
            .Select(a => new
            {
                a.Id,
                StoreName = a.Store.Name,
                StoreSlug = a.Store.Slug,
                ServiceName = a.Service.Name,
                a.StartAtUtc,
                a.EndAtUtc,
                Status = a.Status.ToString(),
                a.QuotedPrice,
                a.CustomerNote
            })
            .ToListAsync();
        return Ok(items);
    }

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpGet("store/{storeId:guid}")]
    public async Task<IActionResult> StoreAppointments(Guid storeId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == storeId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        var items = await _db.Appointments
            .Where(a => a.StoreId == storeId)
            .Include(a => a.Service)
            .Include(a => a.CustomerUser)
            .OrderByDescending(a => a.StartAtUtc)
            .Select(a => new
            {
                a.Id,
                ServiceName = a.Service.Name,
                CustomerName = a.CustomerUser.FirstName + " " + a.CustomerUser.LastName,
                CustomerPhone = a.CustomerUser.PhoneNumber,
                a.StartAtUtc,
                a.EndAtUtc,
                Status = a.Status.ToString(),
                a.QuotedPrice,
                a.CustomerNote
            })
            .ToListAsync();
        return Ok(items);
    }

    public record UpdateStatusRequest(AppointmentStatus Status, string? Reason);

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment == null) return NotFound();

        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == appointment.StoreId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        var oldStatus = appointment.Status;
        appointment.Status = req.Status;
        appointment.UpdatedAt = DateTime.UtcNow;

        _db.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            AppointmentId = appointment.Id,
            FromStatus = oldStatus,
            ToStatus = req.Status,
            ChangedByUserId = userId,
            Reason = req.Reason
        });

        await _db.SaveChangesAsync();
        return Ok(new { appointment.Id, Status = appointment.Status.ToString() });
    }
}
