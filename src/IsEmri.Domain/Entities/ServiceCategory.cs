namespace IsEmri.Domain.Entities;

public class ServiceCategory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string NameTr { get; set; } = string.Empty;
    public string? DescriptionTr { get; set; }
    public decimal? SuggestedMinPrice { get; set; }
    public decimal? SuggestedMaxPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}
