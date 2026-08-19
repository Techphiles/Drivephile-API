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
            bundle.IkPublicKey, bundle.SpkPublicKey, bundle.OpksPublic,
            bundle.SignedPrekeySignature, bundle.Nonce, bundle.Salt,
            bundle.IkPrivateKeyEncrypted, bundle.SpkPrivateKeyEncrypted, bundle.OpksPrivateEncrypted));
        }

        // needed when file is shared with them
        [HttpGet("public/{userId:guid}")]
        public async Task<IActionResult> GetPublicKeyBundle(Guid userId)
        {
            var bundle = await dbContext.keyBundle.FirstOrDefaultAsync(k => k.UserId == userId);
            if (bundle == null) return NotFound();

            return Ok(new PublicKeyBundleDto(
                bundle.UserId,
                bundle.IkPublicKey,
                bundle.SpkPublicKey,
                bundle.OpksPublic,
                bundle.SignedPrekeySignature
            ));

        }
    }
}
