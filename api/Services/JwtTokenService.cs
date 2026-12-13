using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LeaseManager.Api.Contracts.Auth;
using LeaseManager.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace LeaseManager.Api.Services;

public class JwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public LoginResponse GenerateToken(User user)
    {
        var key = _configuration["JWT_KEY"]
            ?? throw new InvalidOperationException(
                "Missing JWT_KEY."
            );

        var issuer = _configuration["JWT_ISSUER"]
            ?? throw new InvalidOperationException(
                "Missing JWT_ISSUER."
            );

        var audience = _configuration["JWT_AUDIENCE"]
            ?? throw new InvalidOperationException(
                "Missing JWT_AUDIENCE."
            );

        var expirationMinutes =
            _configuration.GetValue<int>(
                "JWT_EXPIRATION_MINUTES",
                60
            );

        var now = DateTime.UtcNow;

        var expiresAt = now.AddMinutes(expirationMinutes);

        var securityKey = new SymmetricSecurityKey(
            Convert.FromBase64String(key)
        );

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256
        );

        var claims = new List<Claim>
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                user.Id.ToString()
            ),

            new Claim(
                JwtRegisteredClaimNames.UniqueName,
                user.Username
            ),

            new Claim(
                "role",
                user.Role.ToString()
            ),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()
            ),

            new Claim(
                JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(now)
                    .ToUnixTimeSeconds()
                    .ToString(),
                ClaimValueTypes.Integer64
            )
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials
        );

        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(token);

        return new LoginResponse
        {
            AccessToken = accessToken,
            TokenType = "Bearer",
            ExpiresAt = expiresAt,
            UserId = user.Id,
            Username = user.Username,
            Role = user.Role.ToString()
        };
    }
}