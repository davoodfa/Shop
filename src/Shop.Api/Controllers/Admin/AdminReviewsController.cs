using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Domain.Modules.Reviews;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,ContentManager")]
[Route("api/v1/admin/reviews")]
public class AdminReviewsController : ApiController
{
    private readonly ShopDbContext _context;

    public AdminReviewsController(ShopDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedList<ReviewAdminDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetReviews(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] Guid? productId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ProductReviews.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReviewStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        if (productId.HasValue)
        {
            query = query.Where(r => r.ProductId == productId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Fetch product names in dictionary for efficiency
        var reviewsList = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var productIds = reviewsList.Select(r => r.ProductId).Distinct().ToList();
        var productNames = await _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var items = reviewsList.Select(r => new ReviewAdminDto(
            r.Id,
            r.ProductId,
            productNames.TryGetValue(r.ProductId, out var name) ? name : "محصول نامشخص",
            r.CustomerName,
            r.Rating,
            r.Title,
            r.Comment,
            r.Status.ToString(),
            r.RejectionReason,
            r.IsVerifiedPurchase,
            r.ModeratedBy,
            r.CreatedAtUtc)).ToList();

        var paged = new PagedList<ReviewAdminDto>(items, totalCount, pageNumber, pageSize);
        return HandleResult(Result.Success(paged));
    }

    [HttpPut("{id:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<ReviewAdminDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateReviewStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var review = await _context.ProductReviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Review.NotFound", "Review not found.")));
        }

        var adminUser = User.Identity?.Name ?? "Admin";

        if (request.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
        {
            review.Approve(adminUser);
        }
        else if (request.Status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
        {
            review.Reject(request.RejectionReason ?? "عدم تطابق با قوانین", adminUser);
        }

        await _context.SaveChangesAsync(cancellationToken);

        var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == review.ProductId, cancellationToken);

        var dto = new ReviewAdminDto(
            review.Id,
            review.ProductId,
            product?.Name ?? "محصول نامشخص",
            review.CustomerName,
            review.Rating,
            review.Title,
            review.Comment,
            review.Status.ToString(),
            review.RejectionReason,
            review.IsVerifiedPurchase,
            review.ModeratedBy,
            review.CreatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteReview(Guid id, CancellationToken cancellationToken = default)
    {
        var review = await _context.ProductReviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Review.NotFound", "Review not found.")));
        }

        review.IsDeleted = true;
        review.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }
}

public record ReviewAdminDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string CustomerName,
    int Rating,
    string? Title,
    string Comment,
    string Status,
    string? RejectionReason,
    bool IsVerifiedPurchase,
    string? ModeratedBy,
    DateTime CreatedAtUtc);

public record UpdateReviewStatusRequestDto(
    string Status,
    string? RejectionReason = null);
