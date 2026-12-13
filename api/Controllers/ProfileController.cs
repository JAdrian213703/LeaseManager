using System.IdentityModel.Tokens.Jwt;
using LeaseManager.Api.Contracts.Auth;
using LeaseManager.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaseManager.Api.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly LeaseManagerDbContext _context;

    public ProfileController(
        LeaseManagerDbContext context)
    {
        _context = context;
    }

    // ==========================================
    // GET /api/profile
    // ==========================================

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> GetProfile(
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(
            JwtRegisteredClaimNames.Sub
        )?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var profile = await _context.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new ProfileResponse
            {
                Id = x.Id,
                Username = x.Username,
                Role = x.Role.ToString(),
                CreatedAt = x.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (profile is null)
        {
            return Unauthorized();
        }

        return Ok(profile);
    }
}