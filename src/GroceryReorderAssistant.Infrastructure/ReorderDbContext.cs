using GroceryReorderAssistant.Domain;
using Microsoft.EntityFrameworkCore;

namespace GroceryReorderAssistant.Infrastructure;

public sealed class ReorderDbContext(DbContextOptions<ReorderDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<RecurringItem> RecurringItems => Set<RecurringItem>();
    public DbSet<DraftCart> DraftCarts => Set<DraftCart>();
    public DbSet<DraftCartItem> DraftCartItems => Set<DraftCartItem>();
    public DbSet<SubstitutionPreference> SubstitutionPreferences => Set<SubstitutionPreference>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        modelBuilder.Entity<Order>().HasMany(o => o.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId);
        modelBuilder.Entity<DraftCart>().HasMany(d => d.Items).WithOne(i => i.DraftCart).HasForeignKey(i => i.DraftCartId);
    }
}
