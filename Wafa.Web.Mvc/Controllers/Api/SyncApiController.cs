using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wafa.Core.Entities;
using Wafa.Data;

namespace Wafa.Web.Mvc.Controllers.Api;

[ApiController]
[Route("api/sync")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class SyncApiController : ControllerBase
{
    private readonly WafaDbContext _db;

    public SyncApiController(WafaDbContext db) => _db = db;

    public record SyncPayload(string EntityType, string EntityId, string PayloadJson);

    [HttpPost]
    public async Task<IActionResult> EnqueueBatch([FromBody] List<SyncPayload> items)
    {
        foreach (var item in items)
        {
            _db.SyncQueue.Add(new SyncQueueItem
            {
                EntityType = item.EntityType,
                EntityId = item.EntityId,
                PayloadJson = item.PayloadJson,
                IsSynced = true,
                CreatedAt = DateTime.UtcNow,
                SyncedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync();
        return Ok(new { syncedCount = items.Count, syncedAt = DateTime.UtcNow });
    }
}
