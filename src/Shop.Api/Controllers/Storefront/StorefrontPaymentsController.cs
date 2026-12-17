using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Payments;

namespace Shop.Api.Controllers.Storefront;

[AllowAnonymous]
[Route("api/v1/storefront/payments")]
public class StorefrontPaymentsController : ApiController
{
    private readonly IPaymentService _paymentService;
    private readonly IValidator<InitiatePaymentRequestDto> _initiateValidator;

    public StorefrontPaymentsController(
        IPaymentService paymentService,
        IValidator<InitiatePaymentRequestDto> initiateValidator)
    {
        _paymentService = paymentService;
        _initiateValidator = initiateValidator;
    }

    [HttpPost("orders/{orderId:guid}/initiate")]
    [ProducesResponseType(typeof(ApiResponse<PaymentInitiationResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> InitiatePayment(
        Guid orderId,
        [FromBody] InitiatePaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = await _initiateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _paymentService.InitiatePaymentAsync(orderId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("callback")]
    [HttpGet("callback/{providerName}")]
    [HttpPost("callback")]
    [HttpPost("callback/{providerName}")]
    [ProducesResponseType(typeof(ApiResponse<PaymentVerificationResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ProcessCallback(
        string? providerName,
        [FromQuery] string? authority,
        [FromQuery] string? status,
        [FromQuery] string? referenceId,
        [FromBody] PaymentCallbackRequestDto? body,
        CancellationToken cancellationToken)
    {
        // Support both GET redirects and POST webhooks
        var finalAuthority = authority ?? body?.Authority;
        // Do NOT default a missing status to "OK": an unknown status must be treated as
        // unresolved and verified server-to-server, never as an implicit success.
        var finalStatus = status ?? body?.Status;
        var finalRefId = referenceId ?? body?.ReferenceId;

        var callbackDto = new PaymentCallbackRequestDto(
            Authority: finalAuthority,
            Status: finalStatus,
            ReferenceId: finalRefId,
            AdditionalData: body?.AdditionalData);

        var result = await _paymentService.ProcessCallbackAsync(providerName, callbackDto, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("orders/{orderId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetPaymentByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetPaymentByOrderIdAsync(orderId, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("tracking/{trackingNumber}")]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetPaymentByTrackingNumber(string trackingNumber, CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetPaymentByTrackingNumberAsync(trackingNumber, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("providers")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PaymentProviderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAvailableProviders(CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetAvailableProvidersAsync(cancellationToken);
        return HandleResult(result);
    }
}
