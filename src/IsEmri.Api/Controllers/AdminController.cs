using IsEmri.Application.Abstractions;
using IsEmri.Application.Dtos;
using IsEmri.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly AdminService _admin;
    private readonly PayoutService _payouts;
    private readonly IAppDbContext _db;

    public AdminController(AdminService admin, PayoutService payouts, IAppDbContext db)
    {
        _admin = admin;
        _payouts = payouts;
        _db = db;
    }

    [HttpGet("kpis")]
    public Task<KpiDto> Kpis(CancellationToken ct) => _admin.GetKpisAsync(ct);

    [HttpGet("kyc")]
    public Task<IReadOnlyList<KycQueueItemDto>> Kyc(CancellationToken ct) => _admin.PendingKycAsync(ct);

    [HttpPost("kyc/{id:guid}")]
    public async Task<IActionResult> KycDecide(Guid id, [FromQuery] bool approve, [FromQuery] string? reason, CancellationToken ct)
    {
        await _admin.ApproveKycAsync(id, approve, reason, ct);
        return Ok();
    }

    [HttpGet("disputes")]
    public async Task<IActionResult> Disputes(CancellationToken ct)
        => Ok(await _db.Disputes.AsNoTracking()
            .OrderByDescending(x => x.OpenedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.WorkOrderId,
                WorkOrderCode = x.WorkOrder.PublicCode,
                x.OpenedByUserId,
                x.Reason,
                x.Status,
                x.RefundAmount,
                x.AdminNote,
                x.OpenedAtUtc,
                x.ResolvedAtUtc,
                x.AutoEscalateAtUtc
            })
            .ToListAsync(ct));

    [HttpPost("disputes/{id:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid id, ResolveDisputeDto dto, CancellationToken ct)
    {
        await _admin.ResolveDisputeAsync(id, dto, ct);
        return Ok();
    }

    [HttpPost("disputes/auto-escalate")]
    public async Task<IActionResult> AutoEscalate(CancellationToken ct)
    {
        await _admin.AutoEscalateDisputesAsync(ct);
        return Ok();
    }

    [HttpPost("commission")]
    public async Task<IActionResult> Commission(UpdateCommissionDto dto, CancellationToken ct)
    {
        await _admin.UpdateCommissionAsync(dto, ct);
        return Ok();
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct)
        => Ok(await _db.ServiceCategories.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(ct));

    [HttpPost("users/{id:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid id, [FromQuery] bool suspend, CancellationToken ct)
    {
        await _admin.SuspendUserAsync(id, suspend, ct);
        return Ok();
    }

    [HttpGet("risk")]
    public async Task<IActionResult> Risk(CancellationToken ct) => Ok(await _admin.SuspiciousAsync(ct));

    [HttpPost("payouts/run")]
    public async Task<IActionResult> RunPayouts(CancellationToken ct) => Ok(await _payouts.RunWeeklyPayoutsAsync(ct));

    [HttpGet("work-orders")]
    public async Task<IActionResult> WorkOrders(CancellationToken ct)
        => Ok(await _db.WorkOrders.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct));

    [HttpGet("settings")]
    public async Task<IActionResult> Settings(CancellationToken ct) => Ok(await _db.PlatformSettings.FirstAsync(ct));
}
