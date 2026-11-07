using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Modules.Bootstrap;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/demo-data")]
public class AdminDemoDataController : ApiController
{
    private readonly IDemoDataManagementService _demoService;

    public AdminDemoDataController(IDemoDataManagementService demoService)
    {
        _demoService = demoService;
    }

    [HttpGet("status")]
    [ProducesResponseType(typeof(ApiResponse<DemoDataStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetStatus(CancellationToken cancellationToken)
    {
        var result = await _demoService.GetStatusAsync(cancellationToken);
        return Ok(new ApiResponse<DemoDataStatusDto>(true, result));
    }

    [HttpGet("preview")]
    [ProducesResponseType(typeof(ApiResponse<DemoDataPreviewDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPreview(CancellationToken cancellationToken)
    {
        var result = await _demoService.GetPreviewAsync(cancellationToken);
        return Ok(new ApiResponse<DemoDataPreviewDto>(true, result));
    }

    [HttpPost("purge")]
    [ProducesResponseType(typeof(ApiResponse<DemoPurgeResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> Purge([FromBody] PurgeConfirmationRequest request, CancellationToken cancellationToken)
    {
        if (request is null || request.ConfirmationText != "حذف اطلاعات نمونه")
        {
            return BadRequest(new ApiResponse<string>(false, null, "عبارت تأیید نهایی نامعتبر است. جهت اطمینان، عبارت «حذف اطلاعات نمونه» را عیناً وارد فرمایید."));
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        var username = User.Identity?.Name ?? "Administrator";

        var result = await _demoService.PurgeDemoDataAsync(userId, username, cancellationToken);
        return Ok(new ApiResponse<DemoPurgeResultDto>(true, result, "پاک‌سازی اطلاعات نمونه با موفقیت انجام پذیرفت."));
    }

    [HttpPost("reinstall")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> Reinstall(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        var username = User.Identity?.Name ?? "Administrator";

        try
        {
            var result = await _demoService.ReinstallDemoDataAsync(userId, username, cancellationToken);
            return Ok(new ApiResponse<bool>(true, result, "اطلاعات نمونه فروشگاه سوپرمارکتی با موفقیت مجدداً نصب گردید."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<string>(false, null, ex.Message));
        }
    }
}

public record PurgeConfirmationRequest(string ConfirmationText);
