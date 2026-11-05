using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Orders;

namespace Shop.Api.Controllers.Storefront;

[Authorize]
[Route("api/v1/storefront/orders")]
public class StorefrontOrdersController : ApiController
{
    private readonly IOrderService _orderService;
    private readonly ICurrentUserService _currentUserService;

    public StorefrontOrdersController(
        IOrderService orderService,
        ICurrentUserService currentUserService)
    {
        _orderService = orderService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedList<OrderSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetCustomerOrders(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var customerId = _currentUserService.UserId;
        if (!customerId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _orderService.GetCustomerOrdersAsync(customerId.Value, pageNumber, pageSize, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{orderId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetOrderById(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await _orderService.GetOrderByIdAsync(orderId, cancellationToken);
        if (result.IsSuccess && result.Value.CustomerId != _currentUserService.UserId && !_currentUserService.IsInRole("SuperAdmin"))
        {
            return HandleResult(Result.Failure(Error.Forbidden("Order.Forbidden", "You do not have access to this order.")));
        }

        return HandleResult(result);
    }

    [HttpPost("{orderId:guid}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CancelOrder(Guid orderId, [FromBody] CancelOrderRequestDto request, CancellationToken cancellationToken)
    {
        var checkResult = await _orderService.GetOrderByIdAsync(orderId, cancellationToken);
        if (checkResult.IsFailure) return HandleResult(checkResult);

        if (checkResult.Value.CustomerId != _currentUserService.UserId && !_currentUserService.IsInRole("SuperAdmin"))
        {
            return HandleResult(Result.Failure(Error.Forbidden("Order.Forbidden", "You cannot cancel another customer's order.")));
        }

        var result = await _orderService.CancelOrderAsync(orderId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{orderId:guid}/notes")]
    [ProducesResponseType(typeof(ApiResponse<OrderNoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> AddOrderNote(Guid orderId, [FromBody] AddOrderNoteRequestDto request, CancellationToken cancellationToken)
    {
        var checkResult = await _orderService.GetOrderByIdAsync(orderId, cancellationToken);
        if (checkResult.IsFailure) return HandleResult(checkResult);

        if (checkResult.Value.CustomerId != _currentUserService.UserId && !_currentUserService.IsInRole("SuperAdmin"))
        {
            return HandleResult(Result.Failure(Error.Forbidden("Order.Forbidden", "You do not have access to this order.")));
        }

        // Customer notes are always customer visible
        var customerRequest = new AddOrderNoteRequestDto(request.Note, IsCustomerVisible: true);
        var result = await _orderService.AddOrderNoteAsync(orderId, customerRequest, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{orderId:guid}/notes")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OrderNoteDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetOrderNotes(Guid orderId, CancellationToken cancellationToken)
    {
        var checkResult = await _orderService.GetOrderByIdAsync(orderId, cancellationToken);
        if (checkResult.IsFailure) return HandleResult(checkResult);

        if (checkResult.Value.CustomerId != _currentUserService.UserId && !_currentUserService.IsInRole("SuperAdmin"))
        {
            return HandleResult(Result.Failure(Error.Forbidden("Order.Forbidden", "You do not have access to this order.")));
        }

        var result = await _orderService.GetOrderNotesAsync(orderId, includeInternal: false, cancellationToken);
        return HandleResult(result);
    }
}
