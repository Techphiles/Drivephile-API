using Drivephile_API.Common.Auth;
using Drivephile_API.Common.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Drivephile_API.Modules.Sharing;

namespace Drivephile_API.Modules.Files
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class FilesController : ControllerBase
    {
        private readonly IFileStorageService fileStorageService;
        private readonly AppDbContext appDbContext;
        private readonly MinioOptions minioOptions;

        public FilesController(IFileStorageService fileStorageService, AppDbContext appDbContext, IOptions<MinioOptions> minioOptions)
        {
            this.fileStorageService = fileStorageService;
            this.appDbContext = appDbContext;
            this.minioOptions = minioOptions.Value;
        }

        [HttpGet]
        public async Task<ActionResult<List<FileSummary>>> ListMyFiles()
        {
            var userId = User.GetUserId();

            var files = await appDbContext.fileMetadata
                .Where(f => f.OwnerId == userId && !f.SoftDeleted)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new FileSummary(
                    f.Id,
                    f.FileName,
                    f.SizeBytes,
                    f.Description,
                    f.Tags,
                    f.CreatedAt
                ))
                .ToListAsync();

            return Ok(files);
        }

        [HttpPost("start-upload")]
        public async Task<ActionResult<StartUploadResponse>> startUpload([FromBody] StartUploadRequest request)
        {
            var userId = User.GetUserId();
            var objectKey = $"{userId}/{Guid.NewGuid()}";

            var file = new FileMetadata
            {
                OwnerId = userId,
                FileName = request.FileName,
                SizeBytes = request.SizeBytes,
                FileHash = request.FileHash,
                Nonce = Convert.FromBase64String(request.Nonce),
                StorageKey = objectKey
            };

            appDbContext.fileMetadata.Add(file);
            await appDbContext.SaveChangesAsync();

            var expiresAt = TimeSpan.FromMinutes(minioOptions.PresignedUrlExpiryMinutes);
            var uploadUrl = await fileStorageService.GetPresignedUploadUrlAsync(objectKey, expiresAt);

            return Ok(new StartUploadResponse(file.Id, uploadUrl, DateTime.UtcNow.Add(expiresAt)));
        }

        [HttpGet("{fileId:guid}/download")]
        public async Task<ActionResult<DownloadResponse>> GetDownloadUrl(Guid fileId)
        {
            var userId = User.GetUserId();

            var file = await appDbContext.fileMetadata.SingleOrDefaultAsync(f => f.Id == fileId && !f.SoftDeleted);
            
            if (file == null) return NotFound();

            var hasAccess = file.OwnerId == userId || await appDbContext.fileShareLogs.AnyAsync(s =>
            s.FileId == fileId && s.SharedWithUserId == userId && !s.Revoked && s.Method == ShareMethod.Direct);

            if (!hasAccess) return Forbid();

            var expiry = TimeSpan.FromMinutes(minioOptions.PresignedUrlExpiryMinutes);
            var url = await fileStorageService.GetPresignedDownloadUrlAsync(file.StorageKey, expiry);

            appDbContext.fileAccessLogs.Add(new Sharing.FileAccessLog { FileId = fileId, UserId = userId, Action = "download" });
            await appDbContext.SaveChangesAsync();

            return Ok(new DownloadResponse(url, DateTime.UtcNow.Add(expiry)));
        }

        [HttpPatch("{fileId:guid}/description")]
        public async Task<IActionResult> AddDescription(Guid fileId, AddDescriptionRequest request)
        {
            var file = await GetOwnedFileOrNullAsync(fileId);
            if (file == null) return NotFound();

            file.Description = request.Description;
            await appDbContext.SaveChangesAsync();
            return NoContent();
        }

        [HttpPatch("{fileId:guid}/tags")]
        public async Task<IActionResult> AddTags(Guid fileId, AddTagsRequest request)
        {
            var file = await GetOwnedFileOrNullAsync(fileId);
            if (file == null) return NotFound();

            file.Tags = file.Tags.Union(request.Tags).ToArray();
            await appDbContext.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{fileId:guid}")]
        public async Task<IActionResult> SoftDelete(Guid fileId)
        {
            var file = await GetOwnedFileOrNullAsync(fileId);
            if (file is null) return NotFound();

            file.SoftDeleted = true;
            file.DeletedAt = DateTime.UtcNow;
            await appDbContext.SaveChangesAsync();
            return NoContent();
        }

        private async Task<FileMetadata?> GetOwnedFileOrNullAsync(Guid fileId)
        {
            var userId = User.GetUserId();
            return await appDbContext.fileMetadata.SingleOrDefaultAsync(f => f.Id == fileId && f.OwnerId == userId && !f.SoftDeleted);
        }
    }
}
