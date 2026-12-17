using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Bootstrap;
using Shop.Domain.Modules.Bootstrap;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/settings")]
public class AdminSettingsController : ApiController
{
    private readonly ShopDbContext _context;
    private readonly IStoreSetupService _storeSetupService;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public AdminSettingsController(ShopDbContext context, IStoreSetupService storeSetupService)
    {
        _context = context;
        _storeSetupService = storeSetupService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<StoreSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var status = await _storeSetupService.GetSetupStatusAsync(cancellationToken);
        var s = status.Settings;

        var defaultWarehouse = await _context.Warehouses
            .AsNoTracking()
            .Where(w => w.IsActive)
            .OrderByDescending(w => w.IsDefault)
            .Select(w => w.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var primaryShipping = await _context.ShippingMethods
            .AsNoTracking()
            .Where(sm => sm.IsActive)
            .OrderBy(sm => sm.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var defaultTax = await _context.TaxRules
            .AsNoTracking()
            .Where(t => t.IsDefault)
            .FirstOrDefaultAsync(cancellationToken);

        var dto = new StoreSettingsDto(
            StoreName: s?.Identity?.StoreName ?? "فروشگاه آنلاین تخصصی",
            ContactEmail: s?.Identity?.ContactEmail ?? "support@shop.local",
            ContactPhone: s?.Identity?.ContactPhone ?? "021-88889999",
            Address: s?.Identity?.Address ?? "تهران، خیابان ولیعصر، برج فناوری، طبقه ۴",
            Currency: s?.Financial?.Currency ?? "TOMAN",
            DefaultWarehouse: s?.Inventory?.DefaultWarehouseName ?? defaultWarehouse ?? "انبار مرکزی تهران",
            TaxPercentage: s?.Financial?.VatRatePercentage ?? defaultTax?.RatePercentage ?? 9.0m,
            FreeShippingThreshold: s?.Shipping?.FreeShippingThreshold ?? primaryShipping?.FreeAboveSubtotal ?? 500000m,
            TopAnnouncementText: s?.Identity?.TopAnnouncementText ?? "تحویل اکسپرس سوپرمارکتی زیر ۲ ساعت | تضمین ۱۰۰٪ طراوت و کیفیت مواد غذایی",
            ProductDeliveryText: s?.Identity?.ProductDeliveryText ?? "ارسال اکسپرس زیر ۲ ساعت با حفظ کامل زنجیره سرمایش و تازگی کالا");

        return HandleResult(Result.Success(dto));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<StoreSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateSettings([FromBody] StoreSettingsDto request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        var status = await _storeSetupService.GetSetupStatusAsync(cancellationToken);
        var existing = status.Settings;

        // 1. Sync Identity (Step 1)
        var identityPayload = JsonSerializer.SerializeToElement(new StoreIdentityConfig(
            StoreName: request.StoreName,
            Description: existing?.Identity?.Description,
            LogoUrl: existing?.Identity?.LogoUrl,
            FaviconUrl: existing?.Identity?.FaviconUrl,
            ContactPhone: request.ContactPhone,
            ContactEmail: request.ContactEmail,
            Address: request.Address,
            Domain: existing?.Identity?.Domain,
            TopAnnouncementText: request.TopAnnouncementText,
            ProductDeliveryText: request.ProductDeliveryText));
        await _storeSetupService.SaveStepDataAsync(1, identityPayload, userId, cancellationToken);

        // 2. Sync Financial (Step 2)
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? "TOMAN" : request.Currency.Trim().ToUpperInvariant();
        if (currency != "TOMAN" && currency != "IRR") currency = "TOMAN";
        var financialPayload = JsonSerializer.SerializeToElement(new StoreFinancialConfig(
            Currency: currency,
            DisplayCurrencyUnit: currency == "IRR" ? "ریال" : "تومان",
            InternalCurrencyUnit: currency,
            CurrencyPrecision: 0,
            VatRatePercentage: request.TaxPercentage,
            PricesIncludeVat: existing?.Financial?.PricesIncludeVat ?? true));
        await _storeSetupService.SaveStepDataAsync(2, financialPayload, userId, cancellationToken);

        // 3. Sync Shipping FreeShippingThreshold if configured
        var bootstrap = await _context.StoreBootstrapStates
            .OrderByDescending(b => b.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (bootstrap is not null && !string.IsNullOrWhiteSpace(bootstrap.StoreSettingsJson))
        {
            var current = JsonSerializer.Deserialize<Shop.Application.Modules.Bootstrap.StoreSettingsDto>(bootstrap.StoreSettingsJson, JsonOptions);
            if (current?.Shipping is not null)
            {
                var shipPayload = JsonSerializer.SerializeToElement(current.Shipping with
                {
                    FreeShippingThreshold = request.FreeShippingThreshold
                });
                await _storeSetupService.SaveStepDataAsync(5, shipPayload, userId, cancellationToken);
            }
        }

        return await GetSettings(cancellationToken);
    }
}

public record StoreSettingsDto(
    string StoreName,
    string ContactEmail,
    string ContactPhone,
    string Address,
    string Currency,
    string DefaultWarehouse,
    decimal TaxPercentage,
    decimal FreeShippingThreshold,
    string? TopAnnouncementText = null,
    string? ProductDeliveryText = null);
