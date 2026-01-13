namespace OpenGTD.Web.Middleware;

/// <summary>
/// Middleware that validates API key authentication for all requests.
/// Expects the API key in the X-API-Key header.
/// </summary>
public class ApiKeyAuthenticationMiddleware
{
    private const string ApiKeyHeaderName = "X-API-Key";

    private readonly RequestDelegate _next;
    private readonly ILogger<ApiKeyAuthenticationMiddleware> _logger;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    /// <summary>
    /// Paths that bypass API key authentication.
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

        // Check if API key authentication is enabled
        var configuredApiKey = _configuration["Authentication:ApiKey"];

        if (string.IsNullOrEmpty(configuredApiKey))
        {
            // No API key configured - skip auth in development, reject in production
            if (_environment.IsDevelopment())
            {
                _logger.LogDebug("API key authentication disabled (no key configured in Development)");
                await _next(context);
                return;
            }

            _logger.LogError("API key authentication is not configured in production");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsync("Server configuration error");
            return;
        }

        // Validate the API key
        if (!context.Request.Headers.TryGetValue(ApiKeyHeaderName, out var providedApiKey))
        {
            _logger.LogWarning("API key missing from request to {Path}", path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("API key is required");
            return;
        }

        if (!string.Equals(configuredApiKey, providedApiKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("Invalid API key provided for request to {Path}", path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid API key");
            return;
        }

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
}
