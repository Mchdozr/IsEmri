using IsEmri.Domain.Enums;

namespace IsEmri.Domain.Entities;

public class Address
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public AppUser? User { get; set; }
    public Guid? BusinessAccountId { get; set; }
    public BusinessAccount? BusinessAccount { get; set; }
    public string Title { get; set; } = string.Empty;
    public AddressType Type { get; set; } = AddressType.Home;
    public string Line1 { get; set; } = string.Empty;
    public string District { get; set; } = "Kadıköy";
    public string City { get; set; } = "İstanbul";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsDefault { get; set; }
}
