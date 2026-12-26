using Microsoft.AspNetCore.Mvc;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IConfiguration _config;

    public AuthApiController(IAuthService authService, IConfiguration config)
    {
        _authService = authService;
        _config = config;
    }

    public record LoginRequest(string Username, string Password);

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _authService.AuthenticateAsync(request.Username, request.Password);
        if (user is null) return Unauthorized(new { message = "Invalid credentials" });

        var token = _authService.GenerateJwtToken(
            user,
            _config["Jwt:Key"]!,
            _config["Jwt:Issuer"]!,
            _config["Jwt:Audience"]!);

        return Ok(new
        {
            token,
            user = new { user.Id, user.Username, user.FullName, Role = user.Role.ToString() }
        });
    }
}
