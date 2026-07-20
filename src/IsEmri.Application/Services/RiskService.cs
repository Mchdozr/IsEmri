using IsEmri.Application.Abstractions;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class RiskService
{
    private readonly IAppDbContext _db;

    public RiskService(IAppDbContext db) => _db = db;

    public async Task BumpUserRiskAsync(Guid userId, double delta, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (user is null)
        {
            return;
        }

        user.RiskScore = Math.Min(100, user.RiskScore + delta);
        if (user.RiskScore >= 80)
        {
            user.IsSuspended = true;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task RecalculateCraftsmanRiskAsync(Guid craftsmanProfileId, CancellationToken ct = default)
    {
        var profile = await _db.CraftsmanProfiles.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == craftsmanProfileId, ct);
        if (profile is null)
        {
            return;
        }

        var cancelRate = 0.0;
        var total = await _db.WorkOrders.CountAsync(x => x.CraftsmanProfileId == craftsmanProfileId, ct);
        if (total > 0)
        {
            var cancelled = await _db.WorkOrders.CountAsync(
                x => x.CraftsmanProfileId == craftsmanProfileId && x.Status == WorkOrderStatus.Cancelled, ct);
            cancelRate = (double)cancelled / total;
        }

        var score = profile.NoShowCount * 15 + cancelRate * 40 + (5 - Math.Min(5, profile.AverageRating)) * 8;
        profile.User.RiskScore = Math.Clamp(score, 0, 100);
        if (profile.User.RiskScore >= 75 || profile.NoShowCount >= 3)
        {
            profile.KycStatus = KycStatus.Suspended;
            profile.User.IsSuspended = true;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<object>> FlagSuspiciousAsync(CancellationToken ct = default)
    {
        var sameIban = await _db.CraftsmanProfiles
            .Where(x => x.Iban != null && x.Iban != "")
            .GroupBy(x => x.Iban!)
            .Where(g => g.Count() > 1)
            .Select(g => new { Iban = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var highRisk = await _db.Users
            .Where(x => x.RiskScore >= 50)
            .Select(x => new { x.Id, x.Phone, x.RiskScore, x.IsSuspended })
            .ToListAsync(ct);

        return sameIban.Cast<object>().Concat(highRisk).ToList();
    }
}
