using Moq;
using Drivephile_API.Modules.Users;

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

    [Fact]
    public async Task CreateUser()
    {
       
    }
}
