namespace Drivephile_API.Modules.Groups
{
    public enum GroupRole
    {
        Member = 0,
        Admin = 1,
        Owner = 2
    }
    public class Groups
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public Guid CreatedBy { get; set; }
        public int CurrentEpoch { get; set; } = 1;
        public bool NeedsRotation { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class GroupMember
    {
        public Guid GroupId { get; set; }
        public Guid UserId { get; set; }
        public GroupRole Role { get; set; } = GroupRole.Member;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }

    public class  GroupKey 
    {
        public Guid Id { get; set; }
        public Guid GroupId { get; set; }
        public int Epoch { get; set; }
        public byte[] WrappedKey { get; set; } = Array.Empty<byte>();
        public Guid WrappedBy { get; set; }
        public byte[] Signature { get; set; } = Array.Empty<byte>();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class  GroupMessage
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid GroupId { get; set; }
        public Guid SenderId { get; set; }
        public int Epoch { get; set; }
        public byte[] Nonce { get; set; } = Array.Empty<byte>();
        public byte[] Ciphertext { get; set; } = Array.Empty<byte>();
        public byte[] Signature { get; set; } = Array.Empty<byte>();
        public DateTime SendAt { get; set; } = DateTime.UtcNow;
    }

    public class GroupFile
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid GroupId { get; set; }
        public Guid FileId { get; set; }
        public Guid AddedBy { get; set; }
        public int Epoch { get; set; }
        public byte[] WrappedFileKey { get; set; } = Array.Empty<byte>();
        public byte[] Nonce { get; set; } = Array.Empty<byte>();
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    }

}
