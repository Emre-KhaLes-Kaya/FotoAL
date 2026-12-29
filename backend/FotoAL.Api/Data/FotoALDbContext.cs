using FotoAL.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Data;

public class FotoALDbContext : DbContext
{
    public FotoALDbContext(DbContextOptions<FotoALDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserContact> UserContacts => Set<UserContact>();
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<PhotographerProfile> PhotographerProfiles => Set<PhotographerProfile>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<StoreMembership> StoreMemberships => Set<StoreMembership>();
    public DbSet<OtpVerification> OtpVerifications => Set<OtpVerification>();

    public DbSet<City> Cities => Set<City>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<StoreService> StoreServices => Set<StoreService>();
    public DbSet<StoreProduct> StoreProducts => Set<StoreProduct>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<StoreWorkingHour> StoreWorkingHours => Set<StoreWorkingHour>();
    public DbSet<StoreClosure> StoreClosures => Set<StoreClosure>();

    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistories => Set<AppointmentStatusHistory>();

    public DbSet<PhotoDelivery> PhotoDeliveries => Set<PhotoDelivery>();
    public DbSet<PhotoDeliveryPhoto> PhotoDeliveryPhotos => Set<PhotoDeliveryPhoto>();
    public DbSet<PendingDeliveryClaim> PendingDeliveryClaims => Set<PendingDeliveryClaim>();
    public DbSet<DeliveryAccessEvent> DeliveryAccessEvents => Set<DeliveryAccessEvent>();

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    public DbSet<FileAsset> FileAssets => Set<FileAsset>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.PhoneNumber).IsUnique().HasFilter("[PhoneNumber] IS NOT NULL");
        });

        modelBuilder.Entity<UserRole>(e =>
        {
            e.HasKey(ur => new { ur.UserId, ur.RoleId });
            e.HasOne(ur => ur.User).WithMany(u => u.UserRoles).HasForeignKey(ur => ur.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(ur => ur.Role).WithMany(r => r.UserRoles).HasForeignKey(ur => ur.RoleId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Role>(e =>
        {
            e.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<Store>(e =>
        {
            e.HasIndex(s => s.Slug).IsUnique();
            e.HasOne(s => s.City).WithMany().HasForeignKey(s => s.CityId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(s => s.District).WithMany().HasForeignKey(s => s.DistrictId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StoreMembership>(e =>
        {
            e.HasIndex(m => new { m.StoreId, m.UserId }).IsUnique();
            e.HasOne(m => m.Store).WithMany(s => s.Memberships).HasForeignKey(m => m.StoreId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.User).WithMany(u => u.StoreMemberships).HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StoreService>(e =>
        {
            e.Property(s => s.Price).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ProductVariant>(e =>
        {
            e.Property(v => v.UnitPrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Appointment>(e =>
        {
            e.Property(a => a.QuotedPrice).HasPrecision(18, 2);
            e.HasOne(a => a.Store).WithMany().HasForeignKey(a => a.StoreId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Service).WithMany().HasForeignKey(a => a.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.CustomerUser).WithMany().HasForeignKey(a => a.CustomerUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PhotoDelivery>(e =>
        {
            e.HasOne(d => d.Store).WithMany().HasForeignKey(d => d.StoreId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(d => d.Appointment).WithMany().HasForeignKey(d => d.AppointmentId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(d => d.CustomerUser).WithMany().HasForeignKey(d => d.CustomerUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(d => d.PendingClaim).WithOne(c => c.Delivery).HasForeignKey<PendingDeliveryClaim>(c => c.DeliveryId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PhotoDeliveryPhoto>(e =>
        {
            e.HasOne(p => p.Delivery).WithMany(d => d.Photos).HasForeignKey(p => p.DeliveryId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(p => p.FileAsset).WithMany().HasForeignKey(p => p.FileAssetId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.HasIndex(o => o.OrderNumber).IsUnique();
            e.Property(o => o.TotalAmount).HasPrecision(18, 2);
            e.HasOne(o => o.Store).WithMany().HasForeignKey(o => o.StoreId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.CustomerUser).WithMany().HasForeignKey(o => o.CustomerUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(i => i.UnitPrice).HasPrecision(18, 2);
            e.Property(i => i.LineTotal).HasPrecision(18, 2);
            e.HasOne(i => i.ProductVariant).WithMany().HasForeignKey(i => i.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.Property(p => p.Amount).HasPrecision(18, 2);
            e.HasIndex(p => p.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
        });

        modelBuilder.Entity<SubscriptionPlan>(e =>
        {
            e.Property(p => p.MonthlyPrice).HasPrecision(18, 2);
        });
    }
}
