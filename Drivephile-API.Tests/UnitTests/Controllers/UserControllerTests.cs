using Moq;
using Drivephile_API.Modules.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Drivephile_API.Tests;

public class UserControllerTests
{
    private readonly Mock<IUserService> mockUserService;
    private readonly UserController userController;

    public UserControllerTests()
    {
        mockUserService = new Mock<IUserService>();
        userController = new UserController(mockUserService.Object);
    }

    private static RegisterRequest CreateValidRegisterRequest() => new(
        Username: "alice",
        Email: "alice@example.com",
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


    [Fact]
    public async Task Register_ValidRequest_ReturnsCreatedWithAuthResponse()
    {
        var request = CreateValidRegisterRequest();
        var expectedResponse = new AuthResponse("access-token", "refresh-token", Guid.NewGuid(), request.Username);

        mockUserService
            .Setup(s => s.RegisterAsync(request))
            .ReturnsAsync(expectedResponse);

        var result = await userController.Register(request);

        var createdResult = Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal(expectedResponse, createdResult.Value);
        mockUserService.Verify(s => s.RegisterAsync(request), Times.Once);
    }

    [Fact]
    public async Task Register_EmailAlreadyExists_ReturnsConflict()
    {
        var request = CreateValidRegisterRequest();
        var errorMessage = "An account with this email or username already exists.";

        mockUserService
            .Setup(s => s.RegisterAsync(request))
            .ThrowsAsync(new InvalidOperationException(errorMessage));

        var result = await userController.Register(request);

        var conflictResult = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(409, conflictResult.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithAuthResponse()
    {
        var request = new LoginRequest("alice@example.com", "P@ssw0rd!");
        var expectedResponse = new AuthResponse("access-token", "refresh-token", Guid.NewGuid(), "alice");

        mockUserService
            .Setup(s => s.LoginAsync(request))
            .ReturnsAsync(expectedResponse);

        var result = await userController.Login(request);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(expectedResponse, okResult.Value);
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        var request = new LoginRequest("alice@example.com", "wrong-password");

        mockUserService
            .Setup(s => s.LoginAsync(request))
            .ThrowsAsync(new UnauthorizedAccessException("Invalid email or password."));

        var result = await userController.Login(request);

        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        Assert.Equal(401, unauthorizedResult.StatusCode);
    }

    [Fact]
    public async Task Refresh_ValidToken_ReturnsOkWithAuthResponse()
    {
        var request = new RefreshRequest("valid-refresh-token");
        var expectedResponse = new AuthResponse("new-access-token", "new-refresh-token", Guid.NewGuid(), "alice");

        mockUserService
            .Setup(s => s.RefreshAsync(request.RefreshToken))
            .ReturnsAsync(expectedResponse);

        var result = await userController.Refresh(request);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(expectedResponse, okResult.Value);
    }

    [Fact]
    public async Task Refresh_InvalidToken_ReturnsUnauthorized()
    {
        var request = new RefreshRequest("invalid-or-expired-token");

        mockUserService
            .Setup(s => s.RefreshAsync(request.RefreshToken))
            .ThrowsAsync(new UnauthorizedAccessException("Refresh token is invalid or expired."));

        var result = await userController.Refresh(request);

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public async Task Logout_CallsRevokeAndReturnsOk()
    {
        var request = new RefreshRequest("some-refresh-token");

        mockUserService
            .Setup(s => s.RevokeRefreshTokenAsync(request.RefreshToken))
            .Returns(Task.CompletedTask);

        var result = await userController.Logout(request);

        Assert.IsType<OkResult>(result);
        mockUserService.Verify(s => s.RevokeRefreshTokenAsync(request.RefreshToken), Times.Once);
    }

    [Fact]
    public void Me_AuthenticatedUser_ReturnsOkWithUserId()
    {
        var userId = Guid.NewGuid();
        var claims = new List<Claim> { new("userId", userId.ToString()) };
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var claimsPrincipal = new ClaimsPrincipal(identity);

        userController.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };

        var result = userController.Me();

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }
}