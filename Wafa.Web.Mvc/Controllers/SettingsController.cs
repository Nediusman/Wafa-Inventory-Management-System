using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Data;

namespace Wafa.Web.Mvc.Controllers;

[Authorize(Roles = "Owner")]
public class SettingsController : Controller
{
    private readonly WafaDbContext _db;
    private readonly IConfiguration _config;

    public SettingsController(WafaDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var settings = await _db.Settings.OrderBy(s => s.Key).ToListAsync();
        return View(settings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(Dictionary<string, string> values)
    {
        var settings = await _db.Settings.ToListAsync();
        foreach (var setting in settings)
        {
            if (values.TryGetValue(setting.Key, out var newVal))
            {
                setting.Value = newVal;
            }
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Shop settings updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult DownloadBackup()
    {
        var provider = _config["DatabaseProvider"] ?? "Sqlite";
        if (!provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Direct file backup is only supported for SQLite mode.";
            return RedirectToAction(nameof(Index));
        }

        var dbPath = Path.Combine(Directory.GetCurrentDirectory(), "wafa_inventory.db");
        if (!System.IO.File.Exists(dbPath))
        {
            TempData["Error"] = "SQLite database file not found.";
            return RedirectToAction(nameof(Index));
        }

        var bytes = System.IO.File.ReadAllBytes(dbPath);
        return File(bytes, "application/octet-stream", $"wafa_backup_{DateTime.UtcNow:yyyyMMdd_HHmm}.db");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreBackup(IFormFile? backupFile)
    {
        var provider = _config["DatabaseProvider"] ?? "Sqlite";
        if (!provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Direct file restore is only supported for SQLite mode.";
            return RedirectToAction(nameof(Index));
        }

        if (backupFile == null || backupFile.Length == 0)
        {
            TempData["Error"] = "Please select a valid .db backup file.";
            return RedirectToAction(nameof(Index));
        }

        var dbPath = Path.Combine(Directory.GetCurrentDirectory(), "wafa_inventory.db");
        await using (var stream = new FileStream(dbPath, FileMode.Create))
        {
            await backupFile.CopyToAsync(stream);
        }

        TempData["Success"] = "Database backup restored successfully.";
        return RedirectToAction(nameof(Index));
    }
}
