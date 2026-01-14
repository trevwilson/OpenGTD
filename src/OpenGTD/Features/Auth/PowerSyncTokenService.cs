using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OpenGTD.Features.Auth;

public interface IPowerSyncTokenService
{
    string GenerateToken(string userId);
}

/// <summary>
/// Generates PowerSync JWT tokens for authenticated users.
/// Tokens are signed with HS256 using a shared secret that matches PowerSync Cloud config.
/// </summary>
public class PowerSyncTokenService : IPowerSyncTokenService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<PowerSyncTokenService> _logger;

    public PowerSyncTokenService(IConfiguration configuration, ILogger<PowerSyncTokenService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public string GenerateToken(string userId)
    {
        // Try Doppler naming first, then appsettings naming
        var secret = _configuration["VITE_POWERSYNC_JWT_SECRET"]
            ?? _configuration["PowerSync:JwtSecret"]
            ?? throw new InvalidOperationException("PowerSync JWT secret not configured (VITE_POWERSYNC_JWT_SECRET or PowerSync:JwtSecret)");
        var kid = _configuration["VITE_POWERSYNC_JWT_KID"]
            ?? _configuration["PowerSync:JwtKid"]
            ?? throw new InvalidOperationException("PowerSync JWT KID not configured");
        var audience = _configuration["PowerSync:Audience"]
            ?? throw new InvalidOperationException("PowerSync:Audience not configured");

        // Decode base64url secret to raw bytes
        var keyBytes = Base64UrlDecode(secret);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("PowerSync JWT secret must be at least 32 bytes for HS256");
        }

        var securityKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim("user_id", userId), // For PowerSync sync rules
            new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
        };

        var token = new JwtSecurityToken(
            audience: audience,
            claims: claims,
            notBefore: now,
            expires: now.AddHours(24),
            signingCredentials: credentials
        );

        // Add kid to header
        token.Header["kid"] = kid;

        _logger.LogDebug("Generated PowerSync token for user {UserId}", userId);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static byte[] Base64UrlDecode(string input)
    {
        // Convert base64url to base64
        var base64 = input
            .Replace('-', '+')
            .Replace('_', '/');

        // Add padding if necessary
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }

        return Convert.FromBase64String(base64);
    }
}
