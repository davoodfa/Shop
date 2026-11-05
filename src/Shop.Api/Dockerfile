# =============================================================================
# Shop.Api - Multi-stage Production Dockerfile (.NET 10 Web API)
# =============================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy solution and project definitions
COPY Directory.Build.props ./
COPY src/Shop.Domain/Shop.Domain.csproj src/Shop.Domain/
COPY src/Shop.Application/Shop.Application.csproj src/Shop.Application/
COPY src/Shop.Infrastructure/Shop.Infrastructure.csproj src/Shop.Infrastructure/
COPY src/Shop.Api/Shop.Api.csproj src/Shop.Api/

# Restore dependencies
RUN dotnet restore src/Shop.Api/Shop.Api.csproj

# Copy source code and build
COPY src/ ./src/
WORKDIR /src/src/Shop.Api
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# =============================================================================
# Production Runtime Stage
# =============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app

# Run as non-root user for container security
USER app

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
  CMD curl -f http://localhost:5000/health || exit 1

ENTRYPOINT ["dotnet", "Shop.Api.dll"]
