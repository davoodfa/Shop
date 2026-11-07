using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class CustomerAddressService : ICustomerAddressService
{
    private readonly ShopDbContext _context;

    public CustomerAddressService(ShopDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<CustomerAddressDto>>> GetAddressesAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var addresses = await _context.CustomerAddresses
            .AsNoTracking()
            .Where(a => a.UserId == customerId)
            .OrderByDescending(a => a.IsDefault)
            .ThenByDescending(a => a.CreatedAtUtc)
            .Select(a => MapToDto(a))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CustomerAddressDto>>(addresses);
    }

    public async Task<Result<CustomerAddressDto>> GetAddressByIdAsync(Guid customerId, Guid addressId, CancellationToken cancellationToken = default)
    {
        var address = await _context.CustomerAddresses
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == customerId, cancellationToken);

        if (address is null)
        {
            return Error.NotFound("CustomerAddress.NotFound", $"Address with id '{addressId}' was not found.");
        }

        return Result.Success(MapToDto(address));
    }

    public async Task<Result<CustomerAddressDto>> CreateAddressAsync(Guid customerId, CreateCustomerAddressRequestDto request, CancellationToken cancellationToken = default)
    {
        var userExists = await _context.Users.AnyAsync(u => u.Id == customerId, cancellationToken);
        if (!userExists)
        {
            return Error.NotFound("User.NotFound", "Customer was not found.");
        }

        var hasExistingAddresses = await _context.CustomerAddresses.AnyAsync(a => a.UserId == customerId, cancellationToken);
        var isDefault = request.IsDefault || !hasExistingAddresses;

        if (isDefault)
        {
            var existingDefaults = await _context.CustomerAddresses
                .Where(a => a.UserId == customerId && a.IsDefault)
                .ToListAsync(cancellationToken);

            foreach (var existing in existingDefaults)
            {
                existing.SetDefault(false);
            }
        }

        var address = CustomerAddress.Create(
            userId: customerId,
            fullName: request.FullName,
            phoneNumber: request.PhoneNumber,
            stateOrProvince: request.StateOrProvince,
            city: request.City,
            streetLine1: request.StreetLine1,
            postalCode: request.PostalCode,
            title: request.Title,
            streetLine2: request.StreetLine2,
            country: request.Country,
            isDefault: isDefault);

        _context.CustomerAddresses.Add(address);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDto(address));
    }

    public async Task<Result<CustomerAddressDto>> UpdateAddressAsync(Guid customerId, Guid addressId, UpdateCustomerAddressRequestDto request, CancellationToken cancellationToken = default)
    {
        var address = await _context.CustomerAddresses
            .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == customerId, cancellationToken);

        if (address is null)
        {
            return Error.NotFound("CustomerAddress.NotFound", $"Address with id '{addressId}' was not found.");
        }

        if (request.IsDefault && !address.IsDefault)
        {
            var existingDefaults = await _context.CustomerAddresses
                .Where(a => a.UserId == customerId && a.IsDefault && a.Id != addressId)
                .ToListAsync(cancellationToken);

            foreach (var existing in existingDefaults)
            {
                existing.SetDefault(false);
            }
        }

        address.Update(
            fullName: request.FullName,
            phoneNumber: request.PhoneNumber,
            stateOrProvince: request.StateOrProvince,
            city: request.City,
            streetLine1: request.StreetLine1,
            postalCode: request.PostalCode,
            title: request.Title,
            streetLine2: request.StreetLine2,
            country: request.Country,
            isDefault: request.IsDefault);

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success(MapToDto(address));
    }

    public async Task<Result> DeleteAddressAsync(Guid customerId, Guid addressId, CancellationToken cancellationToken = default)
    {
        var address = await _context.CustomerAddresses
            .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == customerId, cancellationToken);

        if (address is null)
        {
            return Error.NotFound("CustomerAddress.NotFound", $"Address with id '{addressId}' was not found.");
        }

        var wasDefault = address.IsDefault;
        _context.CustomerAddresses.Remove(address);

        if (wasDefault)
        {
            var nextAddress = await _context.CustomerAddresses
                .Where(a => a.UserId == customerId && a.Id != addressId)
                .OrderByDescending(a => a.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            nextAddress?.SetDefault(true);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> SetDefaultAddressAsync(Guid customerId, Guid addressId, CancellationToken cancellationToken = default)
    {
        var address = await _context.CustomerAddresses
            .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == customerId, cancellationToken);

        if (address is null)
        {
            return Error.NotFound("CustomerAddress.NotFound", $"Address with id '{addressId}' was not found.");
        }

        var existingDefaults = await _context.CustomerAddresses
            .Where(a => a.UserId == customerId && a.IsDefault && a.Id != addressId)
            .ToListAsync(cancellationToken);

        foreach (var existing in existingDefaults)
        {
            existing.SetDefault(false);
        }

        address.SetDefault(true);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static CustomerAddressDto MapToDto(CustomerAddress a)
    {
        return new CustomerAddressDto(
            Id: a.Id,
            UserId: a.UserId,
            Title: a.Title,
            FullName: a.FullName,
            PhoneNumber: a.PhoneNumber,
            Country: a.Country,
            StateOrProvince: a.StateOrProvince,
            City: a.City,
            StreetLine1: a.StreetLine1,
            StreetLine2: a.StreetLine2,
            PostalCode: a.PostalCode,
            IsDefault: a.IsDefault,
            CreatedAtUtc: a.CreatedAtUtc);
    }
}
