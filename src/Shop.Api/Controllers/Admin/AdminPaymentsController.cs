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

    public AdminPaymentsController(
        IPaymentService paymentService,
        IValidator<RefundPaymentRequestDto> refundValidator)
    {
        _paymentService = paymentService;
        _refundValidator = refundValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<PagedList<PaymentSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPayments(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _paymentService.GetPaymentsAsync(pageNumber, pageSize, cancellationToken);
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

    [HttpGet("providers")]
    [HasPermission(Permissions.Payments.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PaymentProviderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetProviders(CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetAvailableProvidersAsync(cancellationToken);
        return HandleResult(result);
    }
}
