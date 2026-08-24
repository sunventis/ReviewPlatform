# syntax=docker/dockerfile:1.7

ARG DOTNET_SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0.302-noble
ARG DOTNET_ASPNET_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0.10-noble

FROM ${DOTNET_SDK_IMAGE} AS restore
WORKDIR /src

# Copy dependency manifests first so NuGet restore remains cacheable when only
# application source files change.
COPY global.json Directory.Build.props NuGet.Config ./
COPY .config/dotnet-tools.json .config/
COPY src/ReviewPlatform.Domain/ReviewPlatform.Domain.csproj src/ReviewPlatform.Domain/
COPY src/ReviewPlatform.Application/ReviewPlatform.Application.csproj src/ReviewPlatform.Application/
COPY src/ReviewPlatform.Infrastructure/ReviewPlatform.Infrastructure.csproj src/ReviewPlatform.Infrastructure/
COPY src/ReviewPlatform.Api/ReviewPlatform.Api.csproj src/ReviewPlatform.Api/

RUN dotnet restore src/ReviewPlatform.Api/ReviewPlatform.Api.csproj \
    --configfile NuGet.Config

FROM restore AS migrations-build
WORKDIR /src
COPY src ./src

# Build a versioned EF Core migration bundle from the exact same source and
# dependency graph as the API image. The resulting executable is used by a
# short-lived Compose service before the API starts.
RUN dotnet tool restore --configfile NuGet.Config \
    && dotnet build src/ReviewPlatform.Api/ReviewPlatform.Api.csproj \
        --configuration Release \
        --no-restore \
    && dotnet tool run dotnet-ef migrations bundle \
        --project src/ReviewPlatform.Infrastructure/ReviewPlatform.Infrastructure.csproj \
        --startup-project src/ReviewPlatform.Api/ReviewPlatform.Api.csproj \
        --context ApplicationDbContext \
        --configuration Release \
        --no-build \
        --output /app/migrations/efbundle

FROM restore AS publish
WORKDIR /src
COPY src ./src

RUN dotnet publish src/ReviewPlatform.Api/ReviewPlatform.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM ${DOTNET_ASPNET_IMAGE} AS runtime

# curl is used only by the container health check. Package lists are removed
# in the same layer to avoid carrying apt metadata into the final image.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && install --directory --owner=${APP_UID} --group=${APP_UID} \
        /var/lib/nplatform/data-protection-keys

WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0

COPY --from=publish --chown=${APP_UID}:${APP_UID} /app/publish ./

USER ${APP_UID}
EXPOSE 8080

HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 \
  CMD curl --fail --silent --show-error http://127.0.0.1:8080/health/live > /dev/null || exit 1

ENTRYPOINT ["dotnet", "ReviewPlatform.Api.dll"]

FROM ${DOTNET_ASPNET_IMAGE} AS migrations
WORKDIR /app

ENV DOTNET_EnableDiagnostics=0

COPY --from=migrations-build --chown=${APP_UID}:${APP_UID} /app/migrations/efbundle ./efbundle
COPY --from=migrations-build --chown=${APP_UID}:${APP_UID} /src/src/ReviewPlatform.Api/appsettings.json ./appsettings.json

USER ${APP_UID}

ENTRYPOINT ["./efbundle"]
