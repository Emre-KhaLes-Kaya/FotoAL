using System.ComponentModel.DataAnnotations;

namespace FotoAL.Api.Domain.Entities;

public enum DeliveryStatus
{
    Preparing = 1,
    Ready = 2,
    AwaitingAccountMatch = 3,
    Viewed = 4,
    Downloaded = 5,
    Expired = 6,
    Cancelled = 7
}

public enum ClaimStatus
{
    Pending = 1,
    Claimed = 2,
    Reassigned = 3,
    Cancelled = 4
}

public class PhotoDelivery
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    public Guid? CustomerUserId { get; set; }
    public User? CustomerUser { get; set; }
    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;
    [Required, MaxLength(60)]
    public string ShootType { get; set; } = "Vesikalık"; // Vesikalık, Biyometrik, Portre, Aile, Düğün / Nişan, Diğer
    [MaxLength(500)]
    public string? Note { get; set; }
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Preparing;
    public bool AllowOriginalDownload { get; set; } = true;
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddDays(90);
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<PhotoDeliveryPhoto> Photos { get; set; } = new List<PhotoDeliveryPhoto>();
    public PendingDeliveryClaim? PendingClaim { get; set; }
    public ICollection<DeliveryAccessEvent> AccessEvents { get; set; } = new List<DeliveryAccessEvent>();
}

public class PhotoDeliveryPhoto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeliveryId { get; set; }
    public PhotoDelivery Delivery { get; set; } = null!;
    public Guid FileAssetId { get; set; }
    public FileAsset FileAsset { get; set; } = null!;
    [MaxLength(200)]
    public string? Caption { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class PendingDeliveryClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeliveryId { get; set; }
    public PhotoDelivery Delivery { get; set; } = null!;
    [MaxLength(256)]
    public string? TargetEmail { get; set; }
    [MaxLength(20)]
    public string? TargetPhone { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;
    public Guid? ClaimedByUserId { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class DeliveryAccessEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeliveryId { get; set; }
    public PhotoDelivery Delivery { get; set; } = null!;
    public Guid? UserId { get; set; }
    [Required, MaxLength(50)]
    public string EventType { get; set; } = string.Empty; // Viewed, Downloaded, Claimed
    [MaxLength(64)]
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
