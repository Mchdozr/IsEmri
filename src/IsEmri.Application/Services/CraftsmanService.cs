using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class CraftsmanService
{
    private readonly IAppDbContext _db;

    public CraftsmanService(IAppDbContext db) => _db = db;

    public async Task SubmitKycAsync(Guid userId, string? taxNumber, string? iban, string? nationalIdMasked, IEnumerable<Guid> categoryIds, CancellationToken ct = default)
    {
        var profile = await _db.CraftsmanProfiles.Include(x => x.Categories).FirstOrDefaultAsync(x => x.UserId == userId, ct)
            ?? throw new InvalidOperationException("Profil yok.");
        profile.TaxNumber = taxNumber;
        profile.Iban = iban;
        profile.NationalIdMasked = nationalIdMasked;
        profile.KycStatus = KycStatus.Pending;
        profile.Categories.Clear();
        foreach (var catId in categoryIds.Distinct())
        {
            profile.Categories.Add(new CraftsmanCategory { CraftsmanProfileId = profile.Id, ServiceCategoryId = catId });
        }

        _db.CraftsmanDocuments.Add(new CraftsmanDocument
        {
            CraftsmanProfileId = profile.Id,
            DocumentType = "identity",
            FileUrl = "/uploads/kyc-placeholder.pdf"
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetAvailabilityAsync(Guid userId, bool available, double? radiusKm, CancellationToken ct = default)
    {
        var profile = await _db.CraftsmanProfiles.FirstAsync(x => x.UserId == userId, ct);
        profile.IsAvailable = available;
        if (radiusKm is > 0)
        {
            profile.ServiceRadiusKm = radiusKm.Value;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task ActivateProAsync(Guid userId, CancellationToken ct = default)
    {
        var profile = await _db.CraftsmanProfiles.FirstAsync(x => x.UserId == userId, ct);
        var settings = await _db.PlatformSettings.FirstAsync(ct);
        profile.IsPro = true;
        profile.ProUntilUtc = DateTime.UtcNow.AddMonths(1);
        profile.CommissionRate = (double)settings.ProCommissionRate;
        _db.Subscriptions.Add(new Subscription
        {
            CraftsmanProfileId = profile.Id,
            PlanCode = "usta_pro",
            MonthlyPrice = settings.UstaProMonthlyPrice,
            EndsAtUtc = profile.ProUntilUtc.Value
        });
        await _db.SaveChangesAsync(ct);
    }
}
