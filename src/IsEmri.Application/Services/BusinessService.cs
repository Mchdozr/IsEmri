using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class BusinessService
{
    private readonly IAppDbContext _db;

    public BusinessService(IAppDbContext db) => _db = db;

    public async Task<BusinessAccount> CreateAsync(Guid ownerUserId, string tradeName, string? taxNumber, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstAsync(x => x.Id == ownerUserId, ct);
        var account = new BusinessAccount
        {
            TradeName = tradeName,
            TaxNumber = taxNumber
        };
        _db.BusinessAccounts.Add(account);
        user.BusinessAccountId = account.Id;
        user.Role = UserRole.Business;
        await _db.SaveChangesAsync(ct);
        return account;
    }

    public async Task AddLocationAsync(Guid businessId, Address address, CancellationToken ct = default)
    {
        address.BusinessAccountId = businessId;
        _db.Addresses.Add(address);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ActivateProAsync(Guid businessId, CancellationToken ct = default)
    {
        var account = await _db.BusinessAccounts.FirstAsync(x => x.Id == businessId, ct);
        var settings = await _db.PlatformSettings.FirstAsync(ct);
        account.IsPro = true;
        account.ProUntilUtc = DateTime.UtcNow.AddMonths(1);
        _db.Subscriptions.Add(new Subscription
        {
            BusinessAccountId = businessId,
            PlanCode = "business",
            MonthlyPrice = settings.BusinessMonthlyPrice,
            EndsAtUtc = account.ProUntilUtc.Value
        });
        await _db.SaveChangesAsync(ct);
    }
}
