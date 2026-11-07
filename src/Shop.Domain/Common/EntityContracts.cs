namespace Shop.Domain.Common;

/// <summary>
/// Identifies the provenance and creator origin of an entity record.
/// </summary>
public enum DataOrigin
{
    System = 0,
    DemoSeed = 1,
    Administrator = 2,
    Customer = 3
}

/// <summary>
/// Marks an entity that tracks its origin and seed batch identity.
/// </summary>
public interface IProvenanceEntity
{
    DataOrigin DataOrigin { get; set; }
    Guid? SeedBatchId { get; set; }
    bool IsSystemProtected { get; set; }
}

/// <summary>
/// Marks an entity that tracks audit timestamps and authors.
/// </summary>
public interface IAuditableEntity
{
    DateTime CreatedAtUtc { get; set; }
    string? CreatedBy { get; set; }
    DateTime? LastModifiedAtUtc { get; set; }
    string? LastModifiedBy { get; set; }
}

/// <summary>
/// Marks an entity supporting soft-deletion.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAtUtc { get; set; }
    string? DeletedBy { get; set; }
}

/// <summary>
/// Marks an entity supporting optimistic concurrency control.
/// </summary>
public interface IConcurrencyToken
{
    byte[]? RowVersion { get; set; }
}
