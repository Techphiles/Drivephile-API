namespace Drivephile_API.Modules.Files
{
    public class FileMetadata
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid OwnerId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string StorageKey { get; set; } = string.Empty; // object key in MinIO
        public long SizeBytes { get; set; }
        public string FileHash { get; set; } = string.Empty;
        public byte[] Nonce { get; set; } = Array.Empty<byte>(); // encryption nonce, client-generated
        public string? Description { get; set; }
        public string[] Tags { get; set; } = Array.Empty<string>();
        public bool SoftDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? DeletedAt { get; set; }
    }
}
