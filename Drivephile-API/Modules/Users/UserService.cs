using Drivephile_API.Common.Auth;
using Drivephile_API.Common.Data;
using Drivephile_API.Modules.Keys;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Drivephile_API.Modules.Users
{
    public interface IUserService
    {
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        Task<AuthResponse> LoginAsync(LoginRequest request);
        Task<AuthResponse> RefreshAsync(string refreshToken);
        Task RevokeRefreshTokenAsync(string refreshToken);
    }
    public class UserService : IUserService
    {
        private readonly AppDbContext dbContext;
        private readonly IJwtTokenService jwtTokenService;
        private readonly JwtOptions jwtOptions;

        public UserService(AppDbContext dbContext, IJwtTokenService jwtTokenService, JwtOptions jwtOptions)
        {
            this.dbContext = dbContext;
            this.jwtTokenService = jwtTokenService;
            this.jwtOptions = jwtOptions;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            var exists = await dbContext.users.AnyAsync(u => u.Email == request.Email);
            if (exists) throw new InvalidOperationException("An account with this email or username already exists.");

            var user = new User 
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            };


            var keybundle = new KeyBundle
            {
                UserId = user.Id,
                IkPublicKey = request.IkPublicKey,
                SpkPublicKey = request.SpkPublicKey,
                OpksPublic = request.OpksPublic,
                SignedPrekeySignature = request.SignedPrekeySignature,
                Nonce = request.Nonce,
                Salt = request.Salt,
                IkPrivateKeyEncrypted = request.IkPrivateKeyEncrypted,
                SpkPrivateKeyEncrypted = request.SpkPrivateKeyEncrypted,
                OpksPrivateEncrypted = request.OpksPrivateEncrypted
            };

            dbContext.users.Add(user);
            dbContext.keyBundle.Add(keybundle);
            await dbContext.SaveChangesAsync();

            return await IssueTokensAsync(user);
        }
        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            throw new NotImplementedException();
        }
        public async Task<AuthResponse> RefreshAsync(string refreshToken)
        {
            throw new NotImplementedException();
        } 
        public async Task RevokeRefreshTokenAsync(string refreshToken)
        {
            var hash = Hash(refreshToken);
            var stored = await dbContext.refreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash);
            if (stored != null) {
                stored.RevokedAt = DateTime.UtcNow;
                await dbContext.SaveChangesAsync();
            }
        }

        private async Task<AuthResponse> IssueTokensAsync(User user)
        {
            var accessToken = jwtTokenService.GenerateAccessToken(user.Id);
            var refreshToken = jwtTokenService.GenerateRefreshToken();
            dbContext.refreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = Hash(refreshToken),
                ExpiresAt = DateTime.UtcNow.AddDays(jwtOptions.RefreshTokenDays)
            });
            await dbContext.SaveChangesAsync();
            return new AuthResponse(accessToken, refreshToken, user.Id, user.Username);
        }

        private static string Hash(string value)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
            return Convert.ToHexString(bytes);
        }
    }
}
