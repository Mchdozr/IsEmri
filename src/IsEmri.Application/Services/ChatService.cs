using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class ChatService
{
    private readonly IAppDbContext _db;
    private readonly NotificationService _notifications;

    public ChatService(IAppDbContext db, NotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid workOrderId, CancellationToken ct = default)
    {
        var thread = await _db.ChatThreads.Include(x => x.Messages)
            .FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId, ct)
            ?? throw new InvalidOperationException("Sohbet yok.");
        return thread.Messages.OrderBy(x => x.SentAtUtc).ToList();
    }

    public async Task<ChatMessage> SendAsync(Guid senderId, Guid workOrderId, string body, CancellationToken ct = default)
    {
        if (ContainsOffPlatformPaymentHint(body))
        {
            body = "[Uyarı filtrelendi] " + body + " — Lütfen uygulama içi escrow kullanın.";
        }

        var thread = await _db.ChatThreads.Include(x => x.WorkOrder)
            .FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId, ct)
            ?? throw new InvalidOperationException("Sohbet yok.");

        var msg = new ChatMessage
        {
            ChatThreadId = thread.Id,
            SenderUserId = senderId,
            Body = body
        };
        _db.ChatMessages.Add(msg);
        await _db.SaveChangesAsync(ct);

        var other = thread.WorkOrder.CustomerId == senderId
            ? thread.WorkOrder.CraftsmanProfileId
            : thread.WorkOrder.CustomerId;
        if (other is Guid craftsmanProfileId && thread.WorkOrder.CustomerId == senderId)
        {
            var profile = await _db.CraftsmanProfiles.FirstAsync(x => x.Id == craftsmanProfileId, ct);
            await _notifications.PushAsync(profile.UserId, "Yeni mesaj", body, null, ct);
        }
        else
        {
            await _notifications.PushAsync(thread.WorkOrder.CustomerId, "Yeni mesaj", body, null, ct);
        }

        return msg;
    }

    private static bool ContainsOffPlatformPaymentHint(string body)
    {
        var lower = body.ToLowerInvariant();
        return lower.Contains("iban") || lower.Contains("eldene") || lower.Contains("nakit ver") || lower.Contains("havale");
    }
}
