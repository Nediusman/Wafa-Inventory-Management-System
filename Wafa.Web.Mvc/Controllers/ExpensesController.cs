using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Data;

namespace Wafa.Web.Mvc.Controllers;

[Authorize(Roles = "Owner,Manager")]
public class ExpensesController : Controller
{
    private readonly WafaDbContext _db;

    public ExpensesController(WafaDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var expenses = await _db.Expenses
            .OrderByDescending(e => e.ExpenseDate)
            .Take(100)
            .ToListAsync();
        ViewBag.TotalMonth = expenses
            .Where(e => e.ExpenseDate >= new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc))
            .Sum(e => e.Amount);
        return View(expenses);
    }

    [HttpGet]
    public IActionResult Create() => View(new Expense { ExpenseDate = DateTime.UtcNow });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Expense expense)
    {
        if (!ModelState.IsValid) return View(expense);
        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Expense recorded.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var exp = await _db.Expenses.FindAsync(id);
        if (exp != null)
        {
            _db.Expenses.Remove(exp);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
