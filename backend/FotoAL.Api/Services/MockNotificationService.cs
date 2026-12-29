using FotoAL.Api.Data;
using FotoAL.Api.Domain.Entities;

namespace FotoAL.Api.Services;

public interface IMockNotificationService
{
    Task SendAsync(Guid? userId, string? targetContact, string title, string message, CancellationToken ct = default);
}

public class MockNotificationService : IMockNotificationService
{
    private readonly FotoALDbContext _db;
    private readonly ILogger<MockNotificationService> _logger;

    public MockNotificationService(FotoALDbContext db, ILogger<MockNotificationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task SendAsync(Guid? userId, string? targetContact, string title, string message, CancellationToken ct = default)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            TargetContact = targetContact,
            Title = title,
            Message = message
        });
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("[MOCK NOTIFICATION] To={Target} Title={Title}", targetContact ?? userId?.ToString(), title);
    }
}
