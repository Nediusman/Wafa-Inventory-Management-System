using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Core.Entities;
using Wafa.Core.Enums;
using Wafa.Data;

namespace Wafa.Web.Mvc.Controllers;

[Authorize(Roles = "Owner")]
public class UsersController : Controller
{
    private readonly WafaDbContext _db;

    public UsersController(WafaDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var users = await _db.Users.OrderBy(u => u.Role).ThenBy(u => u.Username).ToListAsync();
        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string username, string? email, string fullName, string password, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "Username, full name, and password are required.";
            return RedirectToAction(nameof(Index));
        }

        string cleanUser = username.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Username.ToLower() == cleanUser))
        {
            TempData["Error"] = $"Username '{username.Trim()}' already exists.";
            return RedirectToAction(nameof(Index));
        }

        string finalEmail = string.IsNullOrWhiteSpace(email) ? $"{cleanUser}@wafa.et" : email.Trim();
        var (hash, salt) = PasswordHasher.HashPassword(password);
        _db.Users.Add(new User
        {
            Username = username.Trim(),
            Email = finalEmail,
            FullName = fullName.Trim(),
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = $"User '{username.Trim()}' ({role}) created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == id)
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Users.FindAsync(id);
        if (user != null)
        {
            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"User '{user.Username}' is now {(user.IsActive ? "Active" : "Disabled")}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
        {
            TempData["Error"] = "Password must be at least 4 characters.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Users.FindAsync(id);
        if (user != null)
        {
            var (hash, salt) = PasswordHasher.HashPassword(newPassword);
            user.PasswordHash = hash;
            user.PasswordSalt = salt;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Password updated for '{user.Username}'.";
        }
        return RedirectToAction(nameof(Index));
    }
}
