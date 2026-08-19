namespace Drivephile_API.Modules.Files
{
    public record StartUploadRequest(string FileName, long SizeBytes, string FileHash, string Nonce);
    public record StartUploadResponse(Guid FileId, string UploadUrl, DateTime ExpiresAt);

    public record FileSummary(
        Guid Id, string FileName, long SizeBytes, string? Description,
        string[] Tags, DateTime CreatedAt
    );

    public record DownloadResponse(string DownloadUrl, DateTime ExpiresAt);

    public record AddDescriptionRequest(string Description);
    public record AddTagsRequest(string[] Tags);
}
