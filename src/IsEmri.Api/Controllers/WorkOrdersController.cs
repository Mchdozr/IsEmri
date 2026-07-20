using System.Security.Claims;
using IsEmri.Application.Dtos;
using IsEmri.Application.Services;
using IsEmri.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IsEmri.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/work-orders")]
public class WorkOrdersController : ControllerBase
{
    private readonly WorkOrderService _orders;

    public WorkOrdersController(WorkOrderService orders) => _orders = orders;

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public Task<WorkOrderDto> Create(CreateWorkOrderDto dto, CancellationToken ct) => _orders.CreateAsync(UserId, dto, ct);

    [HttpPost("{id:guid}/publish")]
    public Task<WorkOrderDto> Publish(Guid id, CancellationToken ct) => _orders.PublishAsync(UserId, id, ct);

    [HttpGet("mine")]
    public Task<IReadOnlyList<WorkOrderDto>> Mine(CancellationToken ct) => _orders.ListForCustomerAsync(UserId, ct);

    [HttpGet("open")]
    public Task<IReadOnlyList<WorkOrderDto>> Open(CancellationToken ct) => _orders.ListOpenForCraftsmanAsync(UserId, ct);

    [HttpGet("{id:guid}")]
    public Task<WorkOrderDto> Get(Guid id, CancellationToken ct) => _orders.GetAsync(id, ct);

    [HttpGet("{id:guid}/bids")]
    public Task<IReadOnlyList<BidDto>> Bids(Guid id, CancellationToken ct) => _orders.GetBidsAsync(id, ct);

    [HttpPost("{id:guid}/bids")]
    public async Task<IActionResult> PlaceBid(Guid id, PlaceBidDto dto, CancellationToken ct)
    {
        await _orders.PlaceBidAsync(UserId, id, dto, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/bids/{bidId:guid}/select")]
    public async Task<IActionResult> SelectBid(Guid id, Guid bidId, CancellationToken ct)
    {
        await _orders.SelectBidAsync(UserId, id, bidId, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/accept")]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
    {
        await _orders.AcceptEmergencyAsync(UserId, id, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/status/{status}")]
    public async Task<IActionResult> Status(Guid id, WorkOrderStatus status, CancellationToken ct)
    {
        await _orders.UpdateStatusAsync(UserId, id, status, null, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/extra")]
    public async Task<IActionResult> Extra(Guid id, ExtraChargeDto dto, CancellationToken ct)
    {
        await _orders.RequestExtraAsync(UserId, id, dto, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/extra/approve")]
    public async Task<IActionResult> ApproveExtra(Guid id, [FromQuery] bool approve, CancellationToken ct)
    {
        await _orders.ApproveExtraAsync(UserId, id, approve, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        await _orders.ConfirmCompletionAsync(UserId, id, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/dispute")]
    public async Task<IActionResult> Dispute(Guid id, [FromBody] string reason, CancellationToken ct)
    {
        await _orders.OpenDisputeAsync(UserId, id, reason, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _orders.CancelAsync(UserId, id, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/location")]
    public async Task<IActionResult> Location(Guid id, UpdateLocationDto dto, CancellationToken ct)
    {
        await _orders.UpdateCraftsmanLocationAsync(UserId, id, dto, ct);
        return Ok();
    }
}
