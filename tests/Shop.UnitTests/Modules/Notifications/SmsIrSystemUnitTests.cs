using FluentAssertions;
using Shop.Application.Modules.Notifications;
using Shop.Domain.Modules.Notifications;
using Xunit;

namespace Shop.UnitTests.Modules.Notifications;

public class SmsIrSystemUnitTests
{
    [Fact]
    public void SmsConfiguration_CreateDefault_ShouldHaveSensibleDefaults()
    {
        var config = SmsConfiguration.CreateDefault();

        config.ProviderName.Should().Be("SmsIr");
        config.IsEnabled.Should().BeFalse();
        config.BaseUrl.Should().Be("https://api.sms.ir/v1");
        config.TimeoutSeconds.Should().Be(15);
        config.IsSandbox.Should().BeFalse();
        config.DailyLimit.Should().Be(1000);
        config.OtpCooldownSeconds.Should().Be(120);
        config.ApiKey.Should().BeNull();
        config.GetMaskedApiKey().Should().BeNull();
    }

    [Fact]
    public void SmsConfiguration_UpdateSettings_ShouldClampAndMaskApiKey()
    {
        var config = SmsConfiguration.CreateDefault();

        config.UpdateSettings(
            providerName: "SmsIr",
            isEnabled: true,
            apiKey: "my-super-secret-api-key-12345",
            lineNumber: "30007732",
            baseUrl: "https://api.sms.ir/v1/",
            timeoutSeconds: 300, // should clamp to 120
            isSandbox: true,
            dailyLimit: 500,
            otpCooldownSeconds: 15, // should clamp to 30
            modifiedBy: "test-admin");

        config.IsEnabled.Should().BeTrue();
        config.BaseUrl.Should().Be("https://api.sms.ir/v1");
        config.TimeoutSeconds.Should().Be(120);
        config.OtpCooldownSeconds.Should().Be(30);
        config.DailyLimit.Should().Be(500);
        config.IsSandbox.Should().BeTrue();
        config.LastModifiedBy.Should().Be("test-admin");

        var masked = config.GetMaskedApiKey();
        masked.Should().NotBeNull();
        masked.Should().StartWith("my-s");
        masked.Should().EndWith("2345");
        masked.Should().Contain("••••••••");
        masked.Should().NotBe("my-super-secret-api-key-12345");
    }

    [Fact]
    public void NotificationTemplate_Render_ShouldReplaceTokensCorrectly()
    {
        var template = NotificationTemplate.Create(
            type: "OrderCreated",
            channel: NotificationChannel.Sms,
            subjectTemplate: "ثبت سفارش",
            bodyTemplate: "سفارش {OrderNumber} به نام {CustomerName} ثبت شد.",
            language: "fa",
            isActive: true,
            provider: "SmsIr",
            externalTemplateId: 54321,
            description: "قالب تست سفارش",
            expectedParameters: "OrderNumber,CustomerName",
            sendType: "Verify");

        var tokens = new Dictionary<string, string>
        {
            ["OrderNumber"] = "ORD-1001",
            ["CustomerName"] = "علی محمدی"
        };

        var (subject, body) = template.Render(tokens);

        subject.Should().Be("ثبت سفارش");
        body.Should().Be("سفارش ORD-1001 به نام علی محمدی ثبت شد.");
        template.ExternalTemplateId.Should().Be(54321);
        template.SendType.Should().Be("Verify");
    }

    [Fact]
    public void NotificationLog_LifecycleTransitions_ShouldWorkCorrectly()
    {
        var log = NotificationLog.Create(
            recipient: "09121112233",
            channel: NotificationChannel.Sms,
            notificationType: "OrderCreated",
            subject: "سفارش",
            content: "متن پیامک",
            isSuccess: false,
            errorMessage: null,
            status: NotificationStatus.Pending,
            orderId: Guid.NewGuid(),
            idempotencyKey: "OrderCreated_Test_1");

        log.Status.Should().Be(NotificationStatus.Pending);
        log.RetryCount.Should().Be(0);

        log.MarkAsProcessing();
        log.Status.Should().Be(NotificationStatus.Processing);

        log.IncrementRetry();
        log.RetryCount.Should().Be(1);

        log.MarkAsSubmitted(messageId: "SMSIR-998877", cost: 1.5m, provider: "SmsIr");
        log.Status.Should().Be(NotificationStatus.Submitted);
        log.IsSuccess.Should().BeTrue();
        log.MessageId.Should().Be("SMSIR-998877");
        log.Cost.Should().Be(1.5m);
        log.Provider.Should().Be("SmsIr");
        log.ErrorMessage.Should().BeNull();

        log.MarkAsDelivered();
        log.Status.Should().Be(NotificationStatus.Delivered);
    }
}
