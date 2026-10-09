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

    public static string GetUserRole(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.Role)
            ?? throw new UnauthorizedAccessException("Token does not contain a role claim.");
        return value;
    }

    public static bool IsAdmin(this ClaimsPrincipal user)
    {
        return user.IsInRole("Admin");
    }
}