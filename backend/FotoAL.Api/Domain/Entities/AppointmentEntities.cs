using System.ComponentModel.DataAnnotations;

namespace FotoAL.Api.Domain.Entities;

public enum AppointmentStatus
{
    Pending = 1,
    Confirmed = 2,
    Completed = 3,
    Cancelled = 4,
    Rejected = 5,
    NoShow = 6
}

public class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public Guid ServiceId { get; set; }
    public StoreService Service { get; set; } = null!;
    public Guid CustomerUserId { get; set; }
    public User CustomerUser { get; set; } = null!;
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    [MaxLength(500)]
    public string? CustomerNote { get; set; }
    [MaxLength(500)]
    public string? PhotographerNote { get; set; }
    public decimal QuotedPrice { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<AppointmentStatusHistory> StatusHistory { get; set; } = new List<AppointmentStatusHistory>();
}

public class AppointmentStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public AppointmentStatus FromStatus { get; set; }
    public AppointmentStatus ToStatus { get; set; }
    public Guid ChangedByUserId { get; set; }
    [MaxLength(300)]
    public string? Reason { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
