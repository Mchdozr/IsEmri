using System.Security.Claims;
using IsEmri.Application.Services;
using IsEmri.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IsEmri.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/business")]
public class BusinessController : ControllerBase
{
    private readonly BusinessService _business;

    public BusinessController(BusinessService business) => _business = business;

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public record CreateBusinessRequest(string TradeName, string? TaxNumber);

    [HttpPost]
    public Task<BusinessAccount> Create(CreateBusinessRequest req, CancellationToken ct)
        => _business.CreateAsync(UserId, req.TradeName, req.TaxNumber, ct);

    [HttpPost("{id:guid}/locations")]
    public async Task<IActionResult> AddLocation(Guid id, Address address, CancellationToken ct)
    {
        await _business.AddLocationAsync(id, address, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/pro")]
    public async Task<IActionResult> Pro(Guid id, CancellationToken ct)
    {
        await _business.ActivateProAsync(id, ct);
        return Ok();
    }
}
