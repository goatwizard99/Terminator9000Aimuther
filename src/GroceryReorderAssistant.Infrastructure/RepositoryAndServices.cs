using Microsoft.Extensions.DependencyInjection;
using GroceryReorderAssistant.Application;
using GroceryReorderAssistant.Domain;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GroceryReorderAssistant.Infrastructure;

public sealed class EfReorderRepository(ReorderDbContext dbContext) : IReorderRepository
{
    public async Task<Order?> GetMostRecentOrderAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Order?> GetOrderNearDateAsync(Guid userId, DateTimeOffset targetDateUtc, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .Where(o => o.UserId == userId)
            .OrderBy(o => Math.Abs((o.OrderedAtUtc - targetDateUtc).TotalDays))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Products.Where(p => p.IsActive).ToListAsync(cancellationToken);
    }

    public async Task SaveDraftCartAsync(DraftCart draftCart, CancellationToken cancellationToken)
    {
        dbContext.DraftCarts.Add(draftCart);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken)
    {
        dbContext.AuditLogs.Add(auditLog);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class JsonOnlyAiReorderParser : IAiReorderParser
{
    public Task<ReorderParseResult> ParseAsync(string prompt, CancellationToken cancellationToken)
    {
        // MVP parser contract: AI output must be structured JSON only.
        // This stub enforces JSON schema-like shape and can be replaced by provider API integration.
        // Example accepted JSON:
        // {"intent":"reorder","relativeDays":14,"removeTerms":["chips"],"quantityAdjustments":[{"productTerm":"yogurt","multiplier":2}]}
        using var document = JsonDocument.Parse(prompt);
        var root = document.RootElement;

        var intent = root.GetProperty("intent").GetString() ?? "reorder";
        var relativeDays = root.TryGetProperty("relativeDays", out var daysProp) ? daysProp.GetInt32() : (int?)null;

        var removeTerms = root.TryGetProperty("removeTerms", out var removeProp)
            ? removeProp.EnumerateArray().Select(x => x.GetString() ?? string.Empty).Where(x => !string.IsNullOrWhiteSpace(x)).ToArray()
            : [];

        var adjustments = new List<QuantityAdjustment>();
        if (root.TryGetProperty("quantityAdjustments", out var adjustmentsProp))
        {
            foreach (var item in adjustmentsProp.EnumerateArray())
            {
                adjustments.Add(new QuantityAdjustment(
                    item.GetProperty("productTerm").GetString() ?? string.Empty,
                    item.GetProperty("multiplier").GetDecimal()));
            }
        }

        return Task.FromResult(new ReorderParseResult(intent, relativeDays, removeTerms, adjustments));
    }
}

public sealed class ProductMatcher(ReorderDbContext dbContext) : IProductMatcher
{
    public async Task<ProductMatchResult?> MatchAsync(string productTerm, CancellationToken cancellationToken)
    {
        var products = await dbContext.Products.Where(p => p.IsActive).ToListAsync(cancellationToken);
        var exact = products.FirstOrDefault(p => p.Name.Equals(productTerm, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return new ProductMatchResult(exact, "Exact", 1m);
        }

        var fuzzy = products
            .Select(p => new { Product = p, Score = Similarity(p.Name, productTerm) })
            .Where(x => x.Score >= 0.45m)
            .OrderByDescending(x => x.Score)
            .FirstOrDefault();

        return fuzzy is null ? null : new ProductMatchResult(fuzzy.Product, "Fuzzy", fuzzy.Score);
    }

    private static decimal Similarity(string source, string target)
    {
        var s = source.ToLowerInvariant();
        var t = target.ToLowerInvariant();
        if (s.Contains(t) || t.Contains(s))
        {
            return 0.8m;
        }

        var intersect = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Intersect(t.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Count();
        var union = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Union(t.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Count();
        return union == 0 ? 0 : (decimal)intersect / union;
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddReorderInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ReorderDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IReorderRepository, EfReorderRepository>();
        services.AddScoped<IAiReorderParser, JsonOnlyAiReorderParser>();
        services.AddScoped<IProductMatcher, ProductMatcher>();
        return services;
    }
}
