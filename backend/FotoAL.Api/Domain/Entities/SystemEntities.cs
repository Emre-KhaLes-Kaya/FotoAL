using System.ComponentModel.DataAnnotations;

namespace FotoAL.Api.Domain.Entities;

public class FileAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Guid UploadedByUserId { get; set; }
    [Required, MaxLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    [Required, MaxLength(500)]
    public string StorageKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    [MaxLength(256)]
    public string? TargetContact { get; set; }
    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;
    [Required, MaxLength(1000)]
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public Guid? StoreId { get; set; }
    [Required, MaxLength(100)]
    public string Action { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;
    [MaxLength(100)]
    public string? EntityId { get; set; }
    [MaxLength(1000)]
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SupportTicket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    [Required, MaxLength(200)]
    public string Subject { get; set; } = string.Empty;
    [Required, MaxLength(2000)]
    public string Message { get; set; } = string.Empty;
    [Required, MaxLength(40)]
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
