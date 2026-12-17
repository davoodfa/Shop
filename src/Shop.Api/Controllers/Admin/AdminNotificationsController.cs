using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Notifications;
using Shop.Domain.Modules.Identity;
using Shop.Domain.Modules.Notifications;
using Shop.Infrastructure.Authentication;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/notifications")]
public class AdminNotificationsController : ApiController
{
    private readonly ShopDbContext _context;
    private readonly INotificationService _notificationService;

    public AdminNotificationsController(
        ShopDbContext context,
        INotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    // 1. Get Notification Templates
    [HttpGet("templates")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationTemplateDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetTemplates(CancellationToken cancellationToken = default)
    {
        var templates = await _context.NotificationTemplates
            .AsNoTracking()
            .OrderBy(t => t.Type)
            .Select(t => new NotificationTemplateDto(
                t.Id,
                t.Type,
                t.Channel.ToString(),
                t.SubjectTemplate,
                t.BodyTemplate,
                t.Language,
                t.IsActive,
                t.Provider,
                t.ExternalTemplateId,
                t.Description,
                t.ExpectedParameters,
                t.SendType,
                t.CreatedAtUtc,
                t.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<NotificationTemplateDto>>(templates));
    }

    // 2. Create Notification Template
    [HttpPost("templates")]
    [ProducesResponseType(typeof(ApiResponse<NotificationTemplateDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateTemplate([FromBody] CreateNotificationTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<NotificationChannel>(request.Channel, true, out var channel))
        {
            return HandleResult(Result.Failure(Error.Validation("Channel.Invalid", "کانال انتخابی نامعتبر است. مقادیر مجاز: Sms, Email")));
        }

        var template = NotificationTemplate.Create(
            type: request.Type,
            channel: channel,
            subjectTemplate: request.SubjectTemplate,
            bodyTemplate: request.BodyTemplate,
            language: request.Language ?? "fa",
            isActive: request.IsActive,
            provider: request.Provider ?? "SmsIr",
            externalTemplateId: request.ExternalTemplateId,
            description: request.Description,
            expectedParameters: request.ExpectedParameters,
            sendType: request.SendType ?? "Verify");

        await _context.NotificationTemplates.AddAsync(template, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new NotificationTemplateDto(
            template.Id, template.Type, template.Channel.ToString(), template.SubjectTemplate,
            template.BodyTemplate, template.Language, template.IsActive, template.Provider,
            template.ExternalTemplateId, template.Description, template.ExpectedParameters,
            template.SendType, template.CreatedAtUtc, template.UpdatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    // 3. Update Notification Template
    [HttpPut("templates/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<NotificationTemplateDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateTemplate(Guid id, [FromBody] UpdateNotificationTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        var template = await _context.NotificationTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Template.NotFound", "قالب مورد نظر یافت نشد.")));
        }

        template.Update(
            subjectTemplate: request.SubjectTemplate,
            bodyTemplate: request.BodyTemplate,
            isActive: request.IsActive,
            language: request.Language ?? template.Language,
            provider: request.Provider,
            externalTemplateId: request.ExternalTemplateId,
            description: request.Description,
            expectedParameters: request.ExpectedParameters,
            sendType: request.SendType);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new NotificationTemplateDto(
            template.Id, template.Type, template.Channel.ToString(), template.SubjectTemplate,
            template.BodyTemplate, template.Language, template.IsActive, template.Provider,
            template.ExternalTemplateId, template.Description, template.ExpectedParameters,
            template.SendType, template.CreatedAtUtc, template.UpdatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    // 4. Get Notification Audit Logs with filtering and pagination
    [HttpGet("logs")]
    [ProducesResponseType(typeof(ApiResponse<PagedList<NotificationLogDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetLogs(
        [FromQuery] string? phoneNumber = null,
        [FromQuery] string? notificationType = null,
        [FromQuery] string? channel = null,
        [FromQuery] string? status = null,
        [FromQuery] string? provider = null,
        [FromQuery] bool? isSuccess = null,
        [FromQuery] DateTime? fromDateUtc = null,
        [FromQuery] DateTime? toDateUtc = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _context.NotificationLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            var cleanPhone = phoneNumber.Trim();
            query = query.Where(l => l.Recipient.Contains(cleanPhone));
        }

        if (!string.IsNullOrWhiteSpace(notificationType))
        {
            var cleanType = notificationType.Trim();
            query = query.Where(l => l.NotificationType == cleanType);
        }

        if (!string.IsNullOrWhiteSpace(channel) && Enum.TryParse<NotificationChannel>(channel, true, out var ch))
        {
            query = query.Where(l => l.Channel == ch);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<NotificationStatus>(status, true, out var st))
        {
            query = query.Where(l => l.Status == st);
        }

        if (!string.IsNullOrWhiteSpace(provider))
        {
            var cleanProv = provider.Trim();
            query = query.Where(l => l.Provider == cleanProv);
        }

        if (isSuccess.HasValue)
        {
            query = query.Where(l => l.IsSuccess == isSuccess.Value);
        }

        if (fromDateUtc.HasValue)
        {
            query = query.Where(l => l.SentAtUtc >= fromDateUtc.Value);
        }

        if (toDateUtc.HasValue)
        {
            query = query.Where(l => l.SentAtUtc <= toDateUtc.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var safePage = Math.Max(1, pageNumber);
        var safeSize = Math.Clamp(pageSize, 1, 100);

        var items = await query
            .OrderByDescending(l => l.SentAtUtc)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .Select(l => new NotificationLogDto(
                l.Id,
                l.Recipient,
                l.Channel.ToString(),
                l.NotificationType,
                l.Subject,
                l.Content,
                l.IsSuccess,
                l.ErrorMessage,
                l.SentAtUtc,
                l.Provider,
                l.MessageId,
                l.Status.ToString(),
                l.RetryCount,
                l.Cost,
                l.OrderId))
            .ToListAsync(cancellationToken);

        var paged = new PagedList<NotificationLogDto>(items, total, safePage, safeSize);
        return HandleResult(Result.Success(paged));
    }

    // 5. Test Send Notification
    [HttpPost("test")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult> TestSend([FromBody] TestNotificationRequestDto request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<NotificationChannel>(request.Channel, true, out var channel))
        {
            return HandleResult(Result.Failure(Error.Validation("Channel.Invalid", "کانال ارسالی نامعتبر است.")));
        }

        var tokens = request.Tokens ?? new Dictionary<string, string>
        {
            ["CustomerName"] = "مدیر تست",
            ["OrderNumber"] = "ORD-TEST-9999",
            ["Amount"] = "1,500,000",
            ["TrackingCode"] = "TRK-987654321",
            ["Code"] = "54321"
        };

        var success = await _notificationService.SendNotificationAsync(
            request.NotificationType,
            request.Recipient,
            channel,
            tokens,
            request.Language ?? "fa",
            cancellationToken);

        return HandleResult(Result.Success(success));
    }
}

public record NotificationTemplateDto(
    Guid Id,
    string Type,
    string Channel,
    string? SubjectTemplate,
    string BodyTemplate,
    string Language,
    bool IsActive,
    string? Provider,
    int? ExternalTemplateId,
    string? Description,
    string? ExpectedParameters,
    string SendType,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public record CreateNotificationTemplateRequestDto(
    string Type,
    string Channel,
    string? SubjectTemplate,
    string BodyTemplate,
    string? Language = "fa",
    bool IsActive = true,
    string? Provider = "SmsIr",
    int? ExternalTemplateId = null,
    string? Description = null,
    string? ExpectedParameters = null,
    string? SendType = "Verify");

public record UpdateNotificationTemplateRequestDto(
    string? SubjectTemplate,
    string BodyTemplate,
    string? Language = "fa",
    bool IsActive = true,
    string? Provider = null,
    int? ExternalTemplateId = null,
    string? Description = null,
    string? ExpectedParameters = null,
    string? SendType = null);

public record NotificationLogDto(
    Guid Id,
    string Recipient,
    string Channel,
    string NotificationType,
    string? Subject,
    string Content,
    bool IsSuccess,
    string? ErrorMessage,
    DateTime SentAtUtc,
    string? Provider,
    string? MessageId,
    string Status,
    int RetryCount,
    decimal? Cost,
    Guid? OrderId);

public record TestNotificationRequestDto(
    string NotificationType,
    string Recipient,
    string Channel,
    Dictionary<string, string>? Tokens,
    string? Language);
