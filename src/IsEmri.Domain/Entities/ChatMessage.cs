namespace IsEmri.Domain.Entities;

public class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ChatThreadId { get; set; }
    public ChatThread ChatThread { get; set; } = null!;
    public Guid SenderUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
}
