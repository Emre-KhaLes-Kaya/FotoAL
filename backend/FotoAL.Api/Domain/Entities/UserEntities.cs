using System.ComponentModel.DataAnnotations;

namespace FotoAL.Api.Domain.Entities;

public enum ContactType
{
    Email = 1,
    Phone = 2
}

public enum StoreRole
{
    Owner = 1,
    Staff = 2
}

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;
    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }
    public bool PhoneVerified { get; set; }
    [Required]
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public CustomerProfile? CustomerProfile { get; set; }
    public PhotographerProfile? PhotographerProfile { get; set; }
    public ICollection<UserContact> Contacts { get; set; } = new List<UserContact>();
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<StoreMembership> StoreMemberships { get; set; } = new List<StoreMembership>();
}

public class UserContact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public ContactType Type { get; set; }
    [Required, MaxLength(256)]
    public string Value { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? VerifiedAt { get; set; }
}

public class CustomerProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    [MaxLength(500)]
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class PhotographerProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    [MaxLength(150)]
    public string? Title { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Role
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(50)]
    public string Name { get; set; } = string.Empty; // Customer, PhotographerOwner, PhotographerStaff, PlatformAdmin
    [MaxLength(200)]
    public string? Description { get; set; }
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public class UserRole
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
}

public class StoreMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public StoreRole StoreRole { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class OtpVerification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public ContactType ContactType { get; set; }
    [Required, MaxLength(256)]
    public string TargetValue { get; set; } = string.Empty;
    [Required, MaxLength(12)]
    public string Code { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public bool IsUsed { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
