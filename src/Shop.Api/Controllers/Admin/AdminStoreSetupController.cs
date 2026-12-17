using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Modules.Bootstrap;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/store-setup")]
public class AdminStoreSetupController : ApiController
{
    private readonly IStoreSetupService _setupService;

    public AdminStoreSetupController(IStoreSetupService setupService)
    {
        _setupService = setupService;
    }

    [HttpGet("status")]
    [ProducesResponseType(typeof(ApiResponse<StoreSetupStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetStatus(CancellationToken cancellationToken)
    {
        var result = await _setupService.GetSetupStatusAsync(cancellationToken);
        return Ok(new ApiResponse<StoreSetupStatusDto>(true, result));
    }

    [HttpPost("step/{stepNumber:int}")]
    [ProducesResponseType(typeof(ApiResponse<StoreSetupStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> SaveStep([FromRoute] int stepNumber, [FromBody] JsonElement stepData, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        try
        {
            var result = await _setupService.SaveStepDataAsync(stepNumber, stepData, userId, cancellationToken);
            return Ok(new ApiResponse<StoreSetupStatusDto>(true, result, $"اطلاعات مرحله {stepNumber} با موفقیت ذخیره گردید."));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiResponse<string>(false, null, ex.Message));
        }
    }

    [HttpPost("starter-categories")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<ActionResult> CreateStarterCategories([FromBody] StarterCategoriesRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        var count = await _setupService.CreateStarterCategoriesAsync(request.TemplateGroup, userId, cancellationToken);
        return Ok(new ApiResponse<int>(true, count, $"تعداد {count} دسته‌بندی پایه با موفقیت ایجاد گردید."));
    }

    [HttpPost("import-catalog")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ImportCatalog(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiResponse<string>(false, null, "فایل انتخاب‌شده خالی یا نامعتبر است."));
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        try
        {
            using var stream = file.OpenReadStream();
            var count = await _setupService.ImportCatalogCsvAsync(stream, userId, cancellationToken);
            return Ok(new ApiResponse<int>(true, count, $"تعداد {count} کالا با موفقیت وارد سامانه گردید."));
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
        {
            return BadRequest(new ApiResponse<string>(false, null, ex.Message));
        }
    }

    [HttpPost("publish")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> PublishStore(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        try
        {
            var result = await _setupService.PublishStoreAsync(userId, cancellationToken);
            return Ok(new ApiResponse<bool>(true, result, "فروشگاه واقعی با موفقیت منتشر و فعال شد."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<string>(false, null, ex.Message));
        }
    }
}
