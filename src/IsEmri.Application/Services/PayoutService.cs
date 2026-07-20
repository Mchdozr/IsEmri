using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class PayoutService
{
    private readonly IAppDbContext _db;

    public PayoutService(IAppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Payout>> RunWeeklyPayoutsAsync(CancellationToken ct = default)
    {
        var end = DateTime.UtcNow;
        var start = end.AddDays(-7);
        var released = await _db.PaymentEscrows
            .Include(x => x.WorkOrder)
            .Where(x => x.Status == EscrowStatus.Released
                        && x.ReleasedAtUtc >= start
                        && x.ReleasedAtUtc < end
                        && x.WorkOrder.CraftsmanProfileId != null)
            .ToListAsync(ct);

        var groups = released.GroupBy(x => x.WorkOrder.CraftsmanProfileId!.Value);
        var payouts = new List<Payout>();
        foreach (var g in groups)
        {
            var payout = new Payout
            {
                CraftsmanProfileId = g.Key,
                Amount = g.Sum(x => x.CraftsmanNet),
                PeriodStartUtc = start,
                PeriodEndUtc = end,
                Status = "Paid",
                PaidAtUtc = DateTime.UtcNow
            };
            _db.Payouts.Add(payout);
            payouts.Add(payout);
        }

        await _db.SaveChangesAsync(ct);
        return payouts;
    }

    public async Task<object> EarningsAsync(Guid craftsmanUserId, CancellationToken ct = default)
    {
        var profile = await _db.CraftsmanProfiles.FirstAsync(x => x.UserId == craftsmanUserId, ct);
        var escrows = await _db.PaymentEscrows
            .Include(x => x.WorkOrder)
            .Where(x => x.WorkOrder.CraftsmanProfileId == profile.Id)
            .ToListAsync(ct);
        var payouts = await _db.Payouts.Where(x => x.CraftsmanProfileId == profile.Id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(10)
            .ToListAsync(ct);

        return new
        {
            Held = escrows.Where(x => x.Status == EscrowStatus.Held).Sum(x => x.CraftsmanNet),
            Released = escrows.Where(x => x.Status == EscrowStatus.Released).Sum(x => x.CraftsmanNet),
            Fees = escrows.Sum(x => x.PlatformFee),
            Payouts = payouts
        };
    }
}
