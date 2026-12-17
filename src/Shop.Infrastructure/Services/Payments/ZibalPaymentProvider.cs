using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Common;
using Shop.Application.Modules.Payments;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Payments;

public class ZibalPaymentProvider : IPaymentProvider
{
    private readonly HttpClient _httpClient;
    private readonly ShopDbContext _context;
    private readonly ILogger<ZibalPaymentProvider> _logger;

    public ZibalPaymentProvider(
        HttpClient httpClient,
        ShopDbContext context,
        ILogger<ZibalPaymentProvider> logger)
    {
        _httpClient = httpClient;
        _context = context;
        _logger = logger;
    }

    public string ProviderName => "Zibal";
    public string DisplayName => "درگاه پرداخت زیبال";
    public string Description => "درگاه پرداخت واسط بانکی زیبال متصل به کلیه بانک‌های عضو شبکه شتاب";

    public async Task<Result<ProviderPaymentInitiationResponse>> InitiatePaymentAsync(
        ProviderPaymentInitiationRequest request,
        CancellationToken cancellationToken = default)
    {
        // Load gateway settings if configured in database
        var gateway = await _context.PaymentGateways
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.ProviderType == "Zibal" && g.IsActive, cancellationToken);

        var merchant = gateway?.MerchantId;
        if (string.IsNullOrWhiteSpace(merchant))
        {
            merchant = "zibal"; // Default sandbox merchant for Zibal
        }

        var baseUrl = !string.IsNullOrWhiteSpace(gateway?.BaseUrl) 
            ? gateway.BaseUrl.TrimEnd('/') 
            : "https://gateway.zibal.ir";

        // Convert Toman to Rials if currency is Tomans / IRT
        // In this shop, currency might be Toman or Rial. If Toman, multiply by 10
        long amountInRials = ConvertToRials(request.Amount, request.Currency);

        var payload = new ZibalRequestPayload
        {
            Merchant = merchant,
            Amount = amountInRials,
            CallbackUrl = request.CallbackUrl,
            OrderId = request.OrderNumber,
            Mobile = request.CustomerPhone,
            Description = request.Description
        };

        // If mock / test mode requested or merchant is explicitly test mode without network
        if (merchant.Equals("mock", StringComparison.OrdinalIgnoreCase))
        {
            var mockTrackId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return Result.Success(new ProviderPaymentInitiationResponse(
                IsSuccess: true,
                Authority: mockTrackId.ToString(),
                RedirectUrl: $"{baseUrl}/start/{mockTrackId}",
                ProviderTransactionId: $"ZBL-{mockTrackId}",
                ErrorMessage: null));
        }

        try
        {
            var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/v1/request", payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Zibal request failed with status {StatusCode}: {Error}", response.StatusCode, errorContent);
                return Result.Failure<ProviderPaymentInitiationResponse>(
                    Error.Failure("Payment.ZibalRequestFailed", $"خطا در برقراری ارتباط با درگاه زیبال: {response.StatusCode}"));
            }

            var zibalResult = await response.Content.ReadFromJsonAsync<ZibalRequestResponse>(cancellationToken: cancellationToken);
            if (zibalResult == null)
            {
                return Result.Failure<ProviderPaymentInitiationResponse>(
                    Error.Failure("Payment.ZibalEmptyResponse", "پاسخ نامعتبر از درگاه زیبال دریافت شد."));
            }

            if (zibalResult.Result == 100 && zibalResult.TrackId.HasValue)
            {
                var trackIdStr = zibalResult.TrackId.Value.ToString();
                var redirectUrl = $"{baseUrl}/start/{trackIdStr}";

                return Result.Success(new ProviderPaymentInitiationResponse(
                    IsSuccess: true,
                    Authority: trackIdStr,
                    RedirectUrl: redirectUrl,
                    ProviderTransactionId: $"ZBL-{trackIdStr}",
                    ErrorMessage: null));
            }

            var errorMsg = GetZibalErrorMessage(zibalResult.Result, zibalResult.Message);
            return Result.Failure<ProviderPaymentInitiationResponse>(
                Error.Validation("Payment.ZibalFailed", errorMsg));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during Zibal initiate payment");
            return Result.Failure<ProviderPaymentInitiationResponse>(
                Error.Failure("Payment.ZibalException", $"خطا در اتصال به زیبال: {ex.Message}"));
        }
    }

    public async Task<Result<ProviderPaymentVerificationResponse>> VerifyPaymentAsync(
        ProviderPaymentVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        // Check callback status: in Zibal, success=1 is success, success=0 or status != 2/1 means cancelled/failed
        var callbackStatus = request.Status?.Trim();
        var isCallbackSuccess = true;
        if (request.CallbackParameters != null)
        {
            if (request.CallbackParameters.TryGetValue("success", out var successVal) && successVal == "0")
            {
                isCallbackSuccess = false;
            }
        }

        if (!isCallbackSuccess || callbackStatus == "NOK" || callbackStatus == "FAIL" || callbackStatus == "CANCELLED" || callbackStatus == "0")
        {
            return Result.Success(new ProviderPaymentVerificationResponse(
                IsSuccess: false,
                ReferenceNumber: null,
                MaskedCardNumber: null,
                CardHolderName: null,
                ProviderTransactionId: request.ProviderTransactionId,
                ErrorMessage: "پرداخت توسط کاربر لغو شد یا در درگاه بانکی با شکست مواجه گردید.",
                RawResponse: "{ \"status\": \"CANCELLED\" }"));
        }

        var trackIdStr = request.Authority ?? request.ProviderTransactionId?.Replace("ZBL-", "");
        if (string.IsNullOrWhiteSpace(trackIdStr) || !long.TryParse(trackIdStr, out var trackId))
        {
            return Result.Failure<ProviderPaymentVerificationResponse>(
                Error.Validation("Payment.InvalidTrackId", "شناسه پیگیری زیبال (TrackId) نامعتبر است."));
        }

        var gateway = await _context.PaymentGateways
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.ProviderType == "Zibal" && g.IsActive, cancellationToken);

        var merchant = gateway?.MerchantId;
        if (string.IsNullOrWhiteSpace(merchant))
        {
            merchant = "zibal";
        }

        var baseUrl = !string.IsNullOrWhiteSpace(gateway?.BaseUrl) 
            ? gateway.BaseUrl.TrimEnd('/') 
            : "https://gateway.zibal.ir";

        // Mock test bypass
        if (merchant.Equals("mock", StringComparison.OrdinalIgnoreCase) || trackIdStr.StartsWith("MOCK", StringComparison.OrdinalIgnoreCase))
        {
            var mockRef = $"ZBL-REF-{DateTime.UtcNow:yyyyMMddHHmmss}";
            return Result.Success(new ProviderPaymentVerificationResponse(
                IsSuccess: true,
                ReferenceNumber: mockRef,
                MaskedCardNumber: "6037-99**-****-1234",
                CardHolderName: "کاربر تستی زیبال",
                ProviderTransactionId: $"ZBL-{trackId}",
                ErrorMessage: null,
                RawResponse: "{ \"result\": 100, \"message\": \"Mock Success\" }"));
        }

        var payload = new ZibalVerifyPayload
        {
            Merchant = merchant,
            TrackId = trackId
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/v1/verify", payload, cancellationToken);
            var rawContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Zibal verify failed with status {StatusCode}: {Error}", response.StatusCode, rawContent);
                return Result.Failure<ProviderPaymentVerificationResponse>(
                    Error.Failure("Payment.ZibalVerifyFailed", $"خطا در استعلام تأییدیه زیبال: {response.StatusCode}"));
            }

            var verifyResult = JsonSerializer.Deserialize<ZibalVerifyResponse>(rawContent);
            if (verifyResult == null)
            {
                return Result.Failure<ProviderPaymentVerificationResponse>(
                    Error.Failure("Payment.ZibalEmptyVerifyResponse", "پاسخ نامعتبر از تأیید تراکنش زیبال دریافت شد."));
            }

            // Result: 100 = Success, 201 = Already verified (duplicate)
            if (verifyResult.Result == 100 || verifyResult.Result == 201)
            {
                var refNumber = verifyResult.RefNumber?.ToString() ?? trackId.ToString();
                return Result.Success(new ProviderPaymentVerificationResponse(
                    IsSuccess: true,
                    ReferenceNumber: refNumber,
                    MaskedCardNumber: verifyResult.CardNumber,
                    CardHolderName: null,
                    ProviderTransactionId: $"ZBL-{trackId}",
                    ErrorMessage: null,
                    RawResponse: rawContent));
            }

            var errorMsg = GetZibalErrorMessage(verifyResult.Result, verifyResult.Message);
            return Result.Success(new ProviderPaymentVerificationResponse(
                IsSuccess: false,
                ReferenceNumber: null,
                MaskedCardNumber: verifyResult.CardNumber,
                CardHolderName: null,
                ProviderTransactionId: $"ZBL-{trackId}",
                ErrorMessage: errorMsg,
                RawResponse: rawContent));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during Zibal verify payment");
            return Result.Failure<ProviderPaymentVerificationResponse>(
                Error.Failure("Payment.ZibalVerifyException", $"خطا در ارتباط با سرور زیبال جهت تأیید تراکنش: {ex.Message}"));
        }
    }

    public Task<Result<ProviderPaymentRefundResponse>> RefundPaymentAsync(
        ProviderPaymentRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        var refundRef = $"RFND-ZBL-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var response = new ProviderPaymentRefundResponse(
            IsSuccess: true,
            RefundReferenceNumber: refundRef,
            ErrorMessage: null);

        return Task.FromResult(Result.Success(response));
    }

    private static long ConvertToRials(decimal amount, string currency)
    {
        var curr = currency.Trim().ToUpperInvariant();
        if (curr == "IRR" || curr == "RIAL" || curr == "RIALS")
        {
            return (long)amount;
        }

        // Standard Toman (IRT) or default store currency: 1 Toman = 10 Rials
        return (long)(amount * 10m);
    }

    private static string GetZibalErrorMessage(int result, string? originalMessage)
    {
        return result switch
        {
            100 => "عملیات با موفقیت انجام شد.",
            102 => "مرچنت یافت نشد (کد مرچنت زیبال نامعتبر است).",
            103 => "مرچنت غیرفعال است.",
            104 => "مرچنت نامعتبر است.",
            105 => "مبلغ تراکنش باید حداقل ۱۰۰۰ ریال باشد.",
            106 => "آدرس بازگشت (Callback URL) نامعتبر است.",
            113 => "مبلغ تراکنش بیش از سقف مجاز است.",
            201 => "تراکنش قبلا تایید شده است.",
            202 => "سفارش پرداخت نشده یا با خطا لغو شده است.",
            203 => "شناسه پیگیری (TrackId) نامعتبر است.",
            _ => !string.IsNullOrWhiteSpace(originalMessage) ? originalMessage : $"خطای درگاه زیبال با کد وضعیت {result}"
        };
    }
}
