using LeaseManager.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace LeaseManager.Api.Extensions;

public static class JwtExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var key = configuration["JWT_KEY"];

        var issuer = configuration["JWT_ISSUER"];

        var audience = configuration["JWT_AUDIENCE"];

        var expirationMinutes =
            configuration.GetValue<int>(
                "JWT_EXPIRATION_MINUTES",
                60
            );

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "Missing JWT_KEY environment variable."
            );
        }

        if (string.IsNullOrWhiteSpace(issuer))
        {
            throw new InvalidOperationException(
                "Missing JWT_ISSUER environment variable."
            );
        }

        if (string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException(
                "Missing JWT_AUDIENCE environment variable."
            );
        }

        if (expirationMinutes <= 0)
        {
            throw new InvalidOperationException(
                "JWT_EXPIRATION_MINUTES must be greater than zero."
            );
        }

        var keyBytes = Convert.FromBase64String(key);

        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "JWT signing key must contain at least 32 bytes."
            );
        }

        var signingKey = new SymmetricSecurityKey(keyBytes);

        services.AddAuthentication(
            JwtBearerDefaults.AuthenticationScheme
        )
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;

            options.SaveToken = false;

            options.IncludeErrorDetails = false;

            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuer = true,

                    ValidIssuer = issuer,

                    ValidateAudience = true,

                    ValidAudience = audience,

                    ValidateLifetime = true,

                    RequireExpirationTime = true,

                    RequireSignedTokens = true,

                    ValidateIssuerSigningKey = true,

                    IssuerSigningKey = signingKey,

                    ClockSkew = TimeSpan.Zero,

                    NameClaimType = "unique_name",

                    RoleClaimType = "role",

                    ValidAlgorithms = new[]
                    {
                        SecurityAlgorithms.HmacSha256
                    }
                };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                "AdminOnly",
                policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireRole("Admin");
                }
            );
        });

        services.AddScoped<JwtTokenService>();

        return services;
    }
}