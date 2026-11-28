using Drivephile_API.Common.Auth;
using Drivephile_API.Common.Data;
using Drivephile_API.Modules.Keys;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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

        public UserService(AppDbContext dbContext, IJwtTokenService jwtTokenService, IOptions<JwtOptions> jwtOptionsWrapper)
        {
            this.dbContext = dbContext;
            this.jwtTokenService = jwtTokenService;
            this.jwtOptions = jwtOptionsWrapper.Value;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            var exists = await dbContext.users.AnyAsync(u => u.Email == request.Email);
            if (exists) throw new InvalidOperationException("An account with this email or username already exists.");

            if (request.Opks is null || request.Opks.Count == 0)
                throw new ArgumentException("At least one one-time prekey is required.");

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
                SignedPrekeySignature = request.SignedPrekeySignature,
                Nonce = request.Nonce,
                Salt = request.Salt,
                IkPrivateKeyEncrypted = request.IkPrivateKeyEncrypted,
                SpkPrivateKeyEncrypted = request.SpkPrivateKeyEncrypted,
            };

           var opk = request.Opks.Select(opkDto => new OneTimePreKey
           {
               UserId = user.Id,
               PreKeyPublic = opkDto.OpkPublicKey,
               PreKeyPrivateEncrypted = opkDto.OpkPrivateKeyEncrypted,
               Nonce = opkDto.OpkNonce
           });

            dbContext.users.Add(user);
            dbContext.keyBundle.Add(keybundle);
            dbContext.oneTimePreKeys.AddRange(opk);
            await dbContext.SaveChangesAsync();

            return await IssueTokensAsync(user);
        }
        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var user = await dbContext.users.SingleOrDefaultAsync(u => u.Email == request.Email);

            // verify against dummy hash when user doesn't exist, so login timing is consistent and doesn't reveal whether the user exists or not.
            var hashTocheck = user?.PasswordHash ?? "$2a$12$C6UzMDM.H6dfI/f/IKcEeO/ck8z8y1Kz8Y6oQ2z1v1x1x1x1x1x1u";
            var valid = BCrypt.Net.BCrypt.Verify(request.Password, hashTocheck);

            if (!valid || user is null)
            {
                if (user is not null)
                {
                    dbContext.failedLoginAttempts.Add(new FailedLoginAttempt { UserId = user.Id });
                    await dbContext.SaveChangesAsync();
                }

                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            return await IssueTokensAsync(user);
        }
        public async Task<AuthResponse> RefreshAsync(string refreshToken)
        {
            var hash = Hash(refreshToken);
            var stored = await dbContext.refreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash);

            if (stored is null || stored.RevokedAt != null || stored.ExpiresAt < DateTime.UtcNow)
                throw new UnauthorizedAccessException("Refresh token is invalid or expired.");

            var user = await dbContext.users.FindAsync(stored.UserId) ?? throw new UnauthorizedAccessException("User no longer exists.");

            // Replace used token immediately so it can't be replayed.
            stored.RevokedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
            
            return await IssueTokensAsync(user);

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
            var accessToken = jwtTokenService.GenerateAccessToken(user.Id, user.Role);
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
