using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Notifications;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/sms")]
public class AdminSmsController : ApiController
{
    private readonly ISmsConfigurationService _configurationService;

    public AdminSmsController(ISmsConfigurationService configurationService)
    {
        _configurationService = configurationService;
    }

    // 1. Get SMS Configuration
    [HttpGet("settings")]
    [ProducesResponseType(typeof(ApiResponse<SmsSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetSettings(CancellationToken cancellationToken = default)
    {
        var settings = await _configurationService.GetSettingsAsync(cancellationToken);
        return HandleResult(Result.Success(settings));
    }

    // 2. Update SMS Configuration
    [HttpPut("settings")]
    [ProducesResponseType(typeof(ApiResponse<SmsSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateSettings([FromBody] UpdateSmsSettingsDto request, CancellationToken cancellationToken = default)
    {
        var modifiedBy = User?.Identity?.Name ?? "Admin";
        var updated = await _configurationService.UpdateSettingsAsync(request, modifiedBy, cancellationToken);
        return HandleResult(Result.Success(updated));
    }

    // 3. Test Connection with Provider (Health / Credit check)
    [HttpPost("test-connection")]
    [ProducesResponseType(typeof(ApiResponse<SmsProviderHealthResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult> TestConnection(CancellationToken cancellationToken = default)
    {
        var health = await _configurationService.TestConnectionAsync(cancellationToken);
        return HandleResult(Result.Success(health));
    }

    // 4. Send Test SMS
    [HttpPost("send-test")]
    [ProducesResponseType(typeof(ApiResponse<SmsSendResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult> SendTest([FromBody] SendTestSmsRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Recipient))
        {
            return HandleResult(Result.Failure(Error.Validation("Recipient.Required", "شماره موبایل گیرنده الزامی است.")));
        }

        var result = await _configurationService.SendTestSmsAsync(request.Recipient, request.Message, cancellationToken);
        return HandleResult(Result.Success(result));
    }

    // 5. Get SMS Operational Overview
    [HttpGet("overview")]
    [ProducesResponseType(typeof(ApiResponse<SmsOverviewDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetOverview(CancellationToken cancellationToken = default)
    {
        var overview = await _configurationService.GetOverviewAsync(cancellationToken);
        return HandleResult(Result.Success(overview));
    }
}

public record SendTestSmsRequestDto(
    string Recipient,
    string? Message = null);
