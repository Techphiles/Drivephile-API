namespace Drivephile_API.Modules.Keys
{
    public record KeyBundleResponse(
           byte[] IkPublicKey, byte[] SpkPublicKey, byte[] SignedPrekeySignature,
           byte[] Nonce, byte[] Salt, byte[] IkPrivateKeyEncrypted, byte[] SpkPrivateKeyEncrypted);

    public record OneTimePreKeyPrivateDto(Guid Id, byte[] PreKeyPrivateEncrypted, byte[] Nonce);

    public record NewOneTimePreKeyDto(byte[] PreKeyPublic, byte[] PreKeyPrivateEncrypted, byte[] Nonce);

    public record PublicKeyBundleDto(
        Guid UserId, byte[] IkPublicKey, byte[] SpkPublicKey, byte[] SignedPrekeySignature,
        Guid? OpkId, byte[]? OpkPublicKey);

    public record IdentityKeyDto(Guid UserId, byte[] IkPublicKey);
}
