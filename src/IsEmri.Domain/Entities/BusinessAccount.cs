namespace IsEmri.Domain.Entities;

public class BusinessAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TradeName { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public string? InvoiceEmail { get; set; }
    public bool IsPro { get; set; }
    public DateTime? ProUntilUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<AppUser> Members { get; set; } = new List<AppUser>();
    public ICollection<Address> Locations { get; set; } = new List<Address>();
}
