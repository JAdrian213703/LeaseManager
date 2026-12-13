using LeaseManager.Api.Contracts.Auth;
using LeaseManager.Api.Data;
using LeaseManager.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using AppUser = LeaseManager.Api.Models.User;

namespace LeaseManager.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly LeaseManagerDbContext _context;

    private readonly JwtTokenService _jwtTokenService;

    private readonly ILogger<AuthController> _logger;

    private readonly PasswordHasher<AppUser> _passwordHasher;

    public AuthController(
        LeaseManagerDbContext context,
        JwtTokenService jwtTokenService,
        ILogger<AuthController> logger)
    {
        _context = context;

        _jwtTokenService = jwtTokenService;

        _logger = logger;

        _passwordHasher = new PasswordHasher<AppUser>();
    }

    // ==========================================
    // POST /api/auth/login
    // ==========================================

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();

        var user = await _context.Users
            .SingleOrDefaultAsync(
                x => x.Username == username,
                cancellationToken
            );

        if (user is null)
        {
            _logger.LogWarning(
                "Login failed."
            );

            return InvalidCredentials();
        }

        var verificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password
            );

        if (verificationResult ==
            PasswordVerificationResult.Failed)
        {
            _logger.LogWarning(
                "Login failed."
            );

            return InvalidCredentials();
        }

        if (verificationResult ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password
            );

            await _context.SaveChangesAsync(
                cancellationToken
            );
        }

        var response = _jwtTokenService.GenerateToken(user);

        _logger.LogInformation(
            "User {UserId} logged in successfully with role {Role}.",
            user.Id,
            user.Role
        );

        Response.Headers.CacheControl = "no-store";

        return Ok(response);
    }

    private ObjectResult InvalidCredentials()
    {
        return Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Błąd logowania",
            detail: "Nieprawidłowy login lub hasło."
        );
    }
}