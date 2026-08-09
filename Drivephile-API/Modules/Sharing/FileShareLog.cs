namespace Drivephile_API.Modules.Sharing
{
    public enum ShareMethod 
    {
        Direct = 0,
        ViewOnly = 1
    }

    public class FileShareLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid FileId { get; set; }
        public Guid SharedByUserId { get; set; }
        public Guid SharedWithUserId { get; set; }

        public ShareMethod Method { get; set; } = ShareMethod.Direct;
        public bool Revoked { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RevokedAt { get; set; }
    }

    public class FileAccessLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid FileId { get; set; }
        public Guid UserId { get; set; }

        public string Action { get; set; } = string.Empty; // e.g., "viewed", "downloaded", "edited"

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }


}
