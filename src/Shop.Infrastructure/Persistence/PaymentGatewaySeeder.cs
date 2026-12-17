using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shop.Domain.Modules.Payments;

namespace Shop.Infrastructure.Persistence;

public static class PaymentGatewaySeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(PaymentGatewaySeeder));

        try
        {
            var hasGateways = await context.PaymentGateways.AnyAsync();
            if (hasGateways)
            {
                return;
            }

            // 1. Zibal Gateway (First & Default gateway)
            var zibalGateway = PaymentGateway.Create(
                name: "zibal",
                displayName: "درگاه پرداخت زیبال",
                providerType: "Zibal",
                merchantId: "zibal", // Zibal sandbox test merchant
                description: "درگاه واسط پرداخت آنلاین زیبال با اتصال هوشمند به شاپرک و درگاه‌های شتابی",
                baseUrl: "https://gateway.zibal.ir",
                isSandbox: true,
                isActive: true,
                isDefault: true,
                displayOrder: 1);

            // 2. ZarinPal Gateway
            var zarinPalGateway = PaymentGateway.Create(
                name: "zarinpal",
                displayName: "درگاه پرداخت زرین‌پال",
                providerType: "ZarinPal",
                merchantId: "00000000-0000-0000-0000-000000000000",
                description: "درگاه پرداخت اینترنتی زرین‌پال متصل به تمامی کارت‌های عضو شتاب",
                baseUrl: "https://payment.zarinpal.com",
                isSandbox: true,
                isActive: true,
                isDefault: false,
                displayOrder: 2);

            // 3. Asan Pardakht (Example of User-added Iranian PSP)
            var asanPardakhtGateway = PaymentGateway.Create(
                name: "asanpardakht",
                displayName: "درگاه پرداخت آسان‌پرداخت (آپ)",
                providerType: "AsanPardakht",
                merchantId: "AP-MERCHANT-TEST",
                description: "درگاه پرداخت شرکت آسان‌پرداخت پرشین (شاپرک)",
                isSandbox: true,
                isActive: false,
                isDefault: false,
                displayOrder: 3);

            // 4. Sadad (Bank Melli PSP)
            var sadadGateway = PaymentGateway.Create(
                name: "sadad",
                displayName: "درگاه پرداخت سداد (بانک ملی)",
                providerType: "Sadad",
                merchantId: "SADAD-TERMINAL-TEST",
                description: "درگاه پرداخت الکترونیک سداد متعلق به بانک ملی ایران",
                isSandbox: true,
                isActive: false,
                isDefault: false,
                displayOrder: 4);

            context.PaymentGateways.AddRange(zibalGateway, zarinPalGateway, asanPardakhtGateway, sadadGateway);
            await context.SaveChangesAsync();
            logger.LogInformation("Payment gateways seeded successfully with Zibal as the first gateway.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error while seeding payment gateways.");
        }
    }
}
