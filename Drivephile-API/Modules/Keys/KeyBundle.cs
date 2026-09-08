namespace Drivephile_API.Modules.Keys
{
    public class KeyBundle
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public byte[] IkPublicKey { get; set; } = Array.Empty<byte>();
        public byte[] SpkPublicKey { get; set; } = Array.Empty<byte>();
        public byte[] SignedPrekeySignature { get; set; } = Array.Empty<byte>();
        // private key encrypted client side with password derived key
        public byte[] Nonce { get; set; } = Array.Empty<byte>();
        public byte[] Salt { get; set; } = Array.Empty<byte>();
        public byte[] IkPrivateKeyEncrypted { get; set; } = Array.Empty<byte>();
        public byte[] SpkPrivateKeyEncrypted { get; set; } = Array.Empty<byte>();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class OneTimePreKey
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public byte[] PreKeyPublic { get; set; } = Array.Empty<byte>();
        public byte[] PreKeyPrivateEncrypted { get; set; } = Array.Empty<byte>();
        public byte[] Nonce { get; set; } = Array.Empty<byte>();
        public bool Consumed { get; set; } = false;
        public DateTime? ConsumedAt { get; set; }
    }
}
