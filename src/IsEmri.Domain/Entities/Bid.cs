namespace IsEmri.Domain.Entities;

public class Bid
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public Guid CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public decimal Amount { get; set; }
    public string? Message { get; set; }
    public bool IsSelected { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
