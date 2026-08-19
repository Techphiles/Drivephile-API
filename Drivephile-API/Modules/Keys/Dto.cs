namespace Drivephile_API.Modules.Keys
{
    public record PublicKeyBundleDto(
    Guid UserId,
    byte[] IkPublicKey,
    byte[] SpkPublicKey,
    byte[] OpksPublic,
    byte[] SignedPrekeySignature
);

    public record KeyBundleResponse(
byte[] IkPublicKey, byte[] SpkPublicKey, byte[] OpksPublic,
byte[] SignedPrekeySignature, byte[] Nonce, byte[] Salt,
byte[] IkPrivateKeyEncrypted, byte[] SpkPrivateKeyEncrypted, byte[] OpksPrivateEncrypted
);

}
