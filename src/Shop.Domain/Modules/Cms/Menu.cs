using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cms;

public class Menu : Entity<Guid>, ISoftDeletable
{
    public string Code { get; private set; } = string.Empty; // e.g. main-nav, footer-quick-links, footer-support
    public string Title { get; private set; } = string.Empty;
    public string Language { get; private set; } = "fa";
    public bool IsActive { get; private set; } = true;

    private readonly List<MenuItem> _items = new();
    public IReadOnlyCollection<MenuItem> Items => _items.AsReadOnly();

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private Menu() { }

    public static Menu Create(string code, string title, string language = "fa", bool isActive = true)
    {
        return new Menu
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToLowerInvariant(),
            Title = title.Trim(),
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string title, bool isActive, string language)
    {
        Title = title.Trim();
        IsActive = isActive;
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public MenuItem AddItem(string title, string url, Guid? parentId = null, string? icon = null, string target = "_self", int displayOrder = 0)
    {
        var item = MenuItem.Create(Id, title, url, parentId, icon, target, displayOrder);
        _items.Add(item);
        UpdatedAtUtc = DateTime.UtcNow;
        return item;
    }

    public void RemoveItem(Guid itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item != null)
        {
            _items.Remove(item);
            UpdatedAtUtc = DateTime.UtcNow;
        }
    }
}

public class MenuItem : Entity<Guid>, ISoftDeletable
{
    public Guid MenuId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Url { get; private set; } = string.Empty;
    public string? Icon { get; private set; }
    public string Target { get; private set; } = "_self"; // _self, _blank
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Navigation properties
    public Menu Menu { get; private set; } = null!;
    public MenuItem? Parent { get; private set; }
    private readonly List<MenuItem> _children = new();
    public IReadOnlyCollection<MenuItem> Children => _children.AsReadOnly();

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private MenuItem() { }

    public static MenuItem Create(
        Guid menuId,
        string title,
        string url,
        Guid? parentId = null,
        string? icon = null,
        string target = "_self",
        int displayOrder = 0)
    {
        return new MenuItem
        {
            Id = Guid.NewGuid(),
            MenuId = menuId,
            ParentId = parentId,
            Title = title.Trim(),
            Url = url.Trim(),
            Icon = icon?.Trim(),
            Target = string.IsNullOrWhiteSpace(target) ? "_self" : target.Trim(),
            DisplayOrder = displayOrder,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string title,
        string url,
        Guid? parentId,
        string? icon,
        string target,
        int displayOrder,
        bool isActive)
    {
        Title = title.Trim();
        Url = url.Trim();
        ParentId = parentId;
        Icon = icon?.Trim();
        Target = string.IsNullOrWhiteSpace(target) ? "_self" : target.Trim();
        DisplayOrder = displayOrder;
        IsActive = isActive;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
