using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Services;

public class ReviewService
{
    private readonly IAppDbContext _db;

    public ReviewService(IAppDbContext db) => _db = db;

    public async Task<Review> CreateAsync(Guid customerId, Guid workOrderId, int rating, string? comment, CancellationToken ct = default)
    {
        if (rating is < 1 or > 5)
        {
            throw new InvalidOperationException("Puan 1-5 olmalı.");
        }

        var order = await _db.WorkOrders.FirstOrDefaultAsync(x => x.Id == workOrderId, ct)
            ?? throw new InvalidOperationException("İş emri yok.");
        if (order.CustomerId != customerId || order.Status != WorkOrderStatus.Closed || order.CraftsmanProfileId is null)
        {
            throw new InvalidOperationException("Yorum yapılamaz.");
        }

        if (await _db.Reviews.AnyAsync(x => x.WorkOrderId == workOrderId, ct))
        {
            throw new InvalidOperationException("Zaten yorumlandı.");
        }

        var review = new Review
        {
            WorkOrderId = workOrderId,
            CustomerId = customerId,
            CraftsmanProfileId = order.CraftsmanProfileId.Value,
            Rating = rating,
            Comment = comment
        };
        _db.Reviews.Add(review);

        var profile = await _db.CraftsmanProfiles.FirstAsync(x => x.Id == order.CraftsmanProfileId, ct);
        var ratings = await _db.Reviews.Where(x => x.CraftsmanProfileId == profile.Id).Select(x => x.Rating).ToListAsync(ct);
        ratings.Add(rating);
        profile.AverageRating = ratings.Average();
        await _db.SaveChangesAsync(ct);
        return review;
    }
}
