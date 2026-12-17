using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shop.Application.Modules.Notifications;
using Shop.Domain.Modules.Notifications;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Notifications;

public class SmsIrProvider : ISmsProvider
{
    public const string Name = "SmsIr";
    public string ProviderName => Name;

    private readonly HttpClient _httpClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SmsIrProvider> _logger;

    public SmsIrProvider(
        HttpClient httpClient,
        IServiceProvider serviceProvider,
        ILogger<SmsIrProvider> logger)
    {
        _httpClient = httpClient;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    private async Task<SmsConfiguration?> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        return await dbContext.SmsConfigurations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ProviderName == ProviderName, cancellationToken);
    }

    public async Task<bool> SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync(new SmsSendRequest(phoneNumber, message), cancellationToken);
        return result.IsSuccess;
    }

    public async Task<SmsSendResult> SendAsync(SmsSendRequest request, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigurationAsync(cancellationToken);
        if (config == null || !config.IsEnabled)
        {
            return SmsSendResult.Failed("سرویس پیامک SMS.ir در تنظیمات سیستم غیرفعال است.", errorCode: "PROVIDER_DISABLED", isTransient: false);
        }

        if (string.IsNullOrWhiteSpace(config.ApiKey))
        {
            return SmsSendResult.Failed("کلید API سرویس SMS.ir تنظیم نشده است.", errorCode: "API_KEY_MISSING", isTransient: false);
        }

        // Sandbox check
        if (config.IsSandbox)
        {
            _logger.LogInformation("[SMS.ir SANDBOX] Simulated send to {Phone}. Length: {Length}", MaskPhone(request.Recipient), request.Message.Length);
            return SmsSendResult.Success($"SANDBOX-{Guid.NewGuid():N}", cost: 0m, rawResponse: "{\"status\":1,\"message\":\"Sandbox Simulated\"}");
        }

        var baseUrl = config.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/send/bulk";

        var payload = new SmsIrBulkSendRequestDto
        {
            LineNumber = !string.IsNullOrWhiteSpace(request.LineNumber) ? request.LineNumber : config.LineNumber,
            MessageText = request.Message,
            Mobiles = new[] { request.Recipient }
        };

        return await ExecutePostRequestAsync<SmsIrBulkSendRequestDto, SmsIrBulkResponseDto>(
            url,
            payload,
            config.ApiKey,
            config.TimeoutSeconds,
            response =>
            {
                if (response.Status == 1 && response.Data != null)
                {
                    var msgId = response.Data.MessageIds?.FirstOrDefault().ToString() ?? response.Data.PackId ?? Guid.NewGuid().ToString("N");
                    return SmsSendResult.Success(msgId, response.Data.Cost, response.RawJson);
                }

                return SmsSendResult.Failed(
                    response.Message ?? "خطا در پردازش ارسال پیامک در سرویس SMS.ir",
                    errorCode: $"SMSIR_{response.Status}",
                    isTransient: response.Status == 0,
                    rawResponse: response.RawJson);
            },
            cancellationToken);
    }

    public async Task<SmsSendResult> SendVerifyAsync(SmsVerifyRequest request, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigurationAsync(cancellationToken);
        if (config == null || !config.IsEnabled)
        {
            return SmsSendResult.Failed("سرویس پیامک SMS.ir در تنظیمات سیستم غیرفعال است.", errorCode: "PROVIDER_DISABLED", isTransient: false);
        }

        if (string.IsNullOrWhiteSpace(config.ApiKey))
        {
            return SmsSendResult.Failed("کلید API سرویس SMS.ir تنظیم نشده است.", errorCode: "API_KEY_MISSING", isTransient: false);
        }

        if (request.TemplateId <= 0)
        {
            return SmsSendResult.Failed("شناسه قالب (TemplateId) ارسالی نامعتبر است.", errorCode: "INVALID_TEMPLATE_ID", isTransient: false);
        }

        // Sandbox check
        if (config.IsSandbox)
        {
            _logger.LogInformation("[SMS.ir SANDBOX] Simulated verify send to {Phone} with template {TemplateId}.", MaskPhone(request.Mobile), request.TemplateId);
            return SmsSendResult.Success($"SANDBOX-VERIFY-{Guid.NewGuid():N}", cost: 0m, rawResponse: "{\"status\":1,\"message\":\"Sandbox Verify Simulated\"}");
        }

        var baseUrl = config.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/send/verify";

        var payload = new SmsIrVerifyRequestDto
        {
            Mobile = request.Mobile,
            TemplateId = request.TemplateId,
            Parameters = request.Parameters.Select(p => new SmsIrParameterDto { Name = p.Name, Value = p.Value }).ToArray()
        };

        return await ExecutePostRequestAsync<SmsIrVerifyRequestDto, SmsIrVerifyResponseDto>(
            url,
            payload,
            config.ApiKey,
            config.TimeoutSeconds,
            response =>
            {
                if (response.Status == 1 && response.Data != null)
                {
                    var msgId = response.Data.MessageId.ToString();
                    return SmsSendResult.Success(msgId, response.Data.Cost, response.RawJson);
                }

                return SmsSendResult.Failed(
                    response.Message ?? "خطا در ارسال پیامک الگویی از طریق SMS.ir",
                    errorCode: $"SMSIR_{response.Status}",
                    isTransient: response.Status == 0,
                    rawResponse: response.RawJson);
            },
            cancellationToken);
    }

    public async Task<SmsProviderHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        var config = await GetConfigurationAsync(cancellationToken);
        if (config == null)
        {
            return SmsProviderHealthResult.Unhealthy("پیکربندی سرویس پیامک در سیستم ثبت نشده است.");
        }

        if (string.IsNullOrWhiteSpace(config.ApiKey))
        {
            return SmsProviderHealthResult.Unhealthy("کلید API تعریف نشده است.");
        }

        if (config.IsSandbox)
        {
            sw.Stop();
            return SmsProviderHealthResult.Healthy(100000m, "حالت آزمایشی (Sandbox) فعال است - اعتبار شبیه‌سازی‌شده: ۱۰۰,۰۰۰ ریال", sw.ElapsedMilliseconds);
        }

        var baseUrl = config.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/credit";

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(config.TimeoutSeconds));

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Add("x-api-key", config.ApiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var resp = await _httpClient.SendAsync(req, cts.Token);
            sw.Stop();

            var content = await resp.Content.ReadAsStringAsync(cts.Token);

            if (resp.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<SmsIrCreditResponseDto>(content, JsonOptions);
                if (result != null && result.Status == 1)
                {
                    return SmsProviderHealthResult.Healthy(
                        result.Data,
                        $"اتصال به SMS.ir برقرار است. موجودی حساب: {result.Data:N0} ریال",
                        sw.ElapsedMilliseconds);
                }

                return SmsProviderHealthResult.Unhealthy(
                    result?.Message ?? "پاسخ نامعتبر از سرور SMS.ir",
                    sw.ElapsedMilliseconds);
            }

            if (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            {
                return SmsProviderHealthResult.Unhealthy("کلید API نامعتبر است یا دسترسی به سرویس SMS.ir رد شد (401/403).", sw.ElapsedMilliseconds);
            }

            return SmsProviderHealthResult.Unhealthy($"خطای سرور SMS.ir با کد: {(int)resp.StatusCode}", sw.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return SmsProviderHealthResult.Unhealthy($"مهلت زمانی ارتباط با SMS.ir به پایان رسید (Timeout بعد از {config.TimeoutSeconds} ثانیه)", sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "SMS.ir health check failed");
            return SmsProviderHealthResult.Unhealthy($"خطای ارتباط با شبکه SMS.ir: {ex.Message}", sw.ElapsedMilliseconds);
        }
    }

    private async Task<SmsSendResult> ExecutePostRequestAsync<TReq, TResp>(
        string url,
        TReq requestBody,
        string apiKey,
        int timeoutSeconds,
        Func<TResp, SmsSendResult> mapper,
        CancellationToken cancellationToken) where TResp : class, ISmsIrResponse
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            var jsonPayload = JsonSerializer.Serialize(requestBody, JsonOptions);
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Add("x-api-key", apiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            req.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            using var resp = await _httpClient.SendAsync(req, cts.Token);
            var responseContent = await resp.Content.ReadAsStringAsync(cts.Token);

            if (resp.IsSuccessStatusCode)
            {
                var parsed = JsonSerializer.Deserialize<TResp>(responseContent, JsonOptions);
                if (parsed != null)
                {
                    parsed.RawJson = responseContent;
                    return mapper(parsed);
                }

                return SmsSendResult.Failed("پاسخ دریافتی از SMS.ir قابل پردازش نیست.", errorCode: "INVALID_JSON_RESPONSE", isTransient: false, rawResponse: responseContent);
            }

            // Map HTTP error codes
            var isTransient = resp.StatusCode switch
            {
                HttpStatusCode.RequestTimeout => true,
                HttpStatusCode.TooManyRequests => true,
                HttpStatusCode.InternalServerError => true,
                HttpStatusCode.BadGateway => true,
                HttpStatusCode.ServiceUnavailable => true,
                HttpStatusCode.GatewayTimeout => true,
                _ => false
            };

            var parsedError = SafeParseError(responseContent);
            var errorMsg = !string.IsNullOrWhiteSpace(parsedError)
                ? parsedError
                : $"خطای سرویس SMS.ir با کد وضعیت {(int)resp.StatusCode}";

            return SmsSendResult.Failed(
                errorMsg,
                errorCode: $"HTTP_{(int)resp.StatusCode}",
                isTransient: isTransient,
                rawResponse: responseContent);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("SMS.ir request timed out after {Timeout} seconds.", timeoutSeconds);
            return SmsSendResult.Failed(
                $"مهلت زمانی درخواست از سرور SMS.ir به پایان رسید ({timeoutSeconds}s Timeout).",
                errorCode: "TIMEOUT",
                isTransient: true);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "SMS.ir network error.");
            return SmsSendResult.Failed(
                $"خطای ارتباط شبکه با سرور SMS.ir: {ex.Message}",
                errorCode: "NETWORK_ERROR",
                isTransient: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error dispatching SMS via SMS.ir.");
            return SmsSendResult.Failed(
                $"خطای غیرمنتظره در ارسال پیامک: {ex.Message}",
                errorCode: "UNEXPECTED_ERROR",
                isTransient: false);
        }
    }

    private static string? SafeParseError(string responseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            if (doc.RootElement.TryGetProperty("message", out var msgElem))
            {
                return msgElem.GetString();
            }
        }
        catch { }
        return null;
    }

    private static string MaskPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone) || phone.Length < 7) return "***";
        return $"{phone[..4]}***{phone[^3..]}";
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}

public interface ISmsIrResponse
{
    int Status { get; set; }
    string? Message { get; set; }
    string? RawJson { get; set; }
}

public class SmsIrVerifyRequestDto
{
    public string Mobile { get; set; } = string.Empty;
    public int TemplateId { get; set; }
    public SmsIrParameterDto[] Parameters { get; set; } = Array.Empty<SmsIrParameterDto>();
}

public class SmsIrParameterDto
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public class SmsIrVerifyResponseDto : ISmsIrResponse
{
    public int Status { get; set; }
    public string? Message { get; set; }
    public SmsIrVerifyDataDto? Data { get; set; }
    public string? RawJson { get; set; }
}

public class SmsIrVerifyDataDto
{
    public long MessageId { get; set; }
    public decimal? Cost { get; set; }
}

public class SmsIrBulkSendRequestDto
{
    public string? LineNumber { get; set; }
    public string MessageText { get; set; } = string.Empty;
    public string[] Mobiles { get; set; } = Array.Empty<string>();
}

public class SmsIrBulkResponseDto : ISmsIrResponse
{
    public int Status { get; set; }
    public string? Message { get; set; }
    public SmsIrBulkDataDto? Data { get; set; }
    public string? RawJson { get; set; }
}

public class SmsIrBulkDataDto
{
    public string? PackId { get; set; }
    public long[]? MessageIds { get; set; }
    public decimal? Cost { get; set; }
}

public class SmsIrCreditResponseDto
{
    public int Status { get; set; }
    public string? Message { get; set; }
    public decimal Data { get; set; }
}
