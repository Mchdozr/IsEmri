namespace IsEmri.Domain.Entities;

public class Dispute
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public Guid OpenedByUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Open"; // Open | ResolvedCustomer | ResolvedCraftsman | Partial
    public decimal? RefundAmount { get; set; }
    public string? AdminNote { get; set; }
    public DateTime OpenedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime AutoEscalateAtUtc { get; set; }
}
