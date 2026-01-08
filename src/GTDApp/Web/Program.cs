using GTDApp.Infrastructure;
using GTDApp.Shared.Persistence;
using GTDApp.Web;
using GTDApp.Web.Components;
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

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Configure SignalR for larger file uploads via drag-and-drop
// Default is 32KB which is too small for file attachments
// 10MB allows ~7MB files after base64 encoding overhead
builder.Services.AddSignalR(options =>
{
    options.MaximumReceiveMessageSize = 10 * 1024 * 1024; // 10MB
});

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

// Ensure database is created and migrations are applied
// Note: We use the factory here to follow the same pattern, but migrations require a scoped DbContext
// AddDbContextFactory automatically registers DbContext as scoped for this purpose
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();
    // Use Migrate for PostgreSQL (production), EnsureCreated for SQLite (tests)
    if (dbContext.Database.IsSqlite())
    {
        dbContext.Database.EnsureCreated();
    }
    else
    {
        dbContext.Database.Migrate();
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

app.UseStaticFiles();
app.UseAntiforgery();

// Health check endpoint for load balancers/orchestrators
app.MapHealthChecks("/health");

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Map React frontend API endpoints
app.MapApiEndpoints();

// Minimal API endpoint for attachment downloads
app.MapGet("/attachments/{id:int}", async (int id,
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
