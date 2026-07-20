namespace IsEmri.Domain.Entities;

public class CraftsmanCategory
{
    public Guid CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public Guid ServiceCategoryId { get; set; }
    public ServiceCategory ServiceCategory { get; set; } = null!;
}
