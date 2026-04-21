namespace GroceryReorderAssistant.Domain;

public enum OrderStatus
{
    Submitted = 0,
    Delivered = 1,
    Cancelled = 2
}

public sealed class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Size { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public DateTimeOffset OrderedAtUtc { get; set; }
    public OrderStatus Status { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}

public sealed class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class RecurringItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public string Frequency { get; set; } = "Weekly";
    public bool IsEnabled { get; set; } = true;
}

public sealed class DraftCart
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string SourceRequest { get; set; } = string.Empty;
    public bool IsConfirmed { get; set; }
    public List<DraftCartItem> Items { get; set; } = [];
}

public sealed class DraftCartItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DraftCartId { get; set; }
    public DraftCart? DraftCart { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public string MatchType { get; set; } = "Exact";
}

public sealed class SubstitutionPreference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid? PreferredSubstituteProductId { get; set; }
    public Product? PreferredSubstituteProduct { get; set; }
    public bool AllowAnySubstitute { get; set; }
}

public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
