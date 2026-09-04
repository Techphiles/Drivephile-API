using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Drivephile_API.Common.Data;
using Drivephile_API.Common.Auth;

namespace Drivephile_API.Modules.Keys
{

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class KeysController : ControllerBase
    {
        private readonly AppDbContext dbContext;
        public KeysController(AppDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        [HttpGet("me")]
        public async Task<ActionResult<KeyBundle>> GetMyKeyBundle()
        {
            var userId = User.GetUserId();

            var bundle = await dbContext.keyBundle.FirstOrDefaultAsync(k => k.UserId == userId);
            if (bundle == null) return NotFound();

            return Ok(new KeyBundleResponse(
                bundle.IkPublicKey, bundle.SpkPublicKey,
                bundle.SignedPrekeySignature, bundle.Nonce, bundle.Salt,
                bundle.IkPrivateKeyEncrypted, bundle.SpkPrivateKeyEncrypted));
        }

        // needed when file is shared with them
        [HttpGet("public/{userId:guid}")]
        public async Task<IActionResult> GetPublicKeyBundle(Guid userId)
        {
            var bundle = await dbContext.keyBundle.FirstOrDefaultAsync(k => k.UserId == userId);
            if (bundle == null) return NotFound();

            await using var transaction = await dbContext.Database.BeginTransactionAsync();

            OneTimePreKey? claimed = null;

            for (var attempt = 0; attempt < 3 && claimed == null; attempt++)
            {
                var candidate = await dbContext.oneTimePreKeys
                    .Where(k => k.UserId == userId && !k.Consumed)
                    .OrderBy(k => k.Id) // arbitrary but stable ordering
                    .FirstOrDefaultAsync();
                if (candidate == null) break; // pool exhausted — X3DH degrades to 3-DH without an OPK

                var rows = await dbContext.oneTimePreKeys
                    .Where(k => k.Id == candidate.Id && !k.Consumed)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(k => k.Consumed, true)
                        .SetProperty(k => k.ConsumedAt, DateTime.UtcNow));

                if (rows == 1) claimed = candidate; // we won the race
            }

            await transaction.CommitAsync();

            return Ok(new PublicKeyBundleDto(
                bundle.UserId,
                bundle.IkPublicKey,
                bundle.SpkPublicKey,
                bundle.SignedPrekeySignature,
                claimed?.Id,
                claimed?.PreKeyPublic
            ));

        }
    }
}
