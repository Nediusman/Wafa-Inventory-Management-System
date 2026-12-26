using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Data;

namespace Wafa.Web.Mvc.Controllers;

[Authorize(Roles = "Owner,Manager")]
public class CategoriesController : Controller
{
    private readonly WafaDbContext _db;

    public CategoriesController(WafaDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var categories = await _db.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(categories);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Category name is required.";
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Add(new Category { Name = name.Trim(), Description = description?.Trim() });
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category '{name.Trim()}' added.";
        return RedirectToAction(nameof(Index));
    }

    public record QuickCategoryInput(string Name, string? Description);

    [HttpPost]
    public async Task<IActionResult> QuickCreate([FromBody] QuickCategoryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            return BadRequest(new { message = "Category name is required." });

        var cat = new Category { Name = input.Name.Trim(), Description = input.Description?.Trim() };
        _db.Categories.Add(cat);
        await _db.SaveChangesAsync();
        return Json(new { cat.Id, cat.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var cat = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
        if (cat == null) return RedirectToAction(nameof(Index));

        if (cat.Products.Any(p => p.IsActive))
        {
            TempData["Error"] = $"Cannot delete '{cat.Name}' because it has active products.";
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category '{cat.Name}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
