using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using IsEmri.Domain.Geo;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class MatchingService
{
    private readonly IAppDbContext _db;
    private readonly NotificationService _notifications;

    public MatchingService(IAppDbContext db, NotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<IReadOnlyList<CraftsmanProfile>> FindCandidatesAsync(WorkOrder order, CancellationToken ct = default)
    {
        var address = await _db.Addresses.FirstAsync(x => x.Id == order.AddressId, ct);
        var craftsmen = await _db.CraftsmanProfiles
            .Include(x => x.User)
            .Include(x => x.Categories)
            .Where(x => x.KycStatus == KycStatus.Approved
                        && x.IsAvailable
                        && !x.User.IsSuspended
                        && x.Categories.Any(c => c.ServiceCategoryId == order.CategoryId))
            .ToListAsync(ct);

        return craftsmen
            .Select(c => new
            {
                Craftsman = c,
                Distance = GeoHelper.DistanceKm(address.Latitude, address.Longitude, c.BaseLatitude, c.BaseLongitude),
                Score = (c.IsPro ? 2.0 : 0) + c.AverageRating - (c.NoShowCount * 0.5)
            })
            .Where(x => x.Distance <= x.Craftsman.ServiceRadiusKm)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Distance)
            .Select(x => x.Craftsman)
            .Take(10)
            .ToList();
    }

    public async Task NotifyCandidatesAsync(WorkOrder order, CancellationToken ct = default)
    {
        var candidates = await FindCandidatesAsync(order, ct);
        foreach (var c in candidates.Take(5))
        {
            await _notifications.PushAsync(
                c.UserId,
                "Yeni iş emri",
                $"{order.Title} — {order.Urgency}",
                $"{{\"workOrderId\":\"{order.Id}\"}}",
                ct);
        }
    }
}
