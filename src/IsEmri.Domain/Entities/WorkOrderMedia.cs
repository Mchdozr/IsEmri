namespace IsEmri.Domain.Entities;

public class WorkOrderMedia
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public string Url { get; set; } = string.Empty;
    public string Kind { get; set; } = "before"; // before | after | extra
    public DateTime CapturedAtUtc { get; set; } = DateTime.UtcNow;
}
