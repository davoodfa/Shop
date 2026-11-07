using Shop.Domain.Common;

namespace Shop.Domain.Modules.Inventory;

public class Warehouse : Entity<Guid>, IAuditableEntity, ISoftDeletable, IProvenanceEntity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Address { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDefault { get; private set; } = false;

    // Provenance
    public DataOrigin DataOrigin { get; set; } = DataOrigin.Administrator;
    public Guid? SeedBatchId { get; set; }
    public bool IsSystemProtected { get; set; } = false;

    public void SetProvenance(DataOrigin origin, Guid? seedBatchId = null, bool isProtected = false)
    {
        DataOrigin = origin;
        SeedBatchId = seedBatchId;
        IsSystemProtected = isProtected;
    }

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private Warehouse() { }

    public static Warehouse Create(string code, string name, string? address = null, bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Warehouse code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Warehouse name is required.", nameof(name));

        return new Warehouse
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Address = address?.Trim(),
            IsActive = true,
            IsDefault = isDefault,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string code, string name, string? address, bool isDefault, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Warehouse code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Warehouse name is required.", nameof(name));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Address = address?.Trim();
        IsDefault = isDefault;
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}
