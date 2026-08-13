namespace Drivephile_API.Modules.Users
{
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
     byte[] OpksPrivateEncrypted
 );
    public record LoginRequest(string Email, string Password);
    public record AuthResponse(string AccessToken, string RefreshToken, Guid UserId, string Username);
    public record RefreshRequest(string RefreshToken);

}
