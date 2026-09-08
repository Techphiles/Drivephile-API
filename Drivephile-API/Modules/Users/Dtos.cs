namespace Drivephile_API.Modules.Users
{
    public record OpkRegistrationDto(
        byte[] OpkPublicKey,
        byte[] OpkPrivateKeyEncrypted,
        byte[] OpkNonce
    );

    public record RegisterRequest(
     string Username,
     string Email,
     string Password,
     byte[] IkPublicKey,
     byte[] SpkPublicKey,
     byte[] OpksPublic,
     byte[] SignedPrekeySignature,
     byte[] Nonce,
     byte[] Salt,
     byte[] IkPrivateKeyEncrypted,
     byte[] SpkPrivateKeyEncrypted,
     List<OpkRegistrationDto> Opks
 );
    public record LoginRequest(string Email, string Password);
    public record AuthResponse(string AccessToken, string RefreshToken, Guid UserId, string Username);
    public record RefreshRequest(string RefreshToken);

}
