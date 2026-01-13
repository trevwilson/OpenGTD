# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy solution and project files first for better layer caching
COPY OpenGTD.sln ./
COPY src/OpenGTD/OpenGTD.csproj src/OpenGTD/
COPY tests/OpenGTD.Tests/OpenGTD.Tests.csproj tests/OpenGTD.Tests/
COPY tests/OpenGTD.IntegrationTests/OpenGTD.IntegrationTests.csproj tests/OpenGTD.IntegrationTests/
COPY tests/OpenGTD.E2E/OpenGTD.E2E.csproj tests/OpenGTD.E2E/

# Restore dependencies
RUN dotnet restore src/OpenGTD/OpenGTD.csproj

# Copy everything else and build
COPY . .
RUN dotnet publish src/OpenGTD/OpenGTD.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app

# Copy published app
COPY --from=build /app/publish .

# Use the built-in non-root user (available in .NET 8+ images)
USER $APP_UID

# Expose port (Fly.io uses 8080 by default)
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "OpenGTD.dll"]
