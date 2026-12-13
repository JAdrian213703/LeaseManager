using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace LeaseManager.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int? GetUserId(
        this ClaimsPrincipal user)
    {
        var userIdClaim = user.FindFirst(
            JwtRegisteredClaimNames.Sub
        )?.Value;

        if (int.TryParse(userIdClaim, out var userId)
            && userId > 0)
        {
            return userId;
        }

        return null;
    }
}