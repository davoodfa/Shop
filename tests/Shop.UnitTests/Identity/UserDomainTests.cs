using FluentAssertions;
using Shop.Domain.Modules.Identity;
using Xunit;

namespace Shop.UnitTests.Identity;

public class UserDomainTests
{
    [Fact]
    public void RecordFailedLogin_ShouldLockAccount_AfterThresholdReached()
    {
        var user = User.Create("test@example.com", "hash", "Test", "User");
        var now = DateTime.UtcNow;

        user.IsLockedOut(now).Should().BeFalse();
        user.AccessFailedCount.Should().Be(0);

        // 4 failed attempts
        for (int i = 0; i < 4; i++)
        {
            user.RecordFailedLogin(now, maxFailedAttempts: 5, lockoutMinutes: 15);
            user.IsLockedOut(now).Should().BeFalse();
        }

        // 5th failed attempt locks
        user.RecordFailedLogin(now, maxFailedAttempts: 5, lockoutMinutes: 15);
        user.IsLockedOut(now).Should().BeTrue();
        user.LockoutEndUtc.Should().Be(now.AddMinutes(15));

        // After 15 minutes, no longer locked
        user.IsLockedOut(now.AddMinutes(16)).Should().BeFalse();

        // Unlock resets lockout
        user.Unlock();
        user.IsLockedOut(now).Should().BeFalse();
        user.AccessFailedCount.Should().Be(0);
    }

    [Fact]
    public void ConfirmEmail_WithValidToken_ShouldSucceed()
    {
        var user = User.Create("test@example.com", "hash", "Test", "User");
        var now = DateTime.UtcNow;

        var token = user.GenerateEmailConfirmationToken(now, expiryHours: 24);
        user.EmailConfirmed.Should().BeFalse();

        var success = user.ConfirmEmail(token, now.AddHours(1));
        success.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();
        user.EmailConfirmationToken.Should().BeNull();
    }

    [Fact]
    public void ConfirmEmail_WithExpiredToken_ShouldFail()
    {
        var user = User.Create("test@example.com", "hash", "Test", "User");
        var now = DateTime.UtcNow;

        var token = user.GenerateEmailConfirmationToken(now, expiryHours: 24);

        var success = user.ConfirmEmail(token, now.AddHours(25));
        success.Should().BeFalse();
        user.EmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public void ResetPasswordWithToken_WithValidToken_ShouldChangePasswordAndRevokeTokens()
    {
        var user = User.Create("test@example.com", "old_hash", "Test", "User");
        var tokenRecord = user.AddRefreshToken("refresh_1", DateTime.UtcNow.AddDays(7));
        var now = DateTime.UtcNow;

        var resetToken = user.GeneratePasswordResetToken(now, expiryHours: 2);
        var oldSecurityStamp = user.SecurityStamp;

        var success = user.ResetPasswordWithToken(resetToken, "new_hash", now.AddMinutes(30));

        success.Should().BeTrue();
        user.PasswordHash.Should().Be("new_hash");
        user.SecurityStamp.Should().NotBe(oldSecurityStamp);
        user.PasswordResetToken.Should().BeNull();
        tokenRecord.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public void ResetPasswordWithToken_WithInvalidToken_ShouldFail()
    {
        var user = User.Create("test@example.com", "old_hash", "Test", "User");
        var now = DateTime.UtcNow;

        user.GeneratePasswordResetToken(now, expiryHours: 2);

        var success = user.ResetPasswordWithToken("wrong_token", "new_hash", now.AddMinutes(30));

        success.Should().BeFalse();
        user.PasswordHash.Should().Be("old_hash");
    }
}
