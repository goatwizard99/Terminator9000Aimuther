using Xunit;
using GroceryReorderAssistant.Application;
using GroceryReorderAssistant.Domain;

namespace GroceryReorderAssistant.Tests;

public sealed class ReorderServiceTests
{
    [Fact]
    public async Task BuildDraftCartAsync_RemovesAndScalesItems_FromPromptJson()
    {
        var userId = Guid.NewGuid();
        var parser = new FakeParser(new ReorderParseResult(
            "reorder",
            14,
            ["chips"],
            [new QuantityAdjustment("yogurt", 2m)]));

        var yogurt = new Product { Id = Guid.NewGuid(), Name = "Greek yogurt" };
        var chips = new Product { Id = Guid.NewGuid(), Name = "Potato chips" };

        var repo = new FakeRepo(new Order
        {
            UserId = userId,
            OrderedAtUtc = DateTimeOffset.UtcNow.AddDays(-13),
            Items =
            [
                new OrderItem { ProductId = yogurt.Id, Product = yogurt, Quantity = 1m },
                new OrderItem { ProductId = chips.Id, Product = chips, Quantity = 1m }
            ]
        });

        var service = new ReorderService(parser, new FakeMatcher(), repo);

        var draft = await service.BuildDraftCartAsync(new ReorderRequest(userId, "{}"), CancellationToken.None);

        Assert.Single(draft.Items);
        Assert.Equal(2m, draft.Items[0].Quantity);
    }

    private sealed class FakeParser(ReorderParseResult result) : IAiReorderParser
    {
        public Task<ReorderParseResult> ParseAsync(string prompt, CancellationToken cancellationToken) => Task.FromResult(result);
    }

    private sealed class FakeMatcher : IProductMatcher
    {
        public Task<ProductMatchResult?> MatchAsync(string productTerm, CancellationToken cancellationToken) => Task.FromResult<ProductMatchResult?>(null);
    }

    private sealed class FakeRepo(Order order) : IReorderRepository
    {
        public Task<Order?> GetMostRecentOrderAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult<Order?>(order);
        public Task<Order?> GetOrderNearDateAsync(Guid userId, DateTimeOffset targetDateUtc, CancellationToken cancellationToken) => Task.FromResult<Order?>(order);
        public Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Product>>([]);
        public Task SaveDraftCartAsync(DraftCart draftCart, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task SaveAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
