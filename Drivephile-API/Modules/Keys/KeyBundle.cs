namespace Drivephile_API.Modules.Keys
{
    public class KeyBundle
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public string IkPublicKey { get; set; } = string.Empty;
        public string SpkPublicKey { get; set; } = string.Empty;

        public string OpksPublic { get; set; } = string.Empty;

        public string SignedPrekeySignature { get; set; } = string.Empty;

        // private key encrypted client side with password derived key
        public string Nonce { get; set; } = string.Empty;
        public string Salt { get; set; } = string.Empty;

        public string IkPrivateKeyEncrypted { get; set; } = string.Empty;
        public string SpkPrivateKeyEncrypted { get; set; } = string.Empty;
        public string OpksPrivateEncrypted { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
