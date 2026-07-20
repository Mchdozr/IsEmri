using System.Security.Claims;
using IsEmri.Api.Hubs;
using IsEmri.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace IsEmri.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly ChatService _chat;
    private readonly IHubContext<ChatHub> _hub;

    public ChatController(ChatService chat, IHubContext<ChatHub> hub)
    {
        _chat = chat;
        _hub = hub;
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("{workOrderId:guid}")]
    public async Task<IActionResult> Get(Guid workOrderId, CancellationToken ct)
    {
        var messages = await _chat.GetMessagesAsync(workOrderId, ct);
        return Ok(messages.Select(m => new { m.Id, m.SenderUserId, m.Body, m.SentAtUtc, m.IsSystem }));
    }

    [HttpPost("{workOrderId:guid}")]
    public async Task<IActionResult> Send(Guid workOrderId, [FromBody] string body, CancellationToken ct)
    {
        var msg = await _chat.SendAsync(UserId, workOrderId, body, ct);
        var dto = new { msg.Id, msg.SenderUserId, msg.Body, msg.SentAtUtc, msg.IsSystem };
        await _hub.Clients.Group(workOrderId.ToString()).SendAsync("message", dto, ct);
        return Ok(dto);
    }
}
