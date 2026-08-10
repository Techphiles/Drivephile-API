using System.Security.Claims;

namespace Drivephile_API.Common.Auth;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue("userId")
            ?? throw new UnauthorizedAccessException("Token does not contain a userId claim.");

        return Guid.Parse(value);
    }
}
