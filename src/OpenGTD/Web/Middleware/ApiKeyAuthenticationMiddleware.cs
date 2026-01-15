using System.Security.Claims;

namespace OpenGTD.Web.Middleware;

/// <summary>
/// Middleware that validates API key OR Bearer token authentication.
/// Supports two auth methods:
/// - X-API-Key header: validated here
/// - Authorization: Bearer token: passed through to JWT auth middleware
/// </summary>
public class ApiKeyAuthenticationMiddleware
{
    private const string ApiKeyHeaderName = "X-API-Key";
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiKeyAuthenticationMiddleware> _logger;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    /// <summary>
    /// Paths that bypass authentication entirely.
    /// </summary>
    private static readonly string[] _publicPaths =
    [
        "/health",
        "/swagger",
        "/openapi"
    ];

    public ApiKeyAuthenticationMiddleware(
        RequestDelegate next,
        ILogger<ApiKeyAuthenticationMiddleware> logger,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // Allow public paths without authentication
        if (IsPublicPath(path))
        {
            await _next(context);
            return;
        }

        // Allow authenticated requests (e.g., valid Bearer token)
        if (context.User.Identity?.IsAuthenticated == true)
        {
            await _next(context);
            return;
        }

        // Check for API key
        var configuredApiKey = _configuration["Authentication:ApiKey"];

        // If no API key configured, check environment
        if (string.IsNullOrEmpty(configuredApiKey))
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogDebug("No API key configured, allowing request in Development");
                SetAuthenticatedPrincipal(context, "Development");
                await _next(context);
                return;
            }

            // In production, require some form of auth
            _logger.LogWarning("No authentication provided for {Path}", path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Authentication required");
            return;
        }

        // Validate API key if provided
        if (!context.Request.Headers.TryGetValue(ApiKeyHeaderName, out var providedApiKey))
        {
            _logger.LogWarning("No authentication provided for {Path}", path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Authentication required (API key or Bearer token)");
            return;
        }

        if (!string.Equals(configuredApiKey, providedApiKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("Invalid API key provided for request to {Path}", path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid API key");
            return;
        }

        SetAuthenticatedPrincipal(context, "ApiKey");
        await _next(context);
    }

    private static bool IsPublicPath(string path)
    {
        foreach (var publicPath in _publicPaths)
        {
            if (path.StartsWith(publicPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static void SetAuthenticatedPrincipal(HttpContext context, string authType)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, authType),
        }, authType);
        context.User = new ClaimsPrincipal(identity);
    }
}
