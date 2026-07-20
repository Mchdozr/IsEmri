namespace IsEmri.Domain.Entities;

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? CraftsmanProfileId { get; set; }
    public Guid? BusinessAccountId { get; set; }
    public string PlanCode { get; set; } = string.Empty; // usta_pro | business
    public decimal MonthlyPrice { get; set; }
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}
