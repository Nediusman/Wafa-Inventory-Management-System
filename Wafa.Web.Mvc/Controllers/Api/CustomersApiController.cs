using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wafa.Data;
using Wafa.Services;

namespace Wafa.Web.Mvc.Controllers.Api;

[ApiController]
[Route("api/customers")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class CustomersApiController : ControllerBase
{
    private readonly WafaDbContext _db;
    private readonly ICreditService _creditService;

    public CustomersApiController(WafaDbContext db, ICreditService creditService)
    {
        _db = db;
        _creditService = creditService;
    }

    public record PaymentInput(decimal Amount, string? Notes);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var customers = (await _db.Customers
            .Select(c => new { c.Id, c.FullName, c.Phone, c.CreditLimit, c.CurrentBalance })
            .ToListAsync())
            .OrderByDescending(c => c.CurrentBalance)
            .ToList();
        return Ok(customers);
    }

    [HttpPost("{id:int}/payments")]
    public async Task<IActionResult> RecordPayment(int id, [FromBody] PaymentInput input)
    {
        var tx = await _creditService.RecordPaymentAsync(id, input.Amount, input.Notes);
        return Ok(new { tx.Id, tx.Amount, tx.BalanceAfter, tx.CreatedAt });
    }
}
