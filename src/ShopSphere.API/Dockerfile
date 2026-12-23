# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ShopSphere.sln ./
COPY src/ShopSphere.Domain/ShopSphere.Domain.csproj src/ShopSphere.Domain/
COPY src/ShopSphere.Application/ShopSphere.Application.csproj src/ShopSphere.Application/
COPY src/ShopSphere.Infrastructure/ShopSphere.Infrastructure.csproj src/ShopSphere.Infrastructure/
COPY src/ShopSphere.API/ShopSphere.API.csproj src/ShopSphere.API/
RUN dotnet restore src/ShopSphere.API/ShopSphere.API.csproj

COPY src/ src/
RUN dotnet publish src/ShopSphere.API/ShopSphere.API.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN adduser --disabled-password --gecos "" appuser && chown -R appuser:appuser /app
USER appuser

COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "ShopSphere.API.dll"]

