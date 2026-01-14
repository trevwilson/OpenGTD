namespace OpenGTD.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/auth");

        group.MapPost("/powersync-token", GetPowerSyncToken)
            .WithName("GetPowerSyncToken")
            .WithDescription("Exchange a Clerk JWT for a PowerSync JWT")
            .Produces<PowerSyncTokenResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization("ClerkAuth");
    }

    private static IResult GetPowerSyncToken(
        HttpContext context,
        IPowerSyncTokenService tokenService,
        ILogger<PowerSyncTokenService> logger)
    {
        // User ID comes from the validated Clerk JWT claims
        var userId = context.User.FindFirst("sub")?.Value
            ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            logger.LogWarning("No user ID found in authenticated request");
            return Results.Unauthorized();
        }

        var token = tokenService.GenerateToken(userId);

        logger.LogInformation("Issued PowerSync token for user {UserId}", userId);

        return Results.Ok(new PowerSyncTokenResponse(token));
    }
}

public record PowerSyncTokenResponse(string Token);
