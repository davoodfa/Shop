using Shop.Domain.Common;

namespace Shop.Domain.Modules.Identity;

public class OtpVerification : Entity<Guid>
{
    public string PhoneNumber { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public bool IsUsed { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    private OtpVerification() { }

    public OtpVerification(Guid id, string phoneNumber, string code, DateTime expiresAtUtc) : base(id)
    {
        PhoneNumber = phoneNumber.Trim();
        Code = code.Trim();
        ExpiresAtUtc = expiresAtUtc;
        IsUsed = false;
        AttemptCount = 0;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public bool IsExpired(DateTime now) => now >= ExpiresAtUtc;

    public void MarkAsUsed()
    {
        IsUsed = true;
    }

    public void IncrementAttempt()
    {
        AttemptCount++;
    }
}
