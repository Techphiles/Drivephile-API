using Drivephile_API.Common.Auth;
using Drivephile_API.Common.Data;
using Drivephile_API.Modules.Groups.Drivephile_API.Modules.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Drivephile_API.Modules.Groups;

[Authorize]
[ApiController]
[Route("api/groups/{groupId:guid}/messages")]
public class GroupMessagesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<MessageDto>>> List(
        Guid groupId, [FromQuery] int offset = 0, [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (offset < 0 || limit is < 1 or > 100)
            return BadRequest("Invalid pagination.");

        var userId = User.GetUserId();
        if (!await db.groupMembers.AnyAsync(
            m => m.GroupId == groupId && m.UserId == userId, cancellationToken))
            return NotFound();

        return Ok(await db.groupMessages
            .Where(m => m.GroupId == groupId &&
                db.groupMembers.Any(member => member.GroupId == groupId && member.UserId == userId &&
                    member.JoinedAt <= m.SentAt) &&
                db.groupKeys.Any(k => k.GroupId == groupId && k.UserId == userId && k.Epoch == m.Epoch))
            .OrderByDescending(m => m.SentAt)
            .ThenByDescending(m => m.Id)
            .Skip(offset)
            .Take(limit)
            .Select(m => new MessageDto(m.Id, m.SenderId, m.Epoch, m.Nonce, m.Ciphertext, m.Signature, m.SentAt))
            .ToListAsync(cancellationToken));
    }

    [HttpPost]
    [RequestSizeLimit(100_000)]
    public async Task<ActionResult<MessageDto>> Send(
        Guid groupId, SendMessageRequest request, CancellationToken cancellationToken)
    {
        if (request.Epoch < 1 || request.Nonce.Length != 24 ||
            request.Ciphertext.Length is < 16 or > 65_536 || request.Signature.Length != 64)
            return BadRequest("Invalid encrypted message.");

        var userId = User.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var locked = await db.groups
            .Where(g => g.Id == groupId && g.CurrentEpoch == request.Epoch && !g.NeedsRotation &&
                db.groupMembers.Any(m => m.GroupId == groupId && m.UserId == userId))
            .ExecuteUpdateAsync(update => update.SetProperty(g => g.CurrentEpoch, g => g.CurrentEpoch),
                cancellationToken);

        if (!await db.groupMembers.AnyAsync(
            m => m.GroupId == groupId && m.UserId == userId, cancellationToken))
            return NotFound();

        if (locked != 1 || !await db.groupKeys.AnyAsync(
            k => k.GroupId == groupId && k.UserId == userId && k.Epoch == request.Epoch, cancellationToken))
            return Conflict("Refresh the group key before sending.");

        var message = new GroupMessage
        {
            GroupId = groupId,
            SenderId = userId,
            Epoch = request.Epoch,
            Nonce = request.Nonce,
            Ciphertext = request.Ciphertext,
            Signature = request.Signature
        };

        db.groupMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(new MessageDto(message.Id, message.SenderId, message.Epoch,
            message.Nonce, message.Ciphertext, message.Signature, message.SentAt));
    }
}
