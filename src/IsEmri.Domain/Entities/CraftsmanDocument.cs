namespace IsEmri.Domain.Entities;

public class CraftsmanDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public string DocumentType { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}
