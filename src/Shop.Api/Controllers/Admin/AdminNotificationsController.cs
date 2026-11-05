using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Notifications;
using Shop.Domain.Modules.Notifications;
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
                t.IsActive))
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
            return HandleResult(Result.Failure(Error.Validation("Channel.Invalid", "Invalid channel. Allowed values: Sms, Email.")));
        }

        var template = NotificationTemplate.Create(
            request.Type,
            channel,
            request.SubjectTemplate,
            request.BodyTemplate,
            request.Language ?? "fa",
            request.IsActive);

        await _context.NotificationTemplates.AddAsync(template, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new NotificationTemplateDto(
            template.Id, template.Type, template.Channel.ToString(), template.SubjectTemplate,
            template.BodyTemplate, template.Language, template.IsActive);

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
            return HandleResult(Result.Failure(Error.NotFound("Template.NotFound", "Template not found.")));
        }

        template.Update(request.SubjectTemplate, request.BodyTemplate, request.IsActive, request.Language ?? template.Language);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new NotificationTemplateDto(
            template.Id, template.Type, template.Channel.ToString(), template.SubjectTemplate,
            template.BodyTemplate, template.Language, template.IsActive);

        return HandleResult(Result.Success(dto));
    }

    // 4. Get Notification Audit Logs
    [HttpGet("logs")]
    [ProducesResponseType(typeof(ApiResponse<PagedList<NotificationLogDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetLogs(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _context.NotificationLogs.AsNoTracking();
        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(l => l.SentAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new NotificationLogDto(
                l.Id,
                l.Recipient,
                l.Channel.ToString(),
                l.NotificationType,
                l.Subject,
                l.Content,
                l.IsSuccess,
                l.ErrorMessage,
                l.SentAtUtc))
            .ToListAsync(cancellationToken);

        var paged = new PagedList<NotificationLogDto>(items, total, pageNumber, pageSize);
        return HandleResult(Result.Success(paged));
    }

    // 5. Test Send Notification
    [HttpPost("test")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult> TestSend([FromBody] TestNotificationRequestDto request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<NotificationChannel>(request.Channel, true, out var channel))
        {
            return HandleResult(Result.Failure(Error.Validation("Channel.Invalid", "Invalid channel.")));
        }

        var tokens = request.Tokens ?? new Dictionary<string, string>
        {
            ["CustomerName"] = "مدیر تست",
            ["OrderNumber"] = "ORD-TEST-9999",
            ["Amount"] = "1,500,000",
            ["TrackingNumber"] = "TRK-987654321"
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
    bool IsActive);

public record CreateNotificationTemplateRequestDto(
    string Type,
    string Channel,
    string? SubjectTemplate,
    string BodyTemplate,
    string? Language,
    bool IsActive);

public record UpdateNotificationTemplateRequestDto(
    string? SubjectTemplate,
    string BodyTemplate,
    string? Language,
    bool IsActive);

public record NotificationLogDto(
    Guid Id,
    string Recipient,
    string Channel,
    string NotificationType,
    string? Subject,
    string Content,
    bool IsSuccess,
    string? ErrorMessage,
    DateTime SentAtUtc);

public record TestNotificationRequestDto(
    string NotificationType,
    string Recipient,
    string Channel,
    Dictionary<string, string>? Tokens,
    string? Language);
