using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;

namespace Shop.Api.Controllers.Storefront;

[Authorize]
[Route("api/v1/storefront/customer/addresses")]
public class StorefrontCustomerAddressesController : ApiController
{
    private readonly ICustomerAddressService _addressService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IValidator<CreateCustomerAddressRequestDto> _createValidator;
    private readonly IValidator<UpdateCustomerAddressRequestDto> _updateValidator;

    public StorefrontCustomerAddressesController(
        ICustomerAddressService addressService,
        ICurrentUserService currentUserService,
        IValidator<CreateCustomerAddressRequestDto> createValidator,
        IValidator<UpdateCustomerAddressRequestDto> updateValidator)
    {
        _addressService = addressService;
        _currentUserService = currentUserService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CustomerAddressDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAddresses(CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _addressService.GetAddressesAsync(_currentUserService.UserId.Value, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CustomerAddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetAddressById(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _addressService.GetAddressByIdAsync(_currentUserService.UserId.Value, id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CustomerAddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateAddress([FromBody] CreateCustomerAddressRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure(Error.Validation("Validation.Error", errors)));
        }

        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _addressService.CreateAddressAsync(_currentUserService.UserId.Value, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CustomerAddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateAddress(Guid id, [FromBody] UpdateCustomerAddressRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return HandleResult(Result.Failure(Error.Validation("Validation.Error", errors)));
        }

        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _addressService.UpdateAddressAsync(_currentUserService.UserId.Value, id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteAddress(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _addressService.DeleteAddressAsync(_currentUserService.UserId.Value, id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/default")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> SetDefaultAddress(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return HandleResult(Result.Failure(Error.Unauthorized("Auth.Unauthorized", "User is not authenticated.")));
        }

        var result = await _addressService.SetDefaultAddressAsync(_currentUserService.UserId.Value, id, cancellationToken);
        return HandleResult(result);
    }
}
