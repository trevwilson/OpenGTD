using System.Net;
using System.Text.Json;
using GTDApp.Shared.Exceptions;
using GTDApp.Web.Middleware;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Web.Middleware;

/// <summary>
/// Unit tests for GlobalExceptionHandlerMiddleware.
/// </summary>
public class GlobalExceptionHandlerMiddlewareTests
{
    private readonly Mock<ILogger<GlobalExceptionHandlerMiddleware>> _loggerMock;
    private readonly Mock<IWebHostEnvironment> _environmentMock;

    public GlobalExceptionHandlerMiddlewareTests()
    {
        _loggerMock = new Mock<ILogger<GlobalExceptionHandlerMiddleware>>();
        _environmentMock = new Mock<IWebHostEnvironment>();
    }

    [Test]
    public async Task InvokeAsync_NoException_PassesThroughToNext()
    {
        // Arrange
        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new GlobalExceptionHandlerMiddleware(next, _loggerMock.Object, _environmentMock.Object);
        var context = new DefaultHttpContext();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.Should().BeTrue();
    }

    [Test]
    public async Task InvokeAsync_EntityNotFoundException_Returns404WithMessage()
    {
        // Arrange
        var exception = new EntityNotFoundException("TestEntity", 123);
        RequestDelegate next = _ => throw exception;

        var middleware = new GlobalExceptionHandlerMiddleware(next, _loggerMock.Object, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        context.Response.ContentType.Should().Be("application/json");

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseBody);

        errorResponse.GetProperty("statusCode").GetInt32().Should().Be(404);
        errorResponse.GetProperty("message").GetString().Should().Contain("TestEntity");
        errorResponse.GetProperty("message").GetString().Should().Contain("123");
    }

    [Test]
    public async Task InvokeAsync_GenericException_InDevelopment_ReturnsDetailsAndStackTrace()
    {
        // Arrange
        _environmentMock.Setup(e => e.EnvironmentName).Returns("Development");
        var exception = new InvalidOperationException("Test error message");
        RequestDelegate next = _ => throw exception;

        var middleware = new GlobalExceptionHandlerMiddleware(next, _loggerMock.Object, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseBody);

        errorResponse.GetProperty("statusCode").GetInt32().Should().Be(500);
        errorResponse.GetProperty("message").GetString().Should().Be("Test error message");
        errorResponse.GetProperty("stackTrace").GetString().Should().NotBeNullOrEmpty();
    }

    [Test]
    public async Task InvokeAsync_GenericException_InProduction_HidesDetails()
    {
        // Arrange
        _environmentMock.Setup(e => e.EnvironmentName).Returns("Production");
        var exception = new InvalidOperationException("Sensitive error details");
        RequestDelegate next = _ => throw exception;

        var middleware = new GlobalExceptionHandlerMiddleware(next, _loggerMock.Object, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseBody);

        errorResponse.GetProperty("statusCode").GetInt32().Should().Be(500);
        // Should show generic message, not actual error
        errorResponse.GetProperty("message").GetString().Should().NotContain("Sensitive");
        errorResponse.GetProperty("message").GetString().Should().Contain("error occurred");

        // Stack trace should not be present
        errorResponse.TryGetProperty("stackTrace", out var stackTrace).Should().BeTrue();
        (stackTrace.ValueKind == JsonValueKind.Null || string.IsNullOrEmpty(stackTrace.GetString())).Should().BeTrue();
    }

    [Test]
    public async Task InvokeAsync_Exception_LogsError()
    {
        // Arrange
        var exception = new InvalidOperationException("Test error");
        RequestDelegate next = _ => throw exception;

        var middleware = new GlobalExceptionHandlerMiddleware(next, _loggerMock.Object, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Test error")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public async Task InvokeAsync_EntityNotFoundException_WithSimpleConstructor_Returns404()
    {
        // Arrange
        var exception = new EntityNotFoundException("Custom not found message");
        RequestDelegate next = _ => throw exception;

        var middleware = new GlobalExceptionHandlerMiddleware(next, _loggerMock.Object, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseBody);

        errorResponse.GetProperty("message").GetString().Should().Be("Custom not found message");
    }

    [Test]
    public async Task InvokeAsync_ResponseHasCamelCasePropertyNames()
    {
        // Arrange
        var exception = new EntityNotFoundException("Test");
        RequestDelegate next = _ => throw exception;

        var middleware = new GlobalExceptionHandlerMiddleware(next, _loggerMock.Object, _environmentMock.Object);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();

        // Verify camelCase properties
        responseBody.Should().Contain("\"statusCode\"");
        responseBody.Should().Contain("\"message\"");
        responseBody.Should().NotContain("\"StatusCode\"");
        responseBody.Should().NotContain("\"Message\"");
    }
}
