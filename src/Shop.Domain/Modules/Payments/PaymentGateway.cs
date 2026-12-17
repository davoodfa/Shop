using Shop.Domain.Common;

namespace Shop.Domain.Modules.Payments;

public class PaymentGateway : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Name { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string ProviderType { get; private set; } = string.Empty; // e.g. "Zibal", "ZarinPal", "Mellat", "Saman", "Parsian", "Sadad", "AsanPardakht", "Custom"
    public string MerchantId { get; private set; } = string.Empty;
    public string? ApiKey { get; private set; }
    public string? TerminalId { get; private set; }
    public string? Username { get; private set; }
    public string? Password { get; private set; }
    public string? BaseUrl { get; private set; }
    public string? AdditionalSettingsJson { get; private set; }
    public bool IsSandbox { get; private set; } = false;
    public bool IsActive { get; private set; } = true;
    public bool IsDefault { get; private set; } = false;
    public int DisplayOrder { get; private set; } = 0;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private PaymentGateway() { }

    public static PaymentGateway Create(
        string name,
        string displayName,
        string providerType,
        string merchantId,
        string? description = null,
        string? apiKey = null,
        string? terminalId = null,
        string? username = null,
        string? password = null,
        string? baseUrl = null,
        string? additionalSettingsJson = null,
        bool isSandbox = false,
        bool isActive = true,
        bool isDefault = false,
        int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Gateway name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (string.IsNullOrWhiteSpace(providerType))
            throw new ArgumentException("Provider type is required.", nameof(providerType));

        return new PaymentGateway
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            DisplayName = displayName.Trim(),
            ProviderType = providerType.Trim(),
            MerchantId = merchantId?.Trim() ?? string.Empty,
            Description = description?.Trim() ?? string.Empty,
            ApiKey = apiKey?.Trim(),
            TerminalId = terminalId?.Trim(),
            Username = username?.Trim(),
            Password = password?.Trim(),
            BaseUrl = baseUrl?.Trim(),
            AdditionalSettingsJson = additionalSettingsJson,
            IsSandbox = isSandbox,
            IsActive = isActive,
            IsDefault = isDefault,
            DisplayOrder = displayOrder,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string displayName,
        string providerType,
        string merchantId,
        string? description,
        string? apiKey,
        string? terminalId,
        string? username,
        string? password,
        string? baseUrl,
        string? additionalSettingsJson,
        bool isSandbox,
        bool isActive,
        bool isDefault,
        int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (string.IsNullOrWhiteSpace(providerType))
            throw new ArgumentException("Provider type is required.", nameof(providerType));

        DisplayName = displayName.Trim();
        ProviderType = providerType.Trim();
        MerchantId = merchantId?.Trim() ?? string.Empty;
        Description = description?.Trim() ?? string.Empty;
        ApiKey = apiKey?.Trim();
        TerminalId = terminalId?.Trim();
        Username = username?.Trim();
        Password = password?.Trim();
        BaseUrl = baseUrl?.Trim();
        AdditionalSettingsJson = additionalSettingsJson;
        IsSandbox = isSandbox;
        IsActive = isActive;
        IsDefault = isDefault;
        DisplayOrder = displayOrder;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}
