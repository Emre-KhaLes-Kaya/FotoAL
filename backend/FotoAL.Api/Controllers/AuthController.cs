using System.Security.Claims;
using FotoAL.Api.Data;
using FotoAL.Api.Domain.Entities;
using FotoAL.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly FotoALDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly IWebHostEnvironment _env;

    public AuthController(FotoALDbContext db, IJwtTokenService jwt, IWebHostEnvironment env)
    {
        _db = db;
        _jwt = jwt;
        _env = env;
    }

    public record RegisterRequest(string FirstName, string LastName, string Email, string? PhoneNumber, string Password, string Role = "Customer");
    public record LoginRequest(string Email, string Password);
    public record OtpRequestDto(ContactType ContactType, string TargetValue);
    public record OtpVerifyDto(ContactType ContactType, string TargetValue, string Code);

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return BadRequest(new { message = "Bu e-posta adresi zaten kayıtlı." });

        var normalizedPhone = PhoneNormalizer.NormalizeTurkeyPhone(req.PhoneNumber);
        if (!string.IsNullOrEmpty(normalizedPhone) && await _db.Users.AnyAsync(u => u.PhoneNumber == normalizedPhone))
            return BadRequest(new { message = "Bu telefon numarası zaten kayıtlı." });

        var roleName = req.Role == "PhotographerOwner" ? "PhotographerOwner" : "Customer";
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null) return StatusCode(500, new { message = "Rol tanımı bulunamadı." });

        var user = new User
        {
            FirstName = req.FirstName.Trim(),
            LastName = req.LastName.Trim(),
            Email = email,
            PhoneNumber = normalizedPhone,
            EmailVerified = false,
            PhoneVerified = false
        };
        var hasher = new PasswordHasher<User>();
        user.PasswordHash = hasher.HashPassword(user, req.Password);
        user.UserRoles.Add(new UserRole { RoleId = role.Id });

        if (roleName == "Customer")
            user.CustomerProfile = new CustomerProfile();
        else
            user.PhotographerProfile = new PhotographerProfile { Title = "İşletme Sahibi" };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var token = _jwt.GenerateToken(user, new[] { roleName });
        return Ok(new
        {
            token,
            user = new { user.Id, user.FirstName, user.LastName, user.Email, user.PhoneNumber, user.EmailVerified, user.PhoneVerified, roles = new[] { roleName } }
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !user.IsActive)
        {
            _db.AuditLogs.Add(new AuditLog
            {
                Action = "UserLoginFailed",
                EntityType = "User",
                Details = $"Failed login attempt for {email}"
            });
            await _db.SaveChangesAsync();
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        }

        var hasher = new PasswordHasher<User>();
        var res = hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password);
        if (res == PasswordVerificationResult.Failed)
        {
            _db.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                Action = "UserLoginFailed",
                EntityType = "User",
                EntityId = user.Id.ToString(),
                Details = $"Invalid password for {email}"
            });
            await _db.SaveChangesAsync();
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        }

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var token = _jwt.GenerateToken(user, roles);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "UserLoginSuccess",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            Details = $"Logged in via Email/Password"
        });
        await _db.SaveChangesAsync();

        return Ok(new
        {
            token,
            user = new { user.Id, user.FirstName, user.LastName, user.Email, user.PhoneNumber, user.EmailVerified, user.PhoneVerified, roles }
        });
    }

    public record GoogleLoginRequest(string Email, string FirstName, string LastName);

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { message = "Geçerli bir Gmail adresi giriniz." });

        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user == null)
        {
            var customerRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Customer");
            if (customerRole == null) return StatusCode(500, new { message = "Rol tanımı bulunamadı." });

            user = new User
            {
                FirstName = string.IsNullOrWhiteSpace(req.FirstName) ? "Google" : req.FirstName.Trim(),
                LastName = string.IsNullOrWhiteSpace(req.LastName) ? "Kullanıcısı" : req.LastName.Trim(),
                Email = email,
                EmailVerified = true,
                PasswordHash = Guid.NewGuid().ToString("N"),
                CustomerProfile = new CustomerProfile()
            };
            user.UserRoles.Add(new UserRole { RoleId = customerRole.Id });
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            user = await _db.Users
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .FirstAsync(u => u.Id == user.Id);
        }

        if (!user.IsActive)
            return Unauthorized(new { message = "Hesabınız pasif durumdadır." });

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var token = _jwt.GenerateToken(user, roles);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "UserGoogleLogin",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            Details = $"Quick login via Gmail ({email})"
        });
        await _db.SaveChangesAsync();

        return Ok(new
        {
            token,
            user = new { user.Id, user.FirstName, user.LastName, user.Email, user.PhoneNumber, user.EmailVerified, user.PhoneVerified, roles }
        });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = "UserLogout",
            EntityType = "User",
            EntityId = userId.ToString(),
            Details = "User logged out"
        });
        await _db.SaveChangesAsync();
        return Ok(new { message = "Çıkış kaydedildi." });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return NotFound();
        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        return Ok(new { user.Id, user.FirstName, user.LastName, user.Email, user.PhoneNumber, user.EmailVerified, user.PhoneVerified, roles });
    }

    [Authorize]
    [HttpPost("otp/request")]
    public async Task<IActionResult> RequestOtp([FromBody] OtpRequestDto req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var target = req.ContactType == ContactType.Phone
            ? PhoneNormalizer.NormalizeTurkeyPhone(req.TargetValue) ?? ""
            : req.TargetValue.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(target))
            return BadRequest(new { message = "Geçerli bir iletişim bilgisi giriniz." });

        var recentCount = await _db.OtpVerifications
            .CountAsync(o => o.UserId == userId && o.CreatedAt > DateTime.UtcNow.AddMinutes(-10));
        if (recentCount >= 5)
            return StatusCode(429, new { message = "Çok fazla doğrulama kodu isteği. Lütfen biraz bekleyin." });

        var code = Random.Shared.Next(100000, 999999).ToString();
        _db.OtpVerifications.Add(new OtpVerification
        {
            UserId = userId,
            ContactType = req.ContactType,
            TargetValue = target,
            Code = code,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        });
        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Doğrulama kodu oluşturuldu (Mock).",
            devCode = _env.IsDevelopment() ? code : null
        });
    }

    [Authorize]
    [HttpPost("otp/verify")]
    public async Task<IActionResult> VerifyOtp([FromBody] OtpVerifyDto req)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var target = req.ContactType == ContactType.Phone
            ? PhoneNormalizer.NormalizeTurkeyPhone(req.TargetValue) ?? ""
            : req.TargetValue.Trim().ToLowerInvariant();

        var otp = await _db.OtpVerifications
            .Where(o => o.UserId == userId && o.ContactType == req.ContactType && o.TargetValue == target && !o.IsUsed)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        if (otp == null || otp.ExpiresAt < DateTime.UtcNow)
            return BadRequest(new { message = "Doğrulama kodu geçersiz veya süresi dolmuş." });

        if (otp.AttemptCount >= 5)
            return BadRequest(new { message = "Maksimum deneme sayısı aşıldı." });

        if (otp.Code != req.Code.Trim())
        {
            otp.AttemptCount++;
            await _db.SaveChangesAsync();
            return BadRequest(new { message = "Doğrulama kodu hatalı." });
        }

        otp.IsUsed = true;
        var user = await _db.Users.FirstAsync(u => u.Id == userId);
        if (req.ContactType == ContactType.Phone)
        {
            user.PhoneNumber = target;
            user.PhoneVerified = true;
        }
        else
        {
            user.Email = target;
            user.EmailVerified = true;
        }

        // Claim any pending deliveries matching this verified contact
        var pendingClaims = await _db.PendingDeliveryClaims
            .Include(c => c.Delivery)
            .Where(c => c.Status == ClaimStatus.Pending &&
                        ((req.ContactType == ContactType.Phone && c.TargetPhone == target) ||
                         (req.ContactType == ContactType.Email && c.TargetEmail == target)))
            .ToListAsync();

        foreach (var claim in pendingClaims)
        {
            claim.Status = ClaimStatus.Claimed;
            claim.ClaimedByUserId = userId;
            claim.ClaimedAt = DateTime.UtcNow;
            claim.Delivery.CustomerUserId = userId;
            claim.Delivery.Status = DeliveryStatus.Ready;

            _db.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                StoreId = claim.Delivery.StoreId,
                Action = "DeliveryClaimed",
                EntityType = "PhotoDelivery",
                EntityId = claim.DeliveryId.ToString(),
                Details = $"Claimed via verified {req.ContactType}: {target}"
            });
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = "Doğrulama başarılı.", claimedDeliveriesCount = pendingClaims.Count });
    }
}
