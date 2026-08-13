namespace Drivephile_API.Modules.Users
{
    public record RegisterRequest(
     string Username,
     string Email,
     string Password,
     string IkPublicKey,
     string SpkPublicKey,
     string OpksPublic,
     string SignedPrekeySignature,
     string Nonce,
     string Salt,
     string IkPrivateKeyEncrypted,
     string SpkPrivateKeyEncrypted,
     string OpksPrivateEncrypted
 );
    public record LoginRequest(string Email, string Password);
    public record AuthResponse(string AccessToken, string RefreshToken, Guid UserId, string Username);
    public record RefreshRequest(string RefreshToken);

}
