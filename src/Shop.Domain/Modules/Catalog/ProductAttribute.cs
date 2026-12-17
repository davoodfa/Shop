using Shop.Domain.Common;

namespace Shop.Domain.Modules.Catalog;

public enum AttributeUsageType
{
    Both = 0,
    Specification = 1,
    Variant = 2
}

public class ProductAttribute : Entity<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string Group { get; private set; } = "مشخصات کلی";
    public AttributeUsageType UsageType { get; private set; } = AttributeUsageType.Both;
    public int DisplayOrder { get; private set; } = 0;

    private readonly List<AttributeValue> _values = new();
    public IReadOnlyCollection<AttributeValue> Values => _values;

    private ProductAttribute() { }

    public static ProductAttribute Create(
        string name,
        string displayName,
        string? group = null,
        AttributeUsageType usageType = AttributeUsageType.Both,
        int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Attribute name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));

        return new ProductAttribute
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            DisplayName = displayName.Trim(),
            Group = string.IsNullOrWhiteSpace(group) ? "مشخصات کلی" : group.Trim(),
            UsageType = usageType,
            DisplayOrder = displayOrder
        };
    }

    public void Update(
        string name,
        string displayName,
        string? group = null,
        AttributeUsageType usageType = AttributeUsageType.Both,
        int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Attribute name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));

        Name = name.Trim();
        DisplayName = displayName.Trim();
        Group = string.IsNullOrWhiteSpace(group) ? "مشخصات کلی" : group.Trim();
        UsageType = usageType;
        DisplayOrder = displayOrder;
    }

    public AttributeValue AddValue(string value, int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value is required.", nameof(value));

        var existing = _values.FirstOrDefault(v => v.Value.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase));
        if (existing is not null) return existing;

        var val = new AttributeValue(Guid.NewGuid(), Id, value.Trim(), displayOrder);
        _values.Add(val);
        return val;
    }

    public void RemoveValue(Guid valueId)
    {
        var existing = _values.FirstOrDefault(v => v.Id == valueId);
        if (existing is not null)
        {
            _values.Remove(existing);
        }
    }
}

public class AttributeValue : Entity<Guid>
{
    public Guid AttributeId { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; } = 0;

    public ProductAttribute Attribute { get; private set; } = null!;

    private AttributeValue() { }

    public AttributeValue(Guid id, Guid attributeId, string value, int displayOrder = 0) : base(id)
    {
        AttributeId = attributeId;
        Value = value.Trim();
        DisplayOrder = displayOrder;
    }

    public void Update(string value, int displayOrder)
    {
        Value = value.Trim();
        DisplayOrder = displayOrder;
    }
}
