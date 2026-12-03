using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using Drivephile_API.Common.Auth;
using Drivephile_API.Common.Data;
using Drivephile_API.Modules.Users;

namespace Drivephile_API.Tests;

public class UserServiceTests : IDisposable
{
    private readonly AppDbContext dbContext;
    private readonly Mock<IJwtTokenService> mockJwtTokenService;
    private readonly UserService userService;

    public UserServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        dbContext = new AppDbContext(options);

        mockJwtTokenService = new Mock<IJwtTokenService>();
        mockJwtTokenService.Setup(j => j.GenerateAccessToken(It.IsAny<Guid>(), "User")).Returns("mock-access-token");
        mockJwtTokenService.Setup(j => j.GenerateRefreshToken()).Returns("mock-refresh-token");

        var jwtOptions = Options.Create(new JwtOptions { RefreshTokenDays = 7 });

        userService = new UserService(dbContext, mockJwtTokenService.Object, jwtOptions);
    }

    public void Dispose() => dbContext.Dispose();

    private static RegisterRequest CreateValidRegisterRequest(string email = "alice@example.com", string username = "alice") => new(
        Username: username,
        Email: email,
        Password: "P@ssw0rd!",
        IkPublicKey: Bytes("ik-pub"),
        SpkPublicKey: Bytes("spk-pub"),
        OpksPublic: Bytes("opk1"),
        SignedPrekeySignature: Bytes("sig"),
        Nonce: Bytes("nonce"),
        Salt: Bytes("salt"),
        IkPrivateKeyEncrypted: Bytes("ik-priv-enc"),
        SpkPrivateKeyEncrypted: Bytes("spk-priv-enc"),
        Opks: new List<OpkRegistrationDto>
        {
            new(Bytes("opk1-pub"), Bytes("opk1-priv-enc"), Bytes("opk1-nonce")),
            new(Bytes("opk2-pub"), Bytes("opk2-priv-enc"), Bytes("opk2-nonce"))
        }
    );

    private static byte[] Bytes(string value) => System.Text.Encoding.UTF8.GetBytes(value);

    private static string Sha256Hex(string value)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }

    [Fact]
    public async Task RegisterAsync_NewEmail_CreatesUserAndKeyBundleAndReturnsTokens()
    {
        var request = CreateValidRegisterRequest();

        var response = await userService.RegisterAsync(request);

        Assert.Equal("mock-access-token", response.AccessToken);
        Assert.Equal("mock-refresh-token", response.RefreshToken);
        Assert.Equal(request.Username, response.Username);

        var savedUser = await dbContext.users.SingleOrDefaultAsync(u => u.Email == request.Email);
        Assert.NotNull(savedUser);
        Assert.NotEqual(request.Password, savedUser!.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(request.Password, savedUser.PasswordHash));

        var savedKeyBundle = await dbContext.keyBundle.SingleOrDefaultAsync(k => k.UserId == savedUser.Id);
        Assert.NotNull(savedKeyBundle);
        Assert.Equal(request.IkPublicKey, savedKeyBundle!.IkPublicKey);

        var savedRefreshToken = await dbContext.refreshTokens.SingleOrDefaultAsync(rt => rt.UserId == savedUser.Id);
        Assert.NotNull(savedRefreshToken);
        Assert.Null(savedRefreshToken!.RevokedAt);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsInvalidOperationException()
    {
        var request = CreateValidRegisterRequest();
        await userService.RegisterAsync(request);

        var duplicateRequest = CreateValidRegisterRequest(email: request.Email, username: "someone-else");

        await Assert.ThrowsAsync<InvalidOperationException>(() => userService.RegisterAsync(duplicateRequest));
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokens()
    {
        var registerRequest = CreateValidRegisterRequest();
        await userService.RegisterAsync(registerRequest);

        var loginRequest = new LoginRequest(registerRequest.Email, registerRequest.Password);

        var response = await userService.LoginAsync(loginRequest);

        Assert.Equal("mock-access-token", response.AccessToken);
        Assert.Equal(registerRequest.Username, response.Username);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsUnauthorizedAccessException()
    {
        var loginRequest = new LoginRequest("ghost@example.com", "whatever");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => userService.LoginAsync(loginRequest));
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_RecordsEachFailedAttempt()
    {
        var registerRequest = CreateValidRegisterRequest();
        await userService.RegisterAsync(registerRequest);
        var userId = await dbContext.users.Select(user => user.Id).SingleAsync();

        var loginRequest = new LoginRequest(registerRequest.Email, "wrong-password");
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => userService.LoginAsync(loginRequest));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => userService.LoginAsync(loginRequest));

        Assert.Equal(2, await dbContext.failedLoginAttempts.CountAsync(a => a.UserId == userId));
    }

    [Fact]
    public async Task RefreshAsync_ValidToken_RevokesOldTokenAndReturnsNewTokens()
    {
        var registerRequest = CreateValidRegisterRequest();
        var initialResponse = await userService.RegisterAsync(registerRequest);

        mockJwtTokenService.Setup(j => j.GenerateRefreshToken()).Returns("rotated-refresh-token");

        var refreshResponse = await userService.RefreshAsync(initialResponse.RefreshToken);

        Assert.Equal("rotated-refresh-token", refreshResponse.RefreshToken);

        var oldToken = await dbContext.refreshTokens.SingleAsync(rt => rt.TokenHash == Sha256Hex(initialResponse.RefreshToken));
        Assert.NotNull(oldToken.RevokedAt);
    }

    [Fact]
    public async Task RefreshAsync_UnknownToken_ThrowsUnauthorizedAccessException()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => userService.RefreshAsync("does-not-exist"));
    }

    [Fact]
    public async Task RefreshAsync_ExpiredToken_ThrowsUnauthorizedAccessException()
    {
        var registerRequest = CreateValidRegisterRequest();
        var initialResponse = await userService.RegisterAsync(registerRequest);

        var storedToken = await dbContext.refreshTokens.SingleAsync(rt => rt.TokenHash == Sha256Hex(initialResponse.RefreshToken));
        storedToken.ExpiresAt = DateTime.UtcNow.AddDays(-1);
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => userService.RefreshAsync(initialResponse.RefreshToken));
    }

    [Fact]
    public async Task RefreshAsync_AlreadyRevokedToken_ThrowsUnauthorizedAccessException()
    {
        var registerRequest = CreateValidRegisterRequest();
        var initialResponse = await userService.RegisterAsync(registerRequest);

        var storedToken = await dbContext.refreshTokens.SingleAsync(rt => rt.TokenHash == Sha256Hex(initialResponse.RefreshToken));
        storedToken.RevokedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => userService.RefreshAsync(initialResponse.RefreshToken));
    }

    [Fact]
    public async Task RevokeRefreshTokenAsync_ExistingToken_SetsRevokedAt()
    {
        var registerRequest = CreateValidRegisterRequest();
        var initialResponse = await userService.RegisterAsync(registerRequest);

        await userService.RevokeRefreshTokenAsync(initialResponse.RefreshToken);

        var storedToken = await dbContext.refreshTokens.SingleAsync(rt => rt.TokenHash == Sha256Hex(initialResponse.RefreshToken));
        Assert.NotNull(storedToken.RevokedAt);
    }

    [Fact]
    public async Task RevokeRefreshTokenAsync_UnknownToken_DoesNotThrow()
    {
        var exception = await Record.ExceptionAsync(() => userService.RevokeRefreshTokenAsync("never-issued-token"));
        Assert.Null(exception);
    }
}