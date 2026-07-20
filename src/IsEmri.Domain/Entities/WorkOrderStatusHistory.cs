using IsEmri.Domain.Enums;

namespace IsEmri.Domain.Entities;

public class WorkOrderStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public WorkOrderStatus FromStatus { get; set; }
    public WorkOrderStatus ToStatus { get; set; }
    public string? Note { get; set; }
    public Guid? ActorUserId { get; set; }
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
}
