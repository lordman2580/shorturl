# syntax=docker/dockerfile:1.7
# Multi-stage build for ShortUrl.Api (.NET 9).
# Build context = repo root (so all src/* projects are visible).

# -------- Stage 1: build --------
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS build
WORKDIR /src

# Copy props + sln + csproj first to maximise NuGet layer cache.
COPY Directory.Build.props ./
COPY ShortUrl.sln ./
COPY src/ShortUrl.Domain/ShortUrl.Domain.csproj            src/ShortUrl.Domain/
COPY src/ShortUrl.Application/ShortUrl.Application.csproj  src/ShortUrl.Application/
COPY src/ShortUrl.Infrastructure/ShortUrl.Infrastructure.csproj src/ShortUrl.Infrastructure/
COPY src/ShortUrl.Api/ShortUrl.Api.csproj                  src/ShortUrl.Api/

RUN dotnet restore src/ShortUrl.Api/ShortUrl.Api.csproj \
    --runtime linux-musl-x64

# Copy full source and publish self-contained trimmed.
COPY src/ src/

RUN dotnet publish src/ShortUrl.Api/ShortUrl.Api.csproj \
    --configuration Release \
    --runtime linux-musl-x64 \
    --self-contained false \
    --no-restore \
    --output /app/publish \
    /p:PublishReadyToRun=true \
    /p:UseAppHost=false

# -------- Stage 2: runtime --------
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime
WORKDIR /app

# Non-root for least privilege; aspnet:9.0-alpine ships with `app` UID 1654.
USER app

# Bind to 0.0.0.0:8080; ACA / Kestrel default for non-root images.
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_GCConserveMemory=9

EXPOSE 8080

# Image-level health probe (ACA also runs its own; this is for `docker run` debugging).
HEALTHCHECK --interval=30s --timeout=3s --start-period=15s --retries=3 \
    CMD wget -qO- http://localhost:8080/health/live || exit 1

COPY --from=build --chown=app:app /app/publish .

ENTRYPOINT ["dotnet", "ShortUrl.Api.dll"]
