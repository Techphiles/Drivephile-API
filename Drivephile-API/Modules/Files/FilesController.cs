using Drivephile_API.Common.Auth;
using Drivephile_API.Common.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

        public FilesController(IFileStorageService fileStorageService, AppDbContext appDbContext, MinioOptions minioOptions)
        {
            this.fileStorageService = fileStorageService;
            this.appDbContext = appDbContext;
            this.minioOptions = minioOptions;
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
    }
}
