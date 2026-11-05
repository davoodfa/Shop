namespace Shop.Domain.Common;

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
