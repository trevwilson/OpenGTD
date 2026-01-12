using GTDApp.Infrastructure;
using GTDApp.Shared.Persistence;
using GTDApp.Web;
using GTDApp.Web.Middleware;
using Microsoft.EntityFrameworkCore;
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

// Minimal API endpoint for attachment downloads
app.MapGet("/attachments/{id:guid}", async (Guid id,
    GTDApp.Features.Attachments.IAttachmentService attachmentService,
    GTDApp.Features.Attachments.IFileStorageService fileStorage) =>
{
    var attachment = await attachmentService.GetByIdAsync(id);
    if (attachment is null) return Results.NotFound();

    var stream = await fileStorage.GetFileAsync(attachment.FilePath);
    if (stream is null) return Results.NotFound();

    return Results.File(stream, attachment.MimeType ?? "application/octet-stream", attachment.FileName);
});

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
