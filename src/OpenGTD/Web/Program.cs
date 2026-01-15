using OpenGTD.Features.Auth;
using OpenGTD.Infrastructure;
using OpenGTD.Shared.Persistence;
using OpenGTD.Web;
using OpenGTD.Web.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithEnvironmentName()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .WriteTo.Console()
    .WriteTo.File(
        path: "logs/gtdapp-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

// Use Serilog for logging
builder.Host.UseSerilog();

// Add infrastructure services (DbContext, services, etc.)
builder.Services.AddInfrastructure(builder.Configuration);

// Add health checks for deployment readiness
builder.Services.AddHealthChecks()
    .AddDbContextCheck<GTDDbContext>();

// Add response compression to reduce payload sizes
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// Add CORS for frontend access
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add authorization services (policies configured below)
var authBuilder = builder.Services.AddAuthorizationBuilder();

// Add Clerk JWT authentication
var clerkSecretKey = builder.Configuration["CLERK_SECRET_KEY"] ?? builder.Configuration["Clerk:SecretKey"];
if (!string.IsNullOrEmpty(clerkSecretKey))
{
    // Clerk domain for JWKS URL
    var clerkDomain = builder.Configuration["Clerk:Domain"]
        ?? throw new InvalidOperationException("Clerk:Domain must be configured when using Clerk auth");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = $"https://{clerkDomain}";
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false, // Clerk doesn't use standard audience
                NameClaimType = "sub"
            };
        });

    authBuilder.AddPolicy("ClerkAuth", policy =>
        policy.RequireAuthenticatedUser());
}
else if (builder.Environment.IsDevelopment())
{
    // In development without Clerk, register auth services (required by middleware)
    // but allow anonymous access via policy
    builder.Services.AddAuthentication();
    authBuilder.AddPolicy("ClerkAuth", policy =>
        policy.RequireAssertion(_ => true));
}

// Add API Explorer for minimal APIs (required by NSwag)
builder.Services.AddEndpointsApiExplorer();

// Add OpenAPI document generation
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "GTD App API";
    config.Version = "v1";
    config.Description = "API for the Getting Things Done application";
});

var app = builder.Build();

// Ensure database migrations are applied (with retry for container startup scenarios)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();
    const int maxRetries = 5;

    for (var attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            await dbContext.Database.MigrateAsync();
            break;
        }
        catch (Npgsql.NpgsqlException ex) when (attempt < maxRetries &&
            (ex.InnerException is TimeoutException or System.Net.Sockets.SocketException))
        {
            Log.Warning("Database not available (attempt {Attempt}/{MaxRetries}). Retrying in {Delay}s...",
                attempt, maxRetries, attempt * 2);
            await Task.Delay(TimeSpan.FromSeconds(attempt * 2));
        }
    }
}

// Configure the HTTP request pipeline.
// Add global exception handling middleware
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

// Enable CORS before authentication
app.UseCors();

// Add JWT authentication (for Clerk tokens)
app.UseAuthentication();

// Add API key authentication (validates X-API-Key header)
app.UseMiddleware<ApiKeyAuthenticationMiddleware>();

// Add authorization after authentication sources have run
app.UseAuthorization();

// Compress responses to reduce bandwidth
app.UseResponseCompression();

// Serve OpenAPI specification at /swagger/v1/swagger.json
app.UseOpenApi();

// Serve Swagger UI at /swagger in development
if (app.Environment.IsDevelopment())
{
    app.UseSwaggerUi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Only redirect to HTTPS if we have an HTTPS endpoint configured
// (Disabled in WSL development where we use HTTP-only to avoid certificate issues)
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Health check endpoint for load balancers/orchestrators
app.MapHealthChecks("/health");

// Map React frontend API endpoints
app.MapApiEndpoints();

try
{
    Log.Information("Starting GTD Application");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
