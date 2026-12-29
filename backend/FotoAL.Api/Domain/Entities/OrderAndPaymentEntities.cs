using System.ComponentModel.DataAnnotations;

namespace FotoAL.Api.Domain.Entities;

public enum OrderStatus
{
    Pending = 1,
    Preparing = 2,
    ReadyForPickup = 3,
    Delivered = 4,
    Cancelled = 5
}

public enum PaymentStatus
{
    Unpaid = 1,
    PaidOnlineMock = 2,
    PaidInStore = 3,
    Failed = 4,
    Refunded = 5
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public Guid CustomerUserId { get; set; }
    public User CustomerUser { get; set; } = null!;
    [Required, MaxLength(30)]
    public string OrderNumber { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public decimal TotalAmount { get; set; }
    [MaxLength(500)]
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid ProductVariantId { get; set; }
    public ProductVariant ProductVariant { get; set; } = null!;
    public Guid? SourceFileAssetId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? OrderId { get; set; }
    public Guid? StoreId { get; set; }
    [Required, MaxLength(50)]
    public string Provider { get; set; } = "MockSandbox"; // MockSandbox, InStoreCash, InStorePos
    public decimal Amount { get; set; }
    [MaxLength(10)]
    public string Currency { get; set; } = "TRY";
    public PaymentStatus Status { get; set; } = PaymentStatus.Unpaid;
    [MaxLength(120)]
    public string? IdempotencyKey { get; set; }
    [MaxLength(120)]
    public string? ExternalReference { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SubscriptionPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
    public long StorageQuotaBytes { get; set; }
    public int MaxStaffCount { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public Guid PlanId { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}
