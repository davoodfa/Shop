using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Orders;
using Shop.Domain.Modules.Identity;
using Shop.Domain.Modules.Orders;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/orders")]
public class AdminOrdersController : ApiController
{
    private readonly IOrderService _orderService;

    public AdminOrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    [HasPermission(Permissions.Orders.View)]
    [ProducesResponseType(typeof(ApiResponse<PagedList<OrderSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetOrders([FromQuery] OrderQueryFilter filter, CancellationToken cancellationToken)
    {
        var result = await _orderService.GetOrdersAsync(filter, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Orders.View)]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetOrderById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _orderService.GetOrderByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("number/{orderNumber}")]
    [HasPermission(Permissions.Orders.View)]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetOrderByNumber(string orderNumber, CancellationToken cancellationToken)
    {
        var result = await _orderService.GetOrderByNumberAsync(orderNumber, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/status")]
    [HasPermission(Permissions.Orders.Manage)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateOrderStatus(Guid id, [FromBody] UpdateOrderStatusRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _orderService.UpdateOrderStatusAsync(id, request.Status, request.Comment, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission(Permissions.Orders.Manage)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> CancelOrder(Guid id, [FromBody] CancelOrderRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _orderService.CancelOrderAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/notes")]
    [HasPermission(Permissions.Orders.Manage)]
    [ProducesResponseType(typeof(ApiResponse<OrderNoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> AddOrderNote(Guid id, [FromBody] AddOrderNoteRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _orderService.AddOrderNoteAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}/notes")]
    [HasPermission(Permissions.Orders.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OrderNoteDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetOrderNotes(Guid id, CancellationToken cancellationToken)
    {
        var result = await _orderService.GetOrderNotesAsync(id, includeInternal: true, cancellationToken);
        return HandleResult(result);
    }
}
