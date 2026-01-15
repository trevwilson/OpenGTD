using System.Net;
using OpenGTD.Web.Middleware;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace OpenGTD.Tests.Web.Middleware;

/// <summary>
/// Unit tests for ApiKeyAuthenticationMiddleware.
/// </summary>
public class ApiKeyAuthenticationMiddlewareTests
{
    private readonly Mock<ILogger<ApiKeyAuthenticationMiddleware>> _loggerMock;
    private readonly Mock<IWebHostEnvironment> _environmentMock;

    public ApiKeyAuthenticationMiddlewareTests()
    {
        _loggerMock = new Mock<ILogger<ApiKeyAuthenticationMiddleware>>();
        _environmentMock = new Mock<IWebHostEnvironment>();
    }

    private static IConfiguration CreateConfiguration(string? apiKey)
    {
        var configData = new Dictionary<string, string?>();
        if (apiKey != null)
        {
            configData["Authentication:ApiKey"] = apiKey;
        }
        return new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();
    }

    [Test]
    public async Task InvokeAsync_ValidApiKey_PassesThroughToNext()
    {
        // Arrange
        const string apiKey = "test-api-key-123";
        var config = CreateConfiguration(apiKey);

        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        context.Request.Headers["X-API-Key"] = apiKey;

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.Should().BeTrue();
        context.User.Identity?.IsAuthenticated.Should().BeTrue();
    }

    [Test]
    public async Task InvokeAsync_AuthenticatedUser_PassesThroughToNext()
    {
        // Arrange
        var config = CreateConfiguration("test-api-key-123");

        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123")
        }, "Bearer"));

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.Should().BeTrue();
    }

    [Test]
    public async Task InvokeAsync_MissingApiKey_Returns401()
    {
        // Arrange
        var config = CreateConfiguration("test-api-key-123");
        RequestDelegate next = _ => Task.CompletedTask;

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Unauthorized);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        responseBody.Should().Contain("Authentication required");
    }

    [Test]
    public async Task InvokeAsync_InvalidApiKey_Returns401()
    {
        // Arrange
        var config = CreateConfiguration("correct-api-key");
        RequestDelegate next = _ => Task.CompletedTask;

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        context.Request.Headers["X-API-Key"] = "wrong-api-key";
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Unauthorized);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        responseBody.Should().Contain("Invalid API key");
    }

    [Test]
    [Arguments("/health")]
    [Arguments("/health/ready")]
    [Arguments("/swagger")]
    [Arguments("/swagger/index.html")]
    [Arguments("/openapi")]
    [Arguments("/openapi/v1.json")]
    public async Task InvokeAsync_PublicPath_BypassesAuthentication(string path)
    {
        // Arrange
        var config = CreateConfiguration("test-api-key");

        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        // No API key header

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.Should().BeTrue("public paths should bypass authentication");
    }

    [Test]
    public async Task InvokeAsync_NoApiKeyConfigured_InDevelopment_PassesThrough()
    {
        // Arrange
        _environmentMock.Setup(e => e.EnvironmentName).Returns("Development");
        var config = CreateConfiguration(null); // No API key configured

        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        // No API key header

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.Should().BeTrue("development should allow requests without configured API key");
        context.User.Identity?.IsAuthenticated.Should().BeTrue();
    }

    [Test]
    public async Task InvokeAsync_NoApiKeyConfigured_InProduction_Returns401()
    {
        // Arrange
        _environmentMock.Setup(e => e.EnvironmentName).Returns("Production");
        var config = CreateConfiguration(null); // No API key configured

        RequestDelegate next = _ => Task.CompletedTask;

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Unauthorized);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        responseBody.Should().Contain("Authentication required");
    }

    [Test]
    public async Task InvokeAsync_EmptyApiKeyConfigured_InProduction_Returns401()
    {
        // Arrange
        _environmentMock.Setup(e => e.EnvironmentName).Returns("Production");
        var config = CreateConfiguration(""); // Empty API key

        RequestDelegate next = _ => Task.CompletedTask;

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task InvokeAsync_ApiKeyComparison_IsCaseSensitive()
    {
        // Arrange
        var config = CreateConfiguration("MyApiKey123");
        RequestDelegate next = _ => Task.CompletedTask;

        var middleware = new ApiKeyAuthenticationMiddleware(next, _loggerMock.Object, config, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/inbox";
        context.Request.Headers["X-API-Key"] = "myapikey123"; // Different case
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.Unauthorized);
    }
}
