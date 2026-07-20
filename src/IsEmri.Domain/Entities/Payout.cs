namespace IsEmri.Domain.Entities;

public class Payout
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Pending"; // Pending | Paid | Failed
    public DateTime PeriodStartUtc { get; set; }
    public DateTime PeriodEndUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAtUtc { get; set; }
}
