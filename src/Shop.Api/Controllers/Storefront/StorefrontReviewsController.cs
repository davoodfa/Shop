using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Reviews;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Storefront;

[Route("api/v1/storefront/catalog/products/{productId:guid}/reviews")]
public class StorefrontReviewsController : ApiController
{
    private readonly ShopDbContext _context;

    public StorefrontReviewsController(ShopDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ProductReviewsSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetProductReviews(
        Guid productId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var approvedQuery = _context.ProductReviews
            .AsNoTracking()
            .Where(r => r.ProductId == productId && r.Status == ReviewStatus.Approved);

        var totalReviews = await approvedQuery.CountAsync(cancellationToken);
        var ratings = await approvedQuery.Select(r => r.Rating).ToListAsync(cancellationToken);

        var averageRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(), 1) : 0m;
        var star1 = ratings.Count(r => r == 1);
        var star2 = ratings.Count(r => r == 2);
        var star3 = ratings.Count(r => r == 3);
        var star4 = ratings.Count(r => r == 4);
        var star5 = ratings.Count(r => r == 5);

        var items = await approvedQuery
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ProductReviewItemDto(
                r.Id,
                r.CustomerName,
                r.Rating,
                r.Title,
                r.Comment,
                r.IsVerifiedPurchase,
                r.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedList = new PagedList<ProductReviewItemDto>(items, totalReviews, pageNumber, pageSize);
        var summary = new ProductReviewsSummaryDto(
            averageRating,
            totalReviews,
            star5,
            star4,
            star3,
            star2,
            star1,
            pagedList);

        return HandleResult(Result.Success(summary));
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProductReviewItemDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> SubmitReview(
        Guid productId,
        [FromBody] SubmitReviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userIdStr) || !Guid.TryParse(userIdStr, out var customerId))
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.InvalidUser", "User is not authorized.")));
        }

        // 1. Check product existence
        var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Product.NotFound", "Product not found.")));
        }

        // 2. Duplicate review prevention
        var hasExistingReview = await _context.ProductReviews
            .AnyAsync(r => r.ProductId == productId && r.CustomerId == customerId && r.Status != ReviewStatus.Rejected, cancellationToken);

        if (hasExistingReview)
        {
            return HandleResult(Result.Failure(Error.Conflict("Review.AlreadySubmitted", "شما قبلاً برای این محصول نظر ثبت کرده‌اید.")));
        }

        // 3. Verified Purchase detection
        var customerPaidOrderIds = await _context.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId &&
                       (o.Status == OrderStatus.Paid ||
                        o.Status == OrderStatus.Processing ||
                        o.Status == OrderStatus.Shipped ||
                        o.Status == OrderStatus.Delivered))
            .Select(o => o.Id)
            .ToListAsync(cancellationToken);

        var isVerified = await _context.OrderItems
            .AsNoTracking()
            .AnyAsync(i => i.ProductId == productId && customerPaidOrderIds.Contains(i.OrderId), cancellationToken);

        // Fetch customer name
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == customerId, cancellationToken);
        var customerName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : "کاربر خریدار";

        var review = ProductReview.Create(
            productId,
            customerId,
            customerName,
            request.Rating,
            request.Title,
            request.Comment,
            isVerified);

        await _context.ProductReviews.AddAsync(review, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new ProductReviewItemDto(
            review.Id,
            review.CustomerName,
            review.Rating,
            review.Title,
            review.Comment,
            review.IsVerifiedPurchase,
            review.CreatedAtUtc);

        return CreatedAtAction(nameof(GetProductReviews), new { productId }, new ApiResponse<ProductReviewItemDto>(true, dto));
    }
}

public record SubmitReviewRequestDto(
    int Rating,
    string? Title,
    string Comment);

public record ProductReviewItemDto(
    Guid Id,
    string CustomerName,
    int Rating,
    string? Title,
    string Comment,
    bool IsVerifiedPurchase,
    DateTime CreatedAtUtc);

public record ProductReviewsSummaryDto(
    decimal AverageRating,
    int TotalReviews,
    int FiveStarCount,
    int FourStarCount,
    int ThreeStarCount,
    int TwoStarCount,
    int OneStarCount,
    PagedList<ProductReviewItemDto> Reviews);
