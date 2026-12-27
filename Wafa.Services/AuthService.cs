using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Wafa.Core.Entities;
using Wafa.Data;

namespace Wafa.Services;

public interface IAuthService
{
    Task<User?> AuthenticateAsync(string username, string password);
    string GenerateJwtToken(User user, string jwtKey, string issuer, string audience);
}

public class AuthService : IAuthService
{
    private readonly WafaDbContext _db;

    public AuthService(WafaDbContext db)
    {
        _db = db;
    }

    public async Task<User?> AuthenticateAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username)) return null;
        string key = username.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.IsActive && (u.Username.ToLower() == key || (u.Email != null && u.Email.ToLower() == key)));
        if (user is null) return null;
        return PasswordHasher.VerifyPassword(password, user.PasswordHash, user.PasswordSalt) ? user : null;
    }

    public string GenerateJwtToken(User user, string jwtKey, string issuer, string audience)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email ?? $"{user.Username}@wafa.et"),
            new Claim("FullName", user.FullName),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
