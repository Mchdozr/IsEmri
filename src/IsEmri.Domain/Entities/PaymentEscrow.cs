using IsEmri.Domain.Enums;

namespace IsEmri.Domain.Entities;

public class PaymentEscrow
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public decimal Amount { get; set; }
    public decimal PlatformFee { get; set; }
    public decimal CraftsmanNet { get; set; }
    public EscrowStatus Status { get; set; } = EscrowStatus.None;
    public string? ProviderRef { get; set; }
    public DateTime? HeldAtUtc { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }
}
