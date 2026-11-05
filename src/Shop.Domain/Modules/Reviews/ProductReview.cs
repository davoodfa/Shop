using Shop.Domain.Common;

namespace Shop.Domain.Modules.Reviews;

public enum ReviewStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public class ProductReview : Entity<Guid>, ISoftDeletable
{
    public Guid ProductId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public int Rating { get; private set; } // 1 - 5
    public string? Title { get; private set; }
    public string Comment { get; private set; } = string.Empty;
    public ReviewStatus Status { get; private set; } = ReviewStatus.Pending;
    public string? RejectionReason { get; private set; }
    public bool IsVerifiedPurchase { get; private set; }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? ModeratedAtUtc { get; private set; }
    public string? ModeratedBy { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private ProductReview() { }

    public static ProductReview Create(
        Guid productId,
        Guid customerId,
        string customerName,
        int rating,
        string? title,
        string comment,
        bool isVerifiedPurchase)
    {
        if (rating < 1 || rating > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new ArgumentException("Comment is required.", nameof(comment));
        }

        return new ProductReview
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            CustomerId = customerId,
            CustomerName = string.IsNullOrWhiteSpace(customerName) ? "کاربر ناشناس" : customerName.Trim(),
            Rating = rating,
            Title = title?.Trim(),
            Comment = comment.Trim(),
            Status = ReviewStatus.Pending,
            IsVerifiedPurchase = isVerifiedPurchase,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Approve(string? moderatedBy)
    {
        Status = ReviewStatus.Approved;
        RejectionReason = null;
        ModeratedAtUtc = DateTime.UtcNow;
        ModeratedBy = moderatedBy;
    }

    public void Reject(string reason, string? moderatedBy)
    {
        Status = ReviewStatus.Rejected;
        RejectionReason = string.IsNullOrWhiteSpace(reason) ? "عدم تطابق با قوانین ثبت نظر" : reason.Trim();
        ModeratedAtUtc = DateTime.UtcNow;
        ModeratedBy = moderatedBy;
    }
}
