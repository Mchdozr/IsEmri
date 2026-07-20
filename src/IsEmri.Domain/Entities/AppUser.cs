using IsEmri.Domain.Enums;

namespace IsEmri.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Phone { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public UserRole Role { get; set; } = UserRole.Customer;
    public bool MarketingConsent { get; set; }
    public bool KvkkAccepted { get; set; }
    public string? DeviceFingerprint { get; set; }
    public bool IsSuspended { get; set; }
    public double RiskScore { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? BusinessAccountId { get; set; }
    public BusinessAccount? BusinessAccount { get; set; }
    public CraftsmanProfile? CraftsmanProfile { get; set; }
    public ICollection<Address> Addresses { get; set; } = new List<Address>();
}
