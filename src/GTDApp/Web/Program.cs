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
            dbContext.Database.Migrate();
            break;
        }
        catch (Npgsql.NpgsqlException ex) when (attempt < maxRetries &&
            (ex.InnerException is TimeoutException or System.Net.Sockets.SocketException))
        {
            Log.Warning("Database not available (attempt {Attempt}/{MaxRetries}). Retrying in {Delay}s...",
                attempt, maxRetries, attempt * 2);
            Thread.Sleep(TimeSpan.FromSeconds(attempt * 2));
        }
        catch (Npgsql.PostgresException ex) when (app.Environment.IsDevelopment() && ex.SqlState == "42P07")
        {
            // Dev-only: Tables exist but migration history out of sync (e.g., DB restored without history)
            Log.Warning("Database schema exists but migration history incomplete. Syncing history...");
            foreach (var migration in dbContext.Database.GetPendingMigrations())
            {
                dbContext.Database.ExecuteSqlRaw(
                    "INSERT INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ({0}, {1}) ON CONFLICT DO NOTHING",
                    migration, "10.0.0");
                Log.Information("Marked migration {Migration} as applied", migration);
            }
            break;
        }
    }
}

// Configure the HTTP request pipeline.
// Add global exception handling middleware
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

// Compress responses to reduce bandwidth
app.UseResponseCompression();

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
