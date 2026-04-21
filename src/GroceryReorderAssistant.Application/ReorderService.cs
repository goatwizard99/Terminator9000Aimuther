using GroceryReorderAssistant.Domain;

namespace GroceryReorderAssistant.Application;

public sealed class ReorderService(
    IAiReorderParser aiReorderParser,
    IProductMatcher productMatcher,
    IReorderRepository reorderRepository) : IReorderService
{
    public async Task<DraftCart> BuildDraftCartAsync(ReorderRequest request, CancellationToken cancellationToken)
    {
        var parseResult = await aiReorderParser.ParseAsync(request.Prompt, cancellationToken);

        var anchorOrder = parseResult.RelativeDays.HasValue
            ? await reorderRepository.GetOrderNearDateAsync(request.UserId, DateTimeOffset.UtcNow.AddDays(-parseResult.RelativeDays.Value), cancellationToken)
            : await reorderRepository.GetMostRecentOrderAsync(request.UserId, cancellationToken);

        if (anchorOrder is null)
        {
            throw new InvalidOperationException("No prior order found for user.");
        }

        var removeTerms = parseResult.RemoveTerms.Select(t => t.ToLowerInvariant()).ToHashSet();
        var draft = new DraftCart
        {
            UserId = request.UserId,
            SourceRequest = request.Prompt,
            Items = []
        };

        foreach (var item in anchorOrder.Items)
        {
            var productName = item.Product?.Name ?? string.Empty;
            if (removeTerms.Contains(productName.ToLowerInvariant()))
            {
                continue;
            }

            var adjustment = parseResult.QuantityAdjustments.FirstOrDefault(a => productName.Contains(a.ProductTerm, StringComparison.OrdinalIgnoreCase));
            var quantity = item.Quantity * (adjustment?.Multiplier ?? 1m);

            draft.Items.Add(new DraftCartItem
            {
                DraftCartId = draft.Id,
                ProductId = item.ProductId,
                Quantity = quantity,
                MatchType = "FromHistory"
            });
        }

        foreach (var unmatchedTerm in parseResult.QuantityAdjustments.Select(x => x.ProductTerm))
        {
            var hasExisting = anchorOrder.Items.Any(i => (i.Product?.Name ?? string.Empty).Contains(unmatchedTerm, StringComparison.OrdinalIgnoreCase));
            if (hasExisting)
            {
                continue;
            }

            var matchedProduct = await productMatcher.MatchAsync(unmatchedTerm, cancellationToken);
            if (matchedProduct is null)
            {
                continue;
            }

            var quantityAdjustment = parseResult.QuantityAdjustments.First(x => x.ProductTerm == unmatchedTerm);
            draft.Items.Add(new DraftCartItem
            {
                DraftCartId = draft.Id,
                ProductId = matchedProduct.Product.Id,
                Quantity = quantityAdjustment.Multiplier,
                MatchType = matchedProduct.MatchType
            });
        }

        await reorderRepository.SaveDraftCartAsync(draft, cancellationToken);
        await reorderRepository.SaveAuditLogAsync(new AuditLog
        {
            UserId = request.UserId,
            EventType = "DraftCartBuilt",
            PayloadJson = System.Text.Json.JsonSerializer.Serialize(parseResult)
        }, cancellationToken);

        return draft;
    }
}
