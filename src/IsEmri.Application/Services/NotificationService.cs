using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;

namespace IsEmri.Application.Services;

public class NotificationService
{
    private readonly IAppDbContext _db;

    public NotificationService(IAppDbContext db) => _db = db;

    public async Task PushAsync(Guid userId, string title, string body, string? dataJson = null, CancellationToken ct = default)
    {
        _db.PushNotifications.Add(new PushNotification
        {
            UserId = userId,
            Title = title,
            Body = body,
            DataJson = dataJson
        });
        await _db.SaveChangesAsync(ct);
    }
}
