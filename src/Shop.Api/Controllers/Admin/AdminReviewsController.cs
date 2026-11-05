using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,ContentManager")]
[Route("api/v1/admin/reviews")]
public class AdminReviewsController : ApiController
{
    private static readonly List<ReviewAdminDto> _reviews = new()
    {
        new(Guid.NewGuid(), "گوشی موبایل پرچمدار", "علی رضایی", 5, "کیفیت ساخت عالی و ارسال بسیار سریع بود. متشکرم.", "Approved", DateTime.UtcNow.AddDays(-2)),
        new(Guid.NewGuid(), "هدفون بی‌سیم نویز کنسلینگ", "مریم کاظمی", 4, "باتری فوق‌العاده قوی دارد ولی صدا در ولوم بالا کمی تیز است.", "Approved", DateTime.UtcNow.AddDays(-1)),
        new(Guid.NewGuid(), "ساعت هوشمند اسپورت", "حسین محمدی", 5, "دقیقاً مطابق توضیحات سایت بود، پیشنهاد می‌کنم.", "Pending", DateTime.UtcNow.AddHours(-4))
    };

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedList<ReviewAdminDto>>), StatusCodes.Status200OK)]
    public ActionResult GetReviews([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null)
    {
        var query = _reviews.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
        }

        var items = query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();
        var paged = new PagedList<ReviewAdminDto>(items, _reviews.Count, pageNumber, pageSize);
        return HandleResult(Result.Success(paged));
    }

    [HttpPut("{id:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<ReviewAdminDto>), StatusCodes.Status200OK)]
    public ActionResult UpdateStatus(Guid id, [FromBody] UpdateReviewStatusRequestDto request)
    {
        var review = _reviews.FirstOrDefault(r => r.Id == id);
        if (review == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Review.NotFound", "Review not found.")));
        }

        _reviews.Remove(review);
        var updated = review with { Status = request.Status };
        _reviews.Add(updated);

        return HandleResult(Result.Success(updated));
    }
}

public record ReviewAdminDto(
    Guid Id,
    string ProductName,
    string CustomerName,
    int Rating,
    string Comment,
    string Status,
    DateTime CreatedAtUtc);

public record UpdateReviewStatusRequestDto(string Status);
