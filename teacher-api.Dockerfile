# syntax=docker/dockerfile:1

# Teacher (Staff) API image.
#
# Build context: C:\dev\opencode\teacher\PracticeManager (external backend repo).
# This Dockerfile lives in the student portal repo and is referenced by the root
# docker-compose.yml. The migrations bundle is generated during the build so the
# container applies pending migrations before starting the API.

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY .config/ ./.config/
COPY src/ ./src/

RUN dotnet tool restore
RUN dotnet restore src/PracticeManager.Staff.Api/PracticeManager.Staff.Api.csproj
RUN dotnet publish src/PracticeManager.Staff.Api/PracticeManager.Staff.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Self-applying migrations bundle (executed from the entrypoint).
RUN dotnet ef migrations bundle \
    --project src/PracticeManager.Staff.Infrastructure/PracticeManager.Staff.Infrastructure.csproj \
    --startup-project src/PracticeManager.Staff.Api/PracticeManager.Staff.Api.csproj \
    --output /app/efbundle --force

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish ./
COPY --from=build /app/efbundle ./efbundle
COPY templates ./templates

RUN mkdir -p /app/Storage /app/logs && chmod +x /app/efbundle

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_NOLOGO=1 \
    Storage__Root=/app/Storage \
    Templates__Root=/app/templates

EXPOSE 8080

ENTRYPOINT ["/bin/sh", "-c", "/app/efbundle --connection \"$ConnectionStrings__Default\" && exec dotnet /app/PracticeManager.Staff.Api.dll"]
