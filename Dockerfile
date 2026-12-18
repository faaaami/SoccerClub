# Builds the Soccer Club API into a small image that runs anywhere Docker runs.
#
# Two stages:
#   build   - has the full .NET SDK; compiles and publishes the app
#   runtime - has only the ASP.NET runtime; runs the published output
# Only the runtime stage ends up in the final image, so the SDK and source code are not shipped.

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first and restore packages.
# Docker caches this layer, so packages are downloaded again only when a .csproj changes,
# not on every code change.
COPY backend.Api/backend.Api.csproj backend.Api/
COPY backend.Application/backend.Application.csproj backend.Application/
COPY backend.Domain/backend.Domain.csproj backend.Domain/
COPY backend.Infrastructure/backend.Infrastructure.csproj backend.Infrastructure/
RUN dotnet restore backend.Api/backend.Api.csproj

# Now copy the source and publish a Release build.
COPY backend.Api/ backend.Api/
COPY backend.Application/ backend.Application/
COPY backend.Domain/ backend.Domain/
COPY backend.Infrastructure/ backend.Infrastructure/
RUN dotnet publish backend.Api/backend.Api.csproj -c Release -o /app/publish --no-restore

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# The official image listens on port 8080 and includes a non-root user.
# Running as that user means a bug in the app can't change files owned by root in the container.
USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "backend.Api.dll"]
