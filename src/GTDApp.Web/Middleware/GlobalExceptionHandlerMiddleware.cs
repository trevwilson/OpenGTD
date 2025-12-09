using GTDApp.Application.Common.Exceptions;
using System.Net;
using System.Text.Json;

namespace GTDApp.Web.Middleware;

/// <summary>
/// Global exception handling middleware.
/// </summary>
public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // IMPORTANT: This middleware handles HTTP-level exceptions (initial page loads, static files, API endpoints).
        // 
        // Blazor Server component method exceptions (button clicks, form submissions via SignalR) are NOT caught here.
        // Component-level errors are handled by:
        //   1. ErrorBoundary components in the UI (recommended - wrap components in <ErrorBoundary>)
        //   2. Try-catch blocks in component methods (for business logic errors that should show user messages)
        //   3. The built-in /Error page (for unhandled component errors)
        //
        // This middleware is appropriate for HTTP requests that expect JSON responses (future API endpoints).
        // For Blazor component errors, the framework automatically shows the /Error page.
        
        context.Response.ContentType = "application/json";
        var response = context.Response;

        var errorResponse = new ErrorResponse
        {
            StatusCode = (int)HttpStatusCode.InternalServerError,
            Message = "An error occurred while processing your request."
        };

        // Handle specific exception types
        switch (exception)
        {
            case EntityNotFoundException ex:
                response.StatusCode = (int)HttpStatusCode.NotFound;
                errorResponse.StatusCode = (int)HttpStatusCode.NotFound;
                errorResponse.Message = ex.Message;
                break;

            default:
                // Don't expose internal error details in production
                if (_environment.IsDevelopment())
                {
                    errorResponse.Message = exception.Message;
                    errorResponse.StackTrace = exception.StackTrace;
                }
                break;
        }

        response.StatusCode = errorResponse.StatusCode;

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var jsonResponse = JsonSerializer.Serialize(errorResponse, jsonOptions);
        await response.WriteAsync(jsonResponse);
    }

    private class ErrorResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? StackTrace { get; set; }
        public IDictionary<string, string[]>? Errors { get; set; }
    }
}

