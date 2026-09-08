namespace Drivephile_API.Modules.Files
{
    public interface IFileStorageService
    {
        Task<string> GetPresignedUploadUrlAsync(string objectKey, TimeSpan expiration);
        Task<string> GetPresignedDownloadUrlAsync(string objectKey, TimeSpan expiration);
        Task DeleteObjectAsync(string objectKey);
    }
}
