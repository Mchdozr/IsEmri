using IsEmri.Domain.Enums;

namespace IsEmri.Domain.Entities;

public class WorkOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PublicCode { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public AppUser Customer { get; set; } = null!;
    public Guid? CraftsmanProfileId { get; set; }
    public CraftsmanProfile? CraftsmanProfile { get; set; }
    public Guid CategoryId { get; set; }
    public ServiceCategory Category { get; set; } = null!;
    public Guid AddressId { get; set; }
    public Address Address { get; set; } = null!;
    public JobUrgency Urgency { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Draft;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? PreferredStartUtc { get; set; }
    public DateTime? PreferredEndUtc { get; set; }
    public decimal QuotedAmount { get; set; }
    public decimal ExtraAmount { get; set; }
    public decimal TotalAmount => QuotedAmount + ExtraAmount;
    public string? ExtraDescription { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? AssignedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public DateTime? MatchingDeadlineUtc { get; set; }
    public double? CraftsmanLatitude { get; set; }
    public double? CraftsmanLongitude { get; set; }
    public DateTime? LastLocationAtUtc { get; set; }
    public ICollection<WorkOrderMedia> Media { get; set; } = new List<WorkOrderMedia>();
    public ICollection<WorkOrderStatusHistory> StatusHistory { get; set; } = new List<WorkOrderStatusHistory>();
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public PaymentEscrow? Escrow { get; set; }
    public ChatThread? ChatThread { get; set; }
    public Review? Review { get; set; }
    public Dispute? Dispute { get; set; }
}
