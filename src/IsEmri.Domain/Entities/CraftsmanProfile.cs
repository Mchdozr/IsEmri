using IsEmri.Domain.Enums;

namespace IsEmri.Domain.Entities;

public class CraftsmanProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string DisplayName { get; set; } = string.Empty;
    public string? NationalIdMasked { get; set; }
    public string? TaxNumber { get; set; }
    public string? Iban { get; set; }
    public string? Bio { get; set; }
    public KycStatus KycStatus { get; set; } = KycStatus.Pending;
    public string? KycRejectReason { get; set; }
    public bool IsPro { get; set; }
    public DateTime? ProUntilUtc { get; set; }
    public double ServiceRadiusKm { get; set; } = 8;
    public double BaseLatitude { get; set; }
    public double BaseLongitude { get; set; }
    public string District { get; set; } = "Kadıköy";
    public string City { get; set; } = "İstanbul";
    public double AverageRating { get; set; }
    public int CompletedJobs { get; set; }
    public int NoShowCount { get; set; }
    public bool IsAvailable { get; set; } = true;
    public double CommissionRate { get; set; } = 0.15;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<CraftsmanCategory> Categories { get; set; } = new List<CraftsmanCategory>();
    public ICollection<CraftsmanDocument> Documents { get; set; } = new List<CraftsmanDocument>();
}
