using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace IsEmri.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    public Task JoinWorkOrder(string workOrderId) => Groups.AddToGroupAsync(Context.ConnectionId, workOrderId);

    public Task LeaveWorkOrder(string workOrderId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, workOrderId);
}
