using System.Security.Claims;
using IsEmri.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IsEmri.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly ReviewService _reviews;

    public ReviewsController(ReviewService reviews) => _reviews = reviews;

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public record CreateReviewRequest(Guid WorkOrderId, int Rating, string? Comment);

    [HttpPost]
    public async Task<IActionResult> Create(CreateReviewRequest req, CancellationToken ct)
    {
        var review = await _reviews.CreateAsync(UserId, req.WorkOrderId, req.Rating, req.Comment, ct);
        return Ok(new
        {
            review.Id,
            review.WorkOrderId,
            review.Rating,
            review.Comment,
            review.CreatedAtUtc
        });
    }
}
