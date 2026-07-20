using IsEmri.Application.Abstractions;
using IsEmri.Application.Dtos;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using IsEmri.Domain.WorkOrders;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class WorkOrderService
{
    private readonly IAppDbContext _db;
    private readonly MatchingService _matching;
    private readonly PaymentService _payments;
    private readonly NotificationService _notifications;
    private readonly RiskService _risk;

    public WorkOrderService(
        IAppDbContext db,
        MatchingService matching,
        PaymentService payments,
        NotificationService notifications,
        RiskService risk)
    {
        _db = db;
        _matching = matching;
        _payments = payments;
        _notifications = notifications;
        _risk = risk;
    }

    public async Task<WorkOrderDto> CreateAsync(Guid customerId, CreateWorkOrderDto dto, CancellationToken ct = default)
    {
        var category = await _db.ServiceCategories.FirstOrDefaultAsync(x => x.Id == dto.CategoryId && x.IsActive, ct)
            ?? throw new InvalidOperationException("Kategori bulunamadı.");
        _ = await _db.Addresses.FirstOrDefaultAsync(x => x.Id == dto.AddressId && x.UserId == customerId, ct)
            ?? throw new InvalidOperationException("Adres bulunamadı.");

        var order = new WorkOrder
        {
            PublicCode = $"IE-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}",
            CustomerId = customerId,
            CategoryId = dto.CategoryId,
            AddressId = dto.AddressId,
            Urgency = dto.Urgency,
            Title = dto.Title,
            Description = dto.Description,
            PreferredStartUtc = dto.PreferredStartUtc,
            PreferredEndUtc = dto.PreferredEndUtc,
            QuotedAmount = category.SuggestedMinPrice ?? 500,
            Status = WorkOrderStatus.Draft
        };

        foreach (var url in dto.MediaUrls ?? [])
        {
            order.Media.Add(new WorkOrderMedia { Url = url, Kind = "before" });
        }

        _db.WorkOrders.Add(order);
        Transition(order, WorkOrderStatus.Draft, customerId, "Oluşturuldu");
        await _db.SaveChangesAsync(ct);
        return await GetAsync(order.Id, ct);
    }

    public async Task<WorkOrderDto> PublishAsync(Guid customerId, Guid workOrderId, CancellationToken ct = default)
    {
        // Navigations yükleme — SQLite 1:1 graph concurrency hatasını önler
        var order = await _db.WorkOrders.FirstOrDefaultAsync(x => x.Id == workOrderId, ct)
            ?? throw new InvalidOperationException("İş emri yok.");
        if (order.CustomerId != customerId)
        {
            throw new UnauthorizedAccessException();
        }

        WorkOrderStateMachine.EnsureCanTransition(order.Status, WorkOrderStatus.Published);
        var target = WorkOrderStateMachine.PublishTarget(order.Urgency);
        WorkOrderStateMachine.EnsureCanTransition(WorkOrderStatus.Published, target);

        var sla = await _db.PlatformSettings.AsNoTracking()
            .Select(x => x.EmergencyAcceptSlaSeconds)
            .FirstAsync(ct);
        var now = DateTime.UtcNow;

        var from = order.Status;
        order.Status = target;
        order.PublishedAtUtc = now;
        order.MatchingDeadlineUtc = now.AddSeconds(sla);

        _db.WorkOrderStatusHistories.Add(new WorkOrderStatusHistory
        {
            WorkOrderId = workOrderId,
            FromStatus = from,
            ToStatus = WorkOrderStatus.Published,
            ActorUserId = customerId,
            Note = "Yayınlandı",
            AtUtc = now
        });
        _db.WorkOrderStatusHistories.Add(new WorkOrderStatusHistory
        {
            WorkOrderId = workOrderId,
            FromStatus = WorkOrderStatus.Published,
            ToStatus = target,
            ActorUserId = customerId,
            Note = order.Urgency == JobUrgency.Emergency ? "Acil eşleştirme" : "Teklif toplanıyor",
            AtUtc = now.AddMilliseconds(1)
        });
        await _db.SaveChangesAsync(ct);

        order = await LoadAsync(workOrderId, ct);
        await _matching.NotifyCandidatesAsync(order, ct);
        return await GetAsync(order.Id, ct);
    }

    public async Task AcceptEmergencyAsync(Guid craftsmanUserId, Guid workOrderId, CancellationToken ct = default)
    {
        var profile = await RequireCraftsmanAsync(craftsmanUserId, ct);
        var order = await LoadAsync(workOrderId, ct);
        if (order.Status != WorkOrderStatus.Matching)
        {
            throw new InvalidOperationException("İş acil eşleştirmede değil.");
        }

        WorkOrderStateMachine.EnsureCanTransition(order.Status, WorkOrderStatus.Assigned);
        order.CraftsmanProfileId = profile.Id;
        order.AssignedAtUtc = DateTime.UtcNow;
        Transition(order, WorkOrderStatus.Assigned, craftsmanUserId, "Usta kabul etti");
        await EnsureChatAsync(order, ct);
        await _db.SaveChangesAsync(ct);

        var rate = profile.IsPro
            ? (double)(await _db.PlatformSettings.FirstAsync(ct)).ProCommissionRate
            : (double)(await _db.PlatformSettings.FirstAsync(ct)).DefaultCommissionRate;
        await _payments.HoldEscrowAsync(order.Id, order.QuotedAmount, rate, ct);
        await _notifications.PushAsync(order.CustomerId, "Usta atandı", profile.DisplayName, null, ct);
    }

    public async Task PlaceBidAsync(Guid craftsmanUserId, Guid workOrderId, PlaceBidDto dto, CancellationToken ct = default)
    {
        var profile = await RequireCraftsmanAsync(craftsmanUserId, ct);
        var order = await LoadAsync(workOrderId, ct);
        if (order.Status != WorkOrderStatus.CollectingBids)
        {
            throw new InvalidOperationException("Teklif kabul edilmiyor.");
        }

        var settings = await _db.PlatformSettings.FirstAsync(ct);
        var bidCount = await _db.Bids.CountAsync(x => x.WorkOrderId == workOrderId, ct);
        if (bidCount >= settings.MaxBidsPerOrder)
        {
            throw new InvalidOperationException("Maksimum teklif sayısına ulaşıldı.");
        }

        if (await _db.Bids.AnyAsync(x => x.WorkOrderId == workOrderId && x.CraftsmanProfileId == profile.Id, ct))
        {
            throw new InvalidOperationException("Zaten teklif verdiniz.");
        }

        _db.Bids.Add(new Bid
        {
            WorkOrderId = workOrderId,
            CraftsmanProfileId = profile.Id,
            Amount = dto.Amount,
            Message = dto.Message
        });
        await _db.SaveChangesAsync(ct);
        await _notifications.PushAsync(order.CustomerId, "Yeni teklif", $"{profile.DisplayName}: {dto.Amount:N0} TL", null, ct);
    }

    public async Task SelectBidAsync(Guid customerId, Guid workOrderId, Guid bidId, CancellationToken ct = default)
    {
        var order = await LoadAsync(workOrderId, ct);
        if (order.CustomerId != customerId)
        {
            throw new UnauthorizedAccessException();
        }

        var bid = await _db.Bids.Include(x => x.CraftsmanProfile).FirstOrDefaultAsync(x => x.Id == bidId && x.WorkOrderId == workOrderId, ct)
            ?? throw new InvalidOperationException("Teklif yok.");

        WorkOrderStateMachine.EnsureCanTransition(order.Status, WorkOrderStatus.Assigned);
        bid.IsSelected = true;
        order.CraftsmanProfileId = bid.CraftsmanProfileId;
        order.QuotedAmount = bid.Amount;
        order.AssignedAtUtc = DateTime.UtcNow;
        Transition(order, WorkOrderStatus.Assigned, customerId, "Teklif seçildi");
        await EnsureChatAsync(order, ct);
        await _db.SaveChangesAsync(ct);

        var rate = bid.CraftsmanProfile.IsPro
            ? (double)(await _db.PlatformSettings.FirstAsync(ct)).ProCommissionRate
            : (double)(await _db.PlatformSettings.FirstAsync(ct)).DefaultCommissionRate;
        await _payments.HoldEscrowAsync(order.Id, order.QuotedAmount, rate, ct);
    }

    public async Task UpdateStatusAsync(Guid actorUserId, Guid workOrderId, WorkOrderStatus to, string? note = null, CancellationToken ct = default)
    {
        var order = await LoadAsync(workOrderId, ct);
        WorkOrderStateMachine.EnsureCanTransition(order.Status, to);
        Transition(order, to, actorUserId, note);
        if (to == WorkOrderStatus.AwaitingCustomerConfirm)
        {
            order.CompletedAtUtc = DateTime.UtcNow;
            _db.WorkOrderMedia.Add(new WorkOrderMedia
            {
                WorkOrderId = workOrderId,
                Url = "/media/after-placeholder.jpg",
                Kind = "after"
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task RequestExtraAsync(Guid craftsmanUserId, Guid workOrderId, ExtraChargeDto dto, CancellationToken ct = default)
    {
        var profile = await RequireCraftsmanAsync(craftsmanUserId, ct);
        var order = await LoadAsync(workOrderId, ct);
        if (order.CraftsmanProfileId != profile.Id)
        {
            throw new UnauthorizedAccessException();
        }

        order.ExtraAmount = dto.Amount;
        order.ExtraDescription = dto.Description;
        Transition(order, WorkOrderStatus.PendingExtraApproval, craftsmanUserId, $"Ek: {dto.Description}");
        await _db.SaveChangesAsync(ct);
        await _notifications.PushAsync(order.CustomerId, "Ek ücret onayı", $"{dto.Amount:N0} TL — {dto.Description}", null, ct);
    }

    public async Task ApproveExtraAsync(Guid customerId, Guid workOrderId, bool approve, CancellationToken ct = default)
    {
        var order = await LoadAsync(workOrderId, ct);
        if (order.CustomerId != customerId)
        {
            throw new UnauthorizedAccessException();
        }

        if (!approve)
        {
            order.ExtraAmount = 0;
            order.ExtraDescription = null;
        }
        else if (await _db.PaymentEscrows.AnyAsync(x => x.WorkOrderId == workOrderId, ct))
        {
            var profile = await _db.CraftsmanProfiles.AsNoTracking().FirstAsync(x => x.Id == order.CraftsmanProfileId, ct);
            var settings = await _db.PlatformSettings.AsNoTracking().FirstAsync(ct);
            var rate = profile.IsPro ? (double)settings.ProCommissionRate : (double)settings.DefaultCommissionRate;
            await _payments.HoldEscrowAsync(order.Id, order.TotalAmount, rate, ct);
        }

        Transition(order, WorkOrderStatus.OnSite, customerId, approve ? "Ek onaylandı" : "Ek reddedildi");
        await _db.SaveChangesAsync(ct);
    }

    public async Task ConfirmCompletionAsync(Guid customerId, Guid workOrderId, CancellationToken ct = default)
    {
        var order = await LoadAsync(workOrderId, ct);
        if (order.CustomerId != customerId)
        {
            throw new UnauthorizedAccessException();
        }

        Transition(order, WorkOrderStatus.Closed, customerId, "Müşteri onayladı");
        order.ClosedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _payments.ReleaseAsync(order.Id, ct);

        if (order.CraftsmanProfileId is Guid cid)
        {
            var profile = await _db.CraftsmanProfiles.FirstAsync(x => x.Id == cid, ct);
            profile.CompletedJobs++;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task OpenDisputeAsync(Guid userId, Guid workOrderId, string reason, CancellationToken ct = default)
    {
        var order = await LoadAsync(workOrderId, ct);
        var settings = await _db.PlatformSettings.FirstAsync(ct);
        Transition(order, WorkOrderStatus.Disputed, userId, reason);
        _db.Disputes.Add(new Dispute
        {
            WorkOrderId = workOrderId,
            OpenedByUserId = userId,
            Reason = reason,
            AutoEscalateAtUtc = DateTime.UtcNow.AddHours(settings.DisputeWindowHours)
        });
        await _db.SaveChangesAsync(ct);
        await _risk.BumpUserRiskAsync(userId, 5, ct);
    }

    public async Task CancelAsync(Guid userId, Guid workOrderId, CancellationToken ct = default)
    {
        var order = await LoadAsync(workOrderId, ct);
        WorkOrderStateMachine.EnsureCanTransition(order.Status, WorkOrderStatus.Cancelled);
        Transition(order, WorkOrderStatus.Cancelled, userId, "İptal");
        await _db.SaveChangesAsync(ct);
        var escrowHeld = await _db.PaymentEscrows.AnyAsync(
            x => x.WorkOrderId == workOrderId && x.Status == EscrowStatus.Held, ct);
        if (escrowHeld)
        {
            await _payments.RefundAsync(order.Id, null, ct);
        }
    }

    public async Task UpdateCraftsmanLocationAsync(Guid craftsmanUserId, Guid workOrderId, UpdateLocationDto dto, CancellationToken ct = default)
    {
        var profile = await RequireCraftsmanAsync(craftsmanUserId, ct);
        var order = await LoadAsync(workOrderId, ct);
        if (order.CraftsmanProfileId != profile.Id)
        {
            throw new UnauthorizedAccessException();
        }

        order.CraftsmanLatitude = dto.Latitude;
        order.CraftsmanLongitude = dto.Longitude;
        order.LastLocationAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<BidDto>> GetBidsAsync(Guid workOrderId, CancellationToken ct = default)
    {
        return await _db.Bids.AsNoTracking()
            .Where(x => x.WorkOrderId == workOrderId)
            .Include(x => x.CraftsmanProfile)
            .OrderBy(x => (double)x.Amount)
            .Select(x => new BidDto(
                x.Id,
                x.CraftsmanProfileId,
                x.CraftsmanProfile.DisplayName,
                x.Amount,
                x.Message,
                x.CraftsmanProfile.AverageRating,
                x.CraftsmanProfile.IsPro,
                x.CreatedAtUtc))
            .ToListAsync(ct);
    }

    public async Task<WorkOrderDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _db.WorkOrders.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.CraftsmanProfile)
            .Include(x => x.Media)
            .Include(x => x.StatusHistory)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("İş emri yok.");

        return Map(order);
    }

    public async Task<IReadOnlyList<WorkOrderDto>> ListForCustomerAsync(Guid customerId, CancellationToken ct = default)
    {
        var list = await _db.WorkOrders.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .Include(x => x.Category)
            .Include(x => x.CraftsmanProfile)
            .Include(x => x.Media)
            .Include(x => x.StatusHistory)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<WorkOrderDto>> ListOpenForCraftsmanAsync(Guid craftsmanUserId, CancellationToken ct = default)
    {
        var profile = await RequireCraftsmanAsync(craftsmanUserId, ct);
        var categoryIds = await _db.CraftsmanCategories
            .Where(x => x.CraftsmanProfileId == profile.Id)
            .Select(x => x.ServiceCategoryId)
            .ToListAsync(ct);

        var open = await _db.WorkOrders.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.CraftsmanProfile)
            .Include(x => x.Media)
            .Include(x => x.StatusHistory)
            .Where(x => x.CraftsmanProfileId == profile.Id
                        || ((x.Status == WorkOrderStatus.Matching || x.Status == WorkOrderStatus.CollectingBids)
                            && categoryIds.Contains(x.CategoryId)))
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(50)
            .ToListAsync(ct);

        return open.Select(Map).ToList();
    }

    private async Task<WorkOrder> LoadAsync(Guid id, CancellationToken ct)
    {
        // 1:1 Escrow/Chat/Review include etme — SQLite concurrency hatası
        return await _db.WorkOrders.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("İş emri yok.");
    }

    private async Task<CraftsmanProfile> RequireCraftsmanAsync(Guid userId, CancellationToken ct)
    {
        var profile = await _db.CraftsmanProfiles.Include(x => x.User).FirstOrDefaultAsync(x => x.UserId == userId, ct)
            ?? throw new InvalidOperationException("Usta profili yok.");
        if (profile.KycStatus != KycStatus.Approved)
        {
            throw new InvalidOperationException("KYC onaylı değil.");
        }

        if (profile.User.IsSuspended)
        {
            throw new InvalidOperationException("Hesap askıda.");
        }

        return profile;
    }

    private void Transition(WorkOrder order, WorkOrderStatus to, Guid? actorId, string? note)
    {
        var from = order.Status;
        if (from != to)
        {
            WorkOrderStateMachine.EnsureCanTransition(from, to);
        }

        order.Status = to;
        _db.WorkOrderStatusHistories.Add(new WorkOrderStatusHistory
        {
            WorkOrderId = order.Id,
            FromStatus = from,
            ToStatus = to,
            ActorUserId = actorId,
            Note = note,
            AtUtc = DateTime.UtcNow
        });
    }

    private async Task EnsureChatAsync(WorkOrder order, CancellationToken ct)
    {
        if (await _db.ChatThreads.AnyAsync(x => x.WorkOrderId == order.Id, ct))
        {
            return;
        }

        _db.ChatThreads.Add(new ChatThread
        {
            WorkOrderId = order.Id,
            Messages =
            {
                new ChatMessage
                {
                    SenderUserId = order.CustomerId,
                    Body = "Sohbet açıldı. Lütfen uygulama dışı ödeme yapmayın.",
                    IsSystem = true
                }
            }
        });
    }

    private static WorkOrderDto Map(WorkOrder order) => new(
        order.Id,
        order.PublicCode,
        order.Status,
        order.Urgency,
        order.Title,
        order.Description,
        order.Category?.NameTr ?? "",
        order.QuotedAmount,
        order.ExtraAmount,
        order.TotalAmount,
        order.CraftsmanProfileId,
        order.CraftsmanProfile?.DisplayName,
        order.CreatedAtUtc,
        order.Media.Select(m => m.Url).ToList(),
        order.StatusHistory.OrderBy(h => h.AtUtc).Select(h => new StatusHistoryDto(h.FromStatus, h.ToStatus, h.Note, h.AtUtc)).ToList());
}
