using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;

namespace Wafa.Data;

public static class PasswordHasher
{
    public static (string Hash, string Salt) HashPassword(string password)
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        using var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, 100_000, HashAlgorithmName.SHA256);
        byte[] hashBytes = pbkdf2.GetBytes(32);
        return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
    }

    public static bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        byte[] saltBytes = Convert.FromBase64String(storedSalt);
        using var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, 100_000, HashAlgorithmName.SHA256);
        byte[] hashBytes = pbkdf2.GetBytes(32);
        return CryptographicOperations.FixedTimeEquals(hashBytes, Convert.FromBase64String(storedHash));
    }
}

public static class DbInitializer
{
    public static async Task InitializeAsync(WafaDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        // Safe schema upgrade for existing SQLite databases
        if (db.Database.IsSqlite())
        {
            await EnsureColumnAsync(db, "Users", "Email", "TEXT NULL");
            await EnsureColumnAsync(db, "Products", "UnitsPerBulkPackage", "INTEGER NOT NULL DEFAULT 1");
            await EnsureColumnAsync(db, "Products", "SellingUnitName", "TEXT NOT NULL DEFAULT 'Piece'");
            await EnsureColumnAsync(db, "PurchaseCostEntries", "UnitsPerBulkPackage", "INTEGER NOT NULL DEFAULT 1");
        }

        if (!await db.Users.AnyAsync())
        {
            var (ownerHash, ownerSalt) = PasswordHasher.HashPassword("Wafa@123");
            var (mgrHash, mgrSalt) = PasswordHasher.HashPassword("Manager@123");
            var (cashHash, cashSalt) = PasswordHasher.HashPassword("Cashier@123");

            db.Users.AddRange(
                new User { Username = "owner", Email = "owner@wafa.et", FullName = "Shop Owner", PasswordHash = ownerHash, PasswordSalt = ownerSalt, Role = UserRole.Owner },
                new User { Username = "manager", Email = "manager@wafa.et", FullName = "Store Manager", PasswordHash = mgrHash, PasswordSalt = mgrSalt, Role = UserRole.Manager },
                new User { Username = "cashier", Email = "cashier@wafa.et", FullName = "Front Cashier", PasswordHash = cashHash, PasswordSalt = cashSalt, Role = UserRole.Cashier }
            );
            await db.SaveChangesAsync();
        }
        else
        {
            var seeded = await db.Users.Where(u => u.Email == null).ToListAsync();
            foreach (var u in seeded)
            {
                u.Email = $"{u.Username.ToLowerInvariant()}@wafa.et";
            }
            if (seeded.Count > 0) await db.SaveChangesAsync();
        }

        if (!await db.Settings.AnyAsync())
        {
            db.Settings.AddRange(
                new Setting { Key = "ShopName", Value = "Wafa Family General Trading", Description = "Business display name" },
                new Setting { Key = "Currency", Value = "ETB", Description = "Default currency code" },
                new Setting { Key = "DefaultVatPercent", Value = "15", Description = "Default VAT percentage" },
                new Setting { Key = "EqubSavingPercent", Value = "15", Description = "Recommended daily Equb saving % of profit" },
                new Setting { Key = "ShopPhone", Value = "+251-911-000000", Description = "Printed on thermal receipts" },
                new Setting { Key = "ShopAddress", Value = "Addis Ababa, Ethiopia", Description = "Printed on thermal receipts" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Categories.AnyAsync())
        {
            var grains = new Category { Name = "Grains & Staples", Description = "Teff, flour, sugar, rice" };
            var beverages = new Category { Name = "Coffee & Beverages", Description = "Buna, tea, bottled drinks" };
            var household = new Category { Name = "Household & Hygiene", Description = "Soap, detergent, cooking oil" };
            db.Categories.AddRange(grains, beverages, household);
            await db.SaveChangesAsync();

            db.Products.AddRange(
                new Product
                {
                    Name = "Magna White Teff (50kg)",
                    Sku = "TEF-001",
                    Barcode = "690000000101",
                    CategoryId = grains.Id,
                    BuyingUnit = BuyingUnit.Bag,
                    BuyingPrice = 5200m,
                    CostPerUnit = 5450m,
                    RecommendedSellingPrice = 6267.50m,
                    SellingPrice = 6300m,
                    VatPercentage = 0m,
                    ProfitPercentage = 15m,
                    CurrentStock = 18m,
                    MinimumStockLevel = 5m
                },
                new Product
                {
                    Name = "Yirgacheffe Roasted Coffee (1kg)",
                    Sku = "COF-002",
                    Barcode = "690000000102",
                    CategoryId = beverages.Id,
                    BuyingUnit = BuyingUnit.Kg,
                    BuyingPrice = 680m,
                    CostPerUnit = 720m,
                    RecommendedSellingPrice = 993.60m,
                    SellingPrice = 1000m,
                    VatPercentage = 15m,
                    ProfitPercentage = 20m,
                    CurrentStock = 24m,
                    MinimumStockLevel = 8m
                },
                new Product
                {
                    Name = "Sunflower Cooking Oil (5L)",
                    Sku = "OIL-003",
                    Barcode = "690000000103",
                    CategoryId = household.Id,
                    BuyingUnit = BuyingUnit.Liter,
                    BuyingPrice = 920m,
                    CostPerUnit = 975m,
                    RecommendedSellingPrice = 1345.50m,
                    SellingPrice = 1350m,
                    VatPercentage = 15m,
                    ProfitPercentage = 20m,
                    CurrentStock = 4m, // Intentionally low stock to showcase alert
                    MinimumStockLevel = 6m
                },
                new Product
                {
                    Name = "Refined Sugar (1kg Pack)",
                    Sku = "SUG-004",
                    Barcode = "690000000104",
                    CategoryId = grains.Id,
                    BuyingUnit = BuyingUnit.Pack,
                    BuyingPrice = 115m,
                    CostPerUnit = 125m,
                    RecommendedSellingPrice = 172.50m,
                    SellingPrice = 175m,
                    VatPercentage = 15m,
                    ProfitPercentage = 20m,
                    CurrentStock = 60m,
                    MinimumStockLevel = 15m
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Customers.AnyAsync())
        {
            var abebe = new Customer
            {
                FullName = "Abebe Kebede",
                Phone = "+251911223344",
                Address = "Bole Sub-City",
                CreditLimit = 15000m,
                CurrentBalance = 2400m,
                DefaultDueDays = 14
            };
            var fatuma = new Customer
            {
                FullName = "Fatuma Hassan",
                Phone = "+251922334455",
                Address = "Merkato",
                CreditLimit = 20000m,
                CurrentBalance = 0m,
                DefaultDueDays = 14
            };
            db.Customers.AddRange(abebe, fatuma);
            await db.SaveChangesAsync();

            // Seed an overdue credit transaction for Abebe so overdue alerts work out of the box
            db.CreditTransactions.Add(new CreditTransaction
            {
                CustomerId = abebe.Id,
                TransactionType = CreditTransactionType.Debt,
                Amount = 2400m,
                BalanceAfter = 2400m,
                DueDate = DateTime.UtcNow.AddDays(-3),
                IsSettled = false,
                Notes = "Initial credit balance"
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureColumnAsync(WafaDbContext db, string table, string column, string definition)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync($"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {definition};");
        }
        catch
        {
            // Column already exists
        }
    }
}
