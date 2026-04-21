using GroceryReorderAssistant.Domain;

namespace GroceryReorderAssistant.Application;

public sealed record ReorderRequest(Guid UserId, string Prompt);

public sealed record ReorderParseResult(
    string Intent,
    int? RelativeDays,
    IReadOnlyList<string> RemoveTerms,
    IReadOnlyList<QuantityAdjustment> QuantityAdjustments);

public sealed record QuantityAdjustment(string ProductTerm, decimal Multiplier);

public sealed record ProductMatchResult(Product Product, string MatchType, decimal Score);

public interface IAiReorderParser
{
    Task<ReorderParseResult> ParseAsync(string prompt, CancellationToken cancellationToken);
}

public interface IProductMatcher
{
    Task<ProductMatchResult?> MatchAsync(string productTerm, CancellationToken cancellationToken);
}

public interface IReorderRepository
{
    Task<Order?> GetMostRecentOrderAsync(Guid userId, CancellationToken cancellationToken);
    Task<Order?> GetOrderNearDateAsync(Guid userId, DateTimeOffset targetDateUtc, CancellationToken cancellationToken);
    Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken);
    Task SaveDraftCartAsync(DraftCart draftCart, CancellationToken cancellationToken);
    Task SaveAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken);
}

public interface IReorderService
{
    Task<DraftCart> BuildDraftCartAsync(ReorderRequest request, CancellationToken cancellationToken);
}
