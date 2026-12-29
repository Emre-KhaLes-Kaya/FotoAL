using System.ComponentModel.DataAnnotations;

namespace FotoAL.Api.Domain.Entities;

public class City
{
    public int Id { get; set; }
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public int PlateCode { get; set; }
    public ICollection<District> Districts { get; set; } = new List<District>();
}

public class District
{
    public int Id { get; set; }
    public int CityId { get; set; }
    public City City { get; set; } = null!;
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}

public class Store
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string Slug { get; set; } = string.Empty;
    [MaxLength(1000)]
    public string? Description { get; set; }
    public int CityId { get; set; }
    public City City { get; set; } = null!;
    public int DistrictId { get; set; }
    public District District { get; set; } = null!;
    [MaxLength(400)]
    public string? Address { get; set; }
    [MaxLength(20)]
    public string? Phone { get; set; }
    [MaxLength(500)]
    public string? MapUrl { get; set; }
    [MaxLength(500)]
    public string? LogoUrl { get; set; }
    [MaxLength(500)]
    public string? CoverImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsApproved { get; set; } = true;
    public int DefaultRetentionDays { get; set; } = 90;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<StoreMembership> Memberships { get; set; } = new List<StoreMembership>();
    public ICollection<StoreService> Services { get; set; } = new List<StoreService>();
    public ICollection<StoreProduct> Products { get; set; } = new List<StoreProduct>();
    public ICollection<StoreWorkingHour> WorkingHours { get; set; } = new List<StoreWorkingHour>();
    public ICollection<StoreClosure> Closures { get; set; } = new List<StoreClosure>();
}

public class StoreService
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;
    [Required, MaxLength(80)]
    public string Category { get; set; } = "Genel"; // Vesikalık, Biyometrik, Portre, Düğün, Aile
    [MaxLength(500)]
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public int MaxConcurrentBookings { get; set; } = 1;
    public bool IsActive { get; set; } = true;
}

public class StoreProduct
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
}

public class ProductVariant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public StoreProduct Product { get; set; } = null!;
    [Required, MaxLength(60)]
    public string Size { get; set; } = "10x15"; // 10x15, 13x18, 15x21
    [MaxLength(40)]
    public string Finish { get; set; } = "Parlak"; // Mat, Parlak
    public bool HasBorder { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; } = true;
}

public class StoreWorkingHour
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan OpenTime { get; set; }
    public TimeSpan CloseTime { get; set; }
    public bool IsClosed { get; set; }
}

public class StoreClosure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public DateTime Date { get; set; }
    [MaxLength(200)]
    public string? Reason { get; set; }
}
