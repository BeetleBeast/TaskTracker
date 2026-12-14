# The API serving the built web app, on port 8080. See README "Running it in Docker".

FROM node:22-slim AS web
WORKDIR /src/TaskTracker.Web
COPY TaskTracker.Web/package.json TaskTracker.Web/package-lock.json ./
RUN npm ci
COPY TaskTracker.Web/ ./
# Writes the app to ../TaskTracker.Api/wwwroot (vite.config.ts).
RUN npm run build
# The phone app's screens, talking to the API at your own domain, packed as an over-the-air update into /app-update
# (served by the API at /app-update, see README "The phone app").
ARG CUSTOM_HOST
RUN test -n "$CUSTOM_HOST" || (echo "CUSTOM_HOST build argument missing: add CUSTOM_HOST to .env, see README" && exit 1)
RUN VITE_API_BASE="https://${CUSTOM_HOST}" npm run build:phone \
    && node scripts/pack-phone-bundle.mjs ../TaskTracker.Phone/www /app-update "https://${CUSTOM_HOST}"

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS api
WORKDIR /src
COPY nuget.config ./
COPY TaskTracker.Api/TaskTracker.Api.csproj TaskTracker.Api/
RUN dotnet restore TaskTracker.Api/TaskTracker.Api.csproj
COPY TaskTracker.Api/ TaskTracker.Api/
COPY --from=web /src/TaskTracker.Api/wwwroot TaskTracker.Api/wwwroot
RUN dotnet publish TaskTracker.Api/TaskTracker.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /app-update /app/app-update
# Where the keys that sign the session cookies go (a volume), writable by the user the app runs as.
RUN mkdir /keys && chown $APP_UID /keys
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskTracker.Api.dll"]
