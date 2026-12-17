using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shop.Domain.Modules.Notifications;

namespace Shop.Infrastructure.Persistence;

public static class NotificationSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ShopDbContext>>();

        // 1. Seed SmsConfiguration if missing
        if (!await context.SmsConfigurations.AnyAsync())
        {
            var config = SmsConfiguration.CreateDefault();
            await context.SmsConfigurations.AddAsync(config);
            logger.LogInformation("Seeded default SMS Configuration.");
        }

        // 2. Seed Standard Notification Templates
        var standardTemplates = new[]
        {
            new
            {
                Type = "CustomerOtp",
                Subject = "کد تأیید ورود",
                Body = "کد تأیید شما در فروشگاه: {Code}\nاعتبار: ۲ دقیقه",
                Params = "Code",
                Desc = "کد تأیید ورود و ثبت‌نام با شماره موبایل"
            },
            new
            {
                Type = "OrderCreated",
                Subject = "ثبت سفارش جدید",
                Body = "مشتری گرامی، سفارش شما با شماره {OrderNumber} در سیستم ثبت گردید.",
                Params = "OrderNumber",
                Desc = "اطلاع‌رسانی ثبت اولیه سفارش"
            },
            new
            {
                Type = "PaymentSucceeded",
                Subject = "پرداخت موفق",
                Body = "پرداخت سفارش {OrderNumber} به مبلغ {Amount} ریال با موفقیت تأیید شد.",
                Params = "OrderNumber,Amount",
                Desc = "اطلاع‌رسانی پرداخت موفق سفارش"
            },
            new
            {
                Type = "PaymentFailed",
                Subject = "پرداخت ناموفق",
                Body = "تراکنش پرداخت سفارش {OrderNumber} ناموفق بود. لطفاً در صورت کسر وجه تا ۷۲ ساعت آینده بررسی نمایید.",
                Params = "OrderNumber",
                Desc = "اطلاع‌رسانی عدم موفقیت در پرداخت"
            },
            new
            {
                Type = "OrderPreparing",
                Subject = "آماده‌سازی سفارش",
                Body = "سفارش شما با شماره {OrderNumber} وارد مرحله بسته‌بندی و آماده‌سازی شد.",
                Params = "OrderNumber",
                Desc = "تغییر وضعیت به در حال آماده‌سازی"
            },
            new
            {
                Type = "OrderShipped",
                Subject = "ارسال سفارش",
                Body = "سفارش {OrderNumber} ارسال شد. کد پیگیری ارسال: {TrackingCode}",
                Params = "OrderNumber,TrackingCode",
                Desc = "ارسال سفارش و درج کد رهگیری"
            },
            new
            {
                Type = "OrderDelivered",
                Subject = "تحویل سفارش",
                Body = "سفارش {OrderNumber} به شما تحویل داده شد. از خرید شما سپاسگزاریم.",
                Params = "OrderNumber",
                Desc = "تحویل نهایی سفارش به مشتری"
            }
        };

        foreach (var t in standardTemplates)
        {
            var exists = await context.NotificationTemplates
                .AnyAsync(existing => existing.Type == t.Type && existing.Channel == NotificationChannel.Sms && existing.Language == "fa");

            if (!exists)
            {
                var template = NotificationTemplate.Create(
                    type: t.Type,
                    channel: NotificationChannel.Sms,
                    subjectTemplate: t.Subject,
                    bodyTemplate: t.Body,
                    language: "fa",
                    isActive: true,
                    provider: "SmsIr",
                    externalTemplateId: null, // Admin sets this from SMS.ir panel
                    description: t.Desc,
                    expectedParameters: t.Params,
                    sendType: "Verify");

                await context.NotificationTemplates.AddAsync(template);
                logger.LogInformation("Seeded standard notification template: {Type}", t.Type);
            }
        }

        await context.SaveChangesAsync();
    }
}
