using Drivephile_API.Common.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Drivephile_API.Modules.Users;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/admin/login-activity")]
public class LoginActivityController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<FailedLoginSummary>>> List(
        [FromQuery] int hours = 24, CancellationToken cancellationToken = default)
    {
        if (hours is < 1 or > 168)
            return BadRequest("Hours must be between 1 and 168.");

        var cutoff = DateTime.UtcNow.AddHours(-hours);
        var summaries = await db.failedLoginAttempts
            .Where(a => a.AttemptedAt >= cutoff)
            .GroupBy(a => a.UserId)
            .Where(attempts => attempts.Count() >= 2)
            .Select(attempts => new FailedLoginSummary(
                attempts.Key, attempts.Count(), attempts.Max(a => a.AttemptedAt)))
            .OrderByDescending(summary => summary.Count)
            .ThenByDescending(summary => summary.LastAttemptAt)
            .ThenBy(summary => summary.UserId)
            .Take(100)
            .ToListAsync(cancellationToken);

        return Ok(summaries);
    }
}

public record FailedLoginSummary(Guid UserId, int Count, DateTime LastAttemptAt);
