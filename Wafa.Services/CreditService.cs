using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;
using Wafa.Core.Events;
using Wafa.Data;

namespace Wafa.Services;

public interface ICreditService
{
    Task<CreditTransaction> RecordDebtAsync(int customerId, decimal amount, int? saleId = null, DateTime? dueDate = null, string? notes = null);
    Task<CreditTransaction> RecordPaymentAsync(int customerId, decimal amount, string? notes = null);
    Task<int> CheckOverdueCreditsAsync();
}

public class CreditService : ICreditService
{
    private readonly WafaDbContext _db;
    private readonly IEventBus _eventBus;

    public CreditService(WafaDbContext db, IEventBus eventBus)
    {
        _db = db;
        _eventBus = eventBus;
    }

    public async Task<CreditTransaction> RecordDebtAsync(int customerId, decimal amount, int? saleId = null, DateTime? dueDate = null, string? notes = null)
    {
        if (amount <= 0) throw new ArgumentException("Debt amount must be positive.", nameof(amount));

        var customer = await _db.Customers.FindAsync(customerId)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        if (customer.CurrentBalance + amount > customer.CreditLimit)
        {
            throw new InvalidOperationException($"Credit limit exceeded for {customer.FullName}. Limit: {customer.CreditLimit:N2}, New balance would be: {(customer.CurrentBalance + amount):N2}.");
        }

        customer.CurrentBalance += amount;

        var tx = new CreditTransaction
        {
            CustomerId = customerId,
            SaleId = saleId,
            TransactionType = CreditTransactionType.Debt,
            Amount = amount,
            BalanceAfter = customer.CurrentBalance,
            DueDate = dueDate ?? DateTime.UtcNow.AddDays(customer.DefaultDueDays),
            IsSettled = false,
            Notes = notes ?? "Credit sale",
            CreatedAt = DateTime.UtcNow
        };

        _db.CreditTransactions.Add(tx);
        await _db.SaveChangesAsync();
        return tx;
    }

    public async Task<CreditTransaction> RecordPaymentAsync(int customerId, decimal amount, string? notes = null)
    {
        if (amount <= 0) throw new ArgumentException("Payment amount must be positive.", nameof(amount));

        var customer = await _db.Customers.FindAsync(customerId)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        decimal applied = Math.Min(amount, customer.CurrentBalance);
        customer.CurrentBalance = Math.Max(0m, customer.CurrentBalance - amount);

        var tx = new CreditTransaction
        {
            CustomerId = customerId,
            TransactionType = CreditTransactionType.Payment,
            Amount = applied > 0 ? applied : amount,
            BalanceAfter = customer.CurrentBalance,
            IsSettled = true,
            Notes = notes ?? (customer.CurrentBalance == 0 ? "Full payment" : "Partial payment"),
            CreatedAt = DateTime.UtcNow
        };

        _db.CreditTransactions.Add(tx);

        if (customer.CurrentBalance == 0)
        {
            var openDebts = await _db.CreditTransactions
                .Where(c => c.CustomerId == customerId && c.TransactionType == CreditTransactionType.Debt && !c.IsSettled)
                .ToListAsync();
            foreach (var d in openDebts)
            {
                d.IsSettled = true;
            }
        }

        await _db.SaveChangesAsync();
        return tx;
    }

    public async Task<int> CheckOverdueCreditsAsync()
    {
        var now = DateTime.UtcNow;
        var overdueCustomers = await _db.Customers
            .Where(c => c.CurrentBalance > 0)
            .Select(c => new
            {
                Customer = c,
                EarliestOverdue = c.CreditTransactions
                    .Where(t => t.TransactionType == CreditTransactionType.Debt && !t.IsSettled && t.DueDate.HasValue && t.DueDate.Value < now)
                    .OrderBy(t => t.DueDate)
                    .FirstOrDefault()
            })
            .Where(x => x.EarliestOverdue != null)
            .ToListAsync();

        foreach (var item in overdueCustomers)
        {
            var due = item.EarliestOverdue!.DueDate!.Value;
            int days = Math.Max(1, (int)(now - due).TotalDays);
            _eventBus.Publish(this, new CreditOverdueEventArgs
            {
                CustomerId = item.Customer.Id,
                CustomerName = item.Customer.FullName,
                Phone = item.Customer.Phone,
                OverdueAmount = item.Customer.CurrentBalance,
                DueDate = due,
                DaysOverdue = days
            });
        }

        return overdueCustomers.Count;
    }
}
