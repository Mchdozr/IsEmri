using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class PaymentService
{
    private readonly IAppDbContext _db;

    public PaymentService(IAppDbContext db) => _db = db;

    public async Task<PaymentEscrow> HoldEscrowAsync(Guid workOrderId, decimal amount, double commissionRate, CancellationToken ct = default)
    {
        if (!await _db.WorkOrders.AnyAsync(x => x.Id == workOrderId, ct))
        {
            throw new InvalidOperationException("İş emri yok.");
        }

        var fee = Math.Round(amount * (decimal)commissionRate, 2);
        var net = amount - fee;
        var escrow = await _db.PaymentEscrows.FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId, ct);
        if (escrow is null)
        {
            escrow = new PaymentEscrow { WorkOrderId = workOrderId };
            _db.PaymentEscrows.Add(escrow);
        }

        escrow.Amount = amount;
        escrow.PlatformFee = fee;
        escrow.CraftsmanNet = net;
        escrow.Status = EscrowStatus.Held;
        escrow.HeldAtUtc = DateTime.UtcNow;
        escrow.ProviderRef = $"sandbox-{Guid.NewGuid():N}"[..20];
        await _db.SaveChangesAsync(ct);
        return escrow;
    }

    public async Task ReleaseAsync(Guid workOrderId, CancellationToken ct = default)
    {
        var escrow = await _db.PaymentEscrows.FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId, ct)
            ?? throw new InvalidOperationException("Escrow yok.");
        escrow.Status = EscrowStatus.Released;
        escrow.ReleasedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RefundAsync(Guid workOrderId, decimal? partialAmount, CancellationToken ct = default)
    {
        var escrow = await _db.PaymentEscrows.FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId, ct)
            ?? throw new InvalidOperationException("Escrow yok.");
        if (partialAmount is > 0 && partialAmount.Value < escrow.Amount)
        {
            escrow.Status = EscrowStatus.PartiallyRefunded;
            escrow.CraftsmanNet = Math.Max(0, escrow.Amount - partialAmount.Value - escrow.PlatformFee);
        }
        else
        {
            escrow.Status = EscrowStatus.Refunded;
            escrow.CraftsmanNet = 0;
        }

        await _db.SaveChangesAsync(ct);
    }
}
