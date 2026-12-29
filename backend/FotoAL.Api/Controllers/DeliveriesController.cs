using System.Security.Claims;
using FotoAL.Api.Data;
using FotoAL.Api.Domain.Entities;
using FotoAL.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Controllers;

[ApiController]
[Route("api/deliveries")]
public class DeliveriesController : ControllerBase
{
    private readonly FotoALDbContext _db;
    private readonly IStorageService _storage;
    private readonly IMockNotificationService _notifications;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxFileSizeBytes = 25 * 1024 * 1024; // 25 MB

    public DeliveriesController(FotoALDbContext db, IStorageService storage, IMockNotificationService notifications)
    {
        _db = db;
        _storage = storage;
        _notifications = notifications;
    }

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpGet("lookup-customer")]
    public async Task<IActionResult> LookupCustomer([FromQuery] string? phone, [FromQuery] string? email)
    {
        var normPhone = PhoneNormalizer.NormalizeTurkeyPhone(phone);
        var normEmail = email?.Trim().ToLowerInvariant();

        var user = await _db.Users.FirstOrDefaultAsync(u =>
            (!string.IsNullOrEmpty(normPhone) && u.PhoneNumber == normPhone && u.PhoneVerified) ||
            (!string.IsNullOrEmpty(normEmail) && u.Email == normEmail && u.EmailVerified));

        if (user == null)
            return Ok(new { found = false });

        // Mask unnecessary personal data
        var maskedName = $"{user.FirstName} {user.LastName[0]}.";
        return Ok(new { found = true, customerUserId = user.Id, displayName = maskedName });
    }

    public record CreateDeliveryRequest(
        Guid StoreId,
        Guid? AppointmentId,
        string Title,
        string ShootType,
        string? Note,
        string? CustomerPhone,
        string? CustomerEmail,
        int RetentionDays = 90);

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpPost]
    public async Task<IActionResult> CreateDelivery([FromBody] CreateDeliveryRequest req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == req.StoreId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        Guid? customerUserId = null;
        var normPhone = PhoneNormalizer.NormalizeTurkeyPhone(req.CustomerPhone);
        var normEmail = req.CustomerEmail?.Trim().ToLowerInvariant();

        if (req.AppointmentId.HasValue)
        {
            var appt = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == req.AppointmentId.Value && a.StoreId == req.StoreId);
            if (appt == null) return BadRequest(new { message = "Randevu bulunamadı." });
            customerUserId = appt.CustomerUserId;
        }
        else
        {
            var existingUser = await _db.Users.FirstOrDefaultAsync(u =>
                (!string.IsNullOrEmpty(normPhone) && u.PhoneNumber == normPhone && u.PhoneVerified) ||
                (!string.IsNullOrEmpty(normEmail) && u.Email == normEmail && u.EmailVerified));

            if (existingUser != null)
                customerUserId = existingUser.Id;
        }

        var delivery = new PhotoDelivery
        {
            StoreId = req.StoreId,
            AppointmentId = req.AppointmentId,
            CustomerUserId = customerUserId,
            Title = req.Title.Trim(),
            ShootType = string.IsNullOrWhiteSpace(req.ShootType) ? "Vesikalık" : req.ShootType.Trim(),
            Note = req.Note,
            Status = customerUserId.HasValue ? DeliveryStatus.Preparing : DeliveryStatus.AwaitingAccountMatch,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(req.RetentionDays > 0 ? req.RetentionDays : 90),
            CreatedByUserId = userId
        };

        if (!customerUserId.HasValue)
        {
            if (string.IsNullOrEmpty(normPhone) && string.IsNullOrEmpty(normEmail))
                return BadRequest(new { message = "Randevusuz teslimat için müşteri telefon numarası veya e-posta adresi gereklidir." });

            delivery.PendingClaim = new PendingDeliveryClaim
            {
                TargetPhone = normPhone,
                TargetEmail = normEmail,
                Status = ClaimStatus.Pending
            };
        }

        _db.PhotoDeliveries.Add(delivery);
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            StoreId = req.StoreId,
            Action = "DeliveryCreated",
            EntityType = "PhotoDelivery",
            EntityId = delivery.Id.ToString(),
            Details = customerUserId.HasValue ? $"Linked to user {customerUserId}" : $"Pending claim for {normPhone ?? normEmail}"
        });

        await _db.SaveChangesAsync();
        return Ok(new { delivery.Id, Status = delivery.Status.ToString(), delivery.CustomerUserId });
    }

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpPost("{deliveryId:guid}/photos")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> UploadPhotos(Guid deliveryId, [FromForm] List<IFormFile> files)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var delivery = await _db.PhotoDeliveries.Include(d => d.Photos).FirstOrDefaultAsync(d => d.Id == deliveryId);
        if (delivery == null) return NotFound();

        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == delivery.StoreId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        if (files == null || files.Count == 0)
            return BadRequest(new { message = "Yüklenecek dosya seçilmedi." });

        var uploadedIds = new List<Guid>();
        int order = delivery.Photos.Count;

        foreach (var file in files)
        {
            var ext = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(ext))
                return BadRequest(new { message = $"Desteklenmeyen dosya uzantısı: {ext}" });

            if (file.Length <= 0 || file.Length > MaxFileSizeBytes)
                return BadRequest(new { message = "Dosya boyutu 25 MB sınırını aşamaz." });

            await using var stream = file.OpenReadStream();
            var storageKey = await _storage.SaveAsync(stream, ext);

            var asset = new FileAsset
            {
                StoreId = delivery.StoreId,
                UploadedByUserId = userId,
                OriginalFileName = Path.GetFileName(file.FileName),
                ContentType = file.ContentType,
                SizeBytes = file.Length,
                StorageKey = storageKey
            };
            _db.FileAssets.Add(asset);

            _db.PhotoDeliveryPhotos.Add(new PhotoDeliveryPhoto
            {
                DeliveryId = delivery.Id,
                FileAssetId = asset.Id,
                SortOrder = ++order
            });

            uploadedIds.Add(asset.Id);
        }

        if (delivery.CustomerUserId.HasValue && delivery.Status == DeliveryStatus.Preparing)
            delivery.Status = DeliveryStatus.Ready;

        await _db.SaveChangesAsync();

        if (delivery.CustomerUserId.HasValue)
            await _notifications.SendAsync(delivery.CustomerUserId, null, "Fotoğraflarınız Hazır!", $"{delivery.Title} teslimatınız Fotoğraf Kasam'a eklendi.");
        else if (delivery.PendingClaim != null)
            await _notifications.SendAsync(null, delivery.PendingClaim.TargetPhone ?? delivery.PendingClaim.TargetEmail, "Fotoğraflarınız FotoAL'da!", "Fotoğraflarınızı görmek için FotoAL'a giriş yapıp iletişim bilginizi doğrulayın.");

        return Ok(new { uploadedCount = uploadedIds.Count, status = delivery.Status.ToString() });
    }

    [Authorize(Roles = "PhotographerOwner,PhotographerStaff")]
    [HttpGet("store/{storeId:guid}")]
    public async Task<IActionResult> StoreDeliveries(Guid storeId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isMember = await _db.StoreMemberships.AnyAsync(m => m.StoreId == storeId && m.UserId == userId && m.IsActive);
        if (!isMember) return Forbid();

        var items = await _db.PhotoDeliveries
            .Where(d => d.StoreId == storeId)
            .Include(d => d.Photos)
            .Include(d => d.PendingClaim)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new
            {
                d.Id,
                d.Title,
                d.ShootType,
                Status = d.Status.ToString(),
                PhotoCount = d.Photos.Count,
                d.CreatedAt,
                d.ExpiresAtUtc,
                PendingTarget = d.PendingClaim != null ? (d.PendingClaim.TargetPhone ?? d.PendingClaim.TargetEmail) : null
            })
            .ToListAsync();
        return Ok(items);
    }

    [Authorize]
    [HttpGet("vault")]
    public async Task<IActionResult> MyVault([FromQuery] Guid? storeId, [FromQuery] string? shootType)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var query = _db.PhotoDeliveries
            .Where(d => d.CustomerUserId == userId && d.Status != DeliveryStatus.Cancelled)
            .Include(d => d.Store)
            .Include(d => d.Photos).ThenInclude(p => p.FileAsset)
            .AsQueryable();

        if (storeId.HasValue) query = query.Where(d => d.StoreId == storeId.Value);
        if (!string.IsNullOrWhiteSpace(shootType)) query = query.Where(d => d.ShootType == shootType);

        var deliveries = await query.OrderByDescending(d => d.CreatedAt).ToListAsync();

        var result = deliveries.Select(d => new
        {
            d.Id,
            d.Title,
            d.ShootType,
            d.Note,
            Status = d.Status.ToString(),
            StoreName = d.Store.Name,
            StoreSlug = d.Store.Slug,
            d.CreatedAt,
            d.ExpiresAtUtc,
            d.AllowOriginalDownload,
            Photos = d.Photos.OrderBy(p => p.SortOrder).Select(p =>
            {
                var token = _storage.CreateSignedToken(p.FileAssetId, userId, TimeSpan.FromMinutes(30));
                return new
                {
                    p.Id,
                    p.FileAssetId,
                    FileName = p.FileAsset.OriginalFileName,
                    p.FileAsset.SizeBytes,
                    SignedUrl = $"/api/deliveries/files/{p.FileAssetId}?token={Uri.EscapeDataString(token)}"
                };
            })
        });

        return Ok(result);
    }

    [HttpGet("files/{fileAssetId:guid}")]
    public async Task<IActionResult> GetFile(Guid fileAssetId, [FromQuery] string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || !_storage.ValidateSignedToken(token, fileAssetId, out _))
            return Unauthorized(new { message = "Geçersiz veya süresi dolmuş dosya erişim anahtarı." });

        var asset = await _db.FileAssets.FirstOrDefaultAsync(f => f.Id == fileAssetId);
        if (asset == null) return NotFound();

        var stream = await _storage.OpenReadAsync(asset.StorageKey);
        if (stream == null) return NotFound();

        return File(stream, asset.ContentType, asset.OriginalFileName);
    }
}
