using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Payments;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/payments")]
public class AdminPaymentsController : ApiController
{
    private readonly IPaymentService _paymentService;
    private readonly IValidator<RefundPaymentRequestDto> _refundValidator;
    private readonly IValidator<CreatePaymentGatewayDto> _createGatewayValidator;
    private readonly IValidator<UpdatePaymentGatewayDto> _updateGatewayValidator;

    public AdminPaymentsController(
        IPaymentService paymentService,
        IValidator<RefundPaymentRequestDto> refundValidator,
        IValidator<CreatePaymentGatewayDto> createGatewayValidator,
        IValidator<UpdatePaymentGatewayDto> updateGatewayValidator)
    {
        _paymentService = paymentService;
        _refundValidator = refundValidator;
        _createGatewayValidator = createGatewayValidator;
        _updateGatewayValidator = updateGatewayValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<PagedList<PaymentSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPayments(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] Shop.Domain.Modules.Payments.PaymentStatus? status = null,
        [FromQuery] string? provider = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _paymentService.GetPaymentsAsync(pageNumber, pageSize, search, status, provider, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetPaymentById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetPaymentByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("order/{orderId:guid}")]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetPaymentByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetPaymentByOrderIdAsync(orderId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("order/{orderId:guid}/refund")]
    [HasPermission(Permissions.Payments.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PaymentRefundResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RefundOrderPayment(
        Guid orderId,
        [FromBody] RefundPaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = await _refundValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _paymentService.RefundOrderPaymentAsync(orderId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/refund")]
    [HasPermission(Permissions.Payments.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PaymentRefundResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RefundPayment(
        Guid id,
        [FromBody] RefundPaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = await _refundValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _paymentService.RefundPaymentAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("providers")]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PaymentProviderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetProviders(CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetAvailableProvidersAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("gateways")]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PaymentGatewayDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetGateways([FromQuery] bool onlyActive = false, CancellationToken cancellationToken = default)
    {
        var result = await _paymentService.GetGatewaysAsync(onlyActive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("gateways/{id:guid}")]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<PaymentGatewayDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetGatewayById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetGatewayByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("gateways")]
    [HasPermission(Permissions.Payments.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PaymentGatewayDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> CreateGateway([FromBody] CreatePaymentGatewayDto request, CancellationToken cancellationToken)
    {
        var validation = await _createGatewayValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _paymentService.CreateGatewayAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return HandleResult(result);
        }

        return CreatedAtAction(nameof(GetGatewayById), new { id = result.Value.Id }, new ApiResponse<PaymentGatewayDto>(true, result.Value));
    }

    [HttpPut("gateways/{id:guid}")]
    [HasPermission(Permissions.Payments.Manage)]
    [ProducesResponseType(typeof(ApiResponse<PaymentGatewayDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateGateway(Guid id, [FromBody] UpdatePaymentGatewayDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateGatewayValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _paymentService.UpdateGatewayAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("gateways/{id:guid}")]
    [HasPermission(Permissions.Payments.Manage)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteGateway(Guid id, CancellationToken cancellationToken)
    {
        var result = await _paymentService.DeleteGatewayAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPatch("gateways/{id:guid}/toggle-status")]
    [HasPermission(Permissions.Payments.Manage)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ToggleGatewayStatus(Guid id, CancellationToken cancellationToken)
    {
        var result = await _paymentService.ToggleGatewayStatusAsync(id, cancellationToken);
        return HandleResult(result);
    }
}
