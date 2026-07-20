using System.Security.Claims;
using IsEmri.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IsEmri.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/craftsmen")]
public class CraftsmenController : ControllerBase
{
    private readonly CraftsmanService _craftsmen;
    private readonly PayoutService _payouts;

    public CraftsmenController(CraftsmanService craftsmen, PayoutService payouts)
    {
        _craftsmen = craftsmen;
        _payouts = payouts;
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public record KycRequest(string? TaxNumber, string? Iban, string? NationalIdMasked, List<Guid> CategoryIds);

    [HttpPost("kyc")]
    public async Task<IActionResult> Kyc(KycRequest req, CancellationToken ct)
    {
        await _craftsmen.SubmitKycAsync(UserId, req.TaxNumber, req.Iban, req.NationalIdMasked, req.CategoryIds, ct);
        return Ok();
    }

    [HttpPost("availability")]
    public async Task<IActionResult> Availability([FromQuery] bool available, [FromQuery] double? radiusKm, CancellationToken ct)
    {
        await _craftsmen.SetAvailabilityAsync(UserId, available, radiusKm, ct);
        return Ok();
    }

    [HttpPost("pro")]
    public async Task<IActionResult> Pro(CancellationToken ct)
    {
        await _craftsmen.ActivateProAsync(UserId, ct);
        return Ok();
    }

    [HttpGet("earnings")]
    public async Task<IActionResult> Earnings(CancellationToken ct) => Ok(await _payouts.EarningsAsync(UserId, ct));
}
