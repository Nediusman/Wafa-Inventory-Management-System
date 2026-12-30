using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers;

[Authorize]
public class CustomersController : Controller
{
    private readonly WafaDbContext _db;
    private readonly ICreditService _creditService;

    public CustomersController(WafaDbContext db, ICreditService creditService)
    {
        _db = db;
        _creditService = creditService;
    }

    public async Task<IActionResult> Index()
    {
        var customers = (await _db.Customers.ToListAsync())
            .OrderByDescending(c => c.CurrentBalance)
            .ThenBy(c => c.FullName)
            .ToList();
        return View(customers);
    }

    [HttpGet]
    public IActionResult Create() => View(new Customer { CreditLimit = 10000m, DefaultDueDays = 14 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer customer)
    {
        if (!ModelState.IsValid) return View(customer);
        customer.CreatedAt = DateTime.UtcNow;
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public record QuickCustomerInput(string FullName, string? Phone, decimal CreditLimit);

    [HttpPost]
    public async Task<IActionResult> QuickCreate([FromBody] QuickCustomerInput input)
    {
        if (string.IsNullOrWhiteSpace(input.FullName))
            return BadRequest(new { message = "Customer name is required." });

        var customer = new Customer
        {
            FullName = input.FullName.Trim(),
            Phone = input.Phone?.Trim(),
            CreditLimit = input.CreditLimit > 0 ? input.CreditLimit : 10000m,
            DefaultDueDays = 14,
            CreatedAt = DateTime.UtcNow
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return Json(new { customer.Id, customer.FullName, customer.CurrentBalance, customer.CreditLimit });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var customer = await _db.Customers
            .Include(c => c.CreditTransactions.OrderByDescending(t => t.CreatedAt))
            .FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null) return NotFound();
        return View(customer);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment(int customerId, decimal amount, string? notes)
    {
        try
        {
            await _creditService.RecordPaymentAsync(customerId, amount, notes);
            TempData["Success"] = $"Payment of {amount:N2} ETB recorded.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id = customerId });
    }

    public record QuickPaymentInput(int CustomerId, decimal Amount, string? Notes);

    [HttpPost]
    public async Task<IActionResult> RecordPaymentJson([FromBody] QuickPaymentInput input)
    {
        try
        {
            var tx = await _creditService.RecordPaymentAsync(input.CustomerId, input.Amount, input.Notes);
            return Json(new { success = true, customerId = input.CustomerId, balanceAfter = tx.BalanceAfter });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOverdue()
    {
        int count = await _creditService.CheckOverdueCreditsAsync();
        TempData["Success"] = $"Overdue check completed. {count} customer(s) have overdue balances.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null) return RedirectToAction(nameof(Index));

        if (customer.CurrentBalance > 0)
        {
            TempData["Error"] = $"Cannot remove '{customer.FullName}' while they still owe {customer.CurrentBalance:N2} ETB.";
            return RedirectToAction(nameof(Index));
        }

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Customer '{customer.FullName}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
