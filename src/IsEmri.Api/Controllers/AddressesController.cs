using System.Security.Claims;
using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/addresses")]
public class AddressesController : ControllerBase
{
    private readonly IAppDbContext _db;

    public AddressesController(IAppDbContext db) => _db = db;

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
        => Ok(await _db.Addresses.AsNoTracking().Where(x => x.UserId == UserId).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Address address, CancellationToken ct)
    {
        address.Id = Guid.NewGuid();
        address.UserId = UserId;
        if (address.Type == default)
        {
            address.Type = AddressType.Home;
        }

        _db.Addresses.Add(address);
        await _db.SaveChangesAsync(ct);
        return Ok(address);
    }
}
