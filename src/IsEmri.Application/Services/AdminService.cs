using IsEmri.Application.Abstractions;
using IsEmri.Application.Dtos;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class AdminService
{
    private readonly IAppDbContext _db;
    private readonly PaymentService _payments;
    private readonly NotificationService _notifications;
    private readonly RiskService _risk;

    public AdminService(IAppDbContext db, PaymentService payments, NotificationService notifications, RiskService risk)
    {
        _db = db;
        _payments = payments;
        _notifications = notifications;
        _risk = risk;
    }

    public async Task<IReadOnlyList<KycQueueItemDto>> PendingKycAsync(CancellationToken ct = default)
    {
        return await _db.CraftsmanProfiles.AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Documents)
            .Where(x => x.KycStatus == KycStatus.Pending)
            .OrderBy(x => x.CreatedAtUtc)
            .Select(x => new KycQueueItemDto(
                x.Id,
                x.DisplayName,
                x.User.Phone,
                x.District,
                x.TaxNumber,
                x.Documents.Count,
                x.CreatedAtUtc))
            .ToListAsync(ct);
    }

    public async Task ApproveKycAsync(Guid profileId, bool approve, string? reason, CancellationToken ct = default)
    {
        var profile = await _db.CraftsmanProfiles.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == profileId, ct)
            ?? throw new InvalidOperationException("Profil yok.");
        profile.KycStatus = approve ? KycStatus.Approved : KycStatus.Rejected;
        profile.KycRejectReason = approve ? null : reason;
        await _db.SaveChangesAsync(ct);
        await _notifications.PushAsync(profile.UserId, approve ? "KYC onaylandı" : "KYC reddedildi", reason ?? "", null, ct);
    }

    public async Task ResolveDisputeAsync(Guid disputeId, ResolveDisputeDto dto, CancellationToken ct = default)
    {
        var dispute = await _db.Disputes.FirstOrDefaultAsync(x => x.Id == disputeId, ct)
            ?? throw new InvalidOperationException("İhtilaf yok.");
        var order = await _db.WorkOrders.FirstOrDefaultAsync(x => x.Id == dispute.WorkOrderId, ct)
            ?? throw new InvalidOperationException("İş emri yok.");

        dispute.Status = dto.Resolution;
        dispute.RefundAmount = dto.RefundAmount;
        dispute.AdminNote = dto.AdminNote;
        dispute.ResolvedAtUtc = DateTime.UtcNow;

        var from = order.Status;
        order.Status = WorkOrderStatus.Closed;
        order.ClosedAtUtc = DateTime.UtcNow;
        _db.WorkOrderStatusHistories.Add(new Domain.Entities.WorkOrderStatusHistory
        {
            WorkOrderId = order.Id,
            FromStatus = from,
            ToStatus = WorkOrderStatus.Closed,
            Note = $"İhtilaf: {dto.Resolution}"
        });

        if (dto.Resolution is "ResolvedCustomer" or "Partial")
        {
            await _payments.RefundAsync(order.Id, dto.RefundAmount, ct);
        }
        else
        {
            await _payments.ReleaseAsync(order.Id, ct);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task AutoEscalateDisputesAsync(CancellationToken ct = default)
    {
        var due = await _db.Disputes
            .Include(x => x.WorkOrder)
            .Where(x => x.Status == "Open" && x.AutoEscalateAtUtc <= DateTime.UtcNow)
            .ToListAsync(ct);

        foreach (var d in due)
        {
            await ResolveDisputeAsync(d.Id, new ResolveDisputeDto("Partial", d.WorkOrder.TotalAmount * 0.5m, "Otomatik eskalasyon — %50 iade"), ct);
        }
    }

    public async Task UpdateCommissionAsync(UpdateCommissionDto dto, CancellationToken ct = default)
    {
        var settings = await _db.PlatformSettings.FirstAsync(ct);
        settings.DefaultCommissionRate = dto.DefaultCommissionRate;
        settings.ProCommissionRate = dto.ProCommissionRate;
        settings.MaxBidsPerOrder = dto.MaxBidsPerOrder;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SuspendUserAsync(Guid userId, bool suspend, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct)
            ?? throw new InvalidOperationException("Kullanıcı yok.");
        user.IsSuspended = suspend;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<KpiDto> GetKpisAsync(CancellationToken ct = default)
    {
        var weekAgo = DateTime.UtcNow.AddDays(-7);
        var orders = await _db.WorkOrders.AsNoTracking().Where(x => x.CreatedAtUtc >= weekAgo).ToListAsync(ct);
        var completed = orders.Count(x => x.Status == WorkOrderStatus.Closed);
        var disputed = orders.Count(x => x.Status == WorkOrderStatus.Disputed);
        var escrows = await _db.PaymentEscrows.AsNoTracking()
            .Where(x => x.HeldAtUtc >= weekAgo)
            .ToListAsync(ct);
        var gmv = escrows.Sum(x => x.Amount);
        var fees = escrows.Sum(x => x.PlatformFee);
        var matchSeconds = orders
            .Where(x => x.PublishedAtUtc is not null && x.AssignedAtUtc is not null)
            .Select(x => (x.AssignedAtUtc!.Value - x.PublishedAtUtc!.Value).TotalSeconds)
            .DefaultIfEmpty(0)
            .Average();

        return new KpiDto(
            completed,
            orders.Count == 0 ? 0 : (double)completed / orders.Count,
            orders.Count == 0 ? 0 : (double)disputed / orders.Count,
            gmv,
            gmv == 0 ? 0 : fees / gmv,
            matchSeconds,
            await _db.CraftsmanProfiles.CountAsync(x => x.KycStatus == KycStatus.Approved && x.IsAvailable, ct),
            await _db.CraftsmanProfiles.CountAsync(x => x.KycStatus == KycStatus.Pending, ct));
    }

    public Task<IReadOnlyList<object>> SuspiciousAsync(CancellationToken ct = default) => _risk.FlagSuspiciousAsync(ct);
}
