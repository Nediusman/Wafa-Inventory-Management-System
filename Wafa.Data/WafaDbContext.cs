using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;

namespace Wafa.Data;

public class WafaDbContext : DbContext
{
    public WafaDbContext(DbContextOptions<WafaDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<PurchaseCostEntry> PurchaseCostEntries => Set<PurchaseCostEntry>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<SyncQueueItem> SyncQueue => Set<SyncQueueItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<Setting>()
            .HasIndex(s => s.Key)
            .IsUnique();

        modelBuilder.Entity<Sale>()
            .HasIndex(s => s.ReceiptNumber)
            .IsUnique();

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(p => p.BuyingPrice).HasPrecision(18, 2);
            entity.Property(p => p.CostPerUnit).HasPrecision(18, 2);
            entity.Property(p => p.RecommendedSellingPrice).HasPrecision(18, 2);
            entity.Property(p => p.SellingPrice).HasPrecision(18, 2);
            entity.Property(p => p.VatPercentage).HasPrecision(5, 2);
            entity.Property(p => p.ProfitPercentage).HasPrecision(5, 2);
            entity.Property(p => p.CurrentStock).HasPrecision(18, 2);
            entity.Property(p => p.MinimumStockLevel).HasPrecision(18, 2);
        });

        modelBuilder.Entity<SaleItem>()
            .HasOne(si => si.Sale)
            .WithMany(s => s.Items)
            .HasForeignKey(si => si.SaleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CreditTransaction>()
            .HasOne(ct => ct.Customer)
            .WithMany(c => c.CreditTransactions)
            .HasForeignKey(ct => ct.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
