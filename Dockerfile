# The API serving the built web app, on port 8080. See README "Running it in Docker".

FROM node:22-slim AS web
WORKDIR /src/TaskTracker.Web
COPY TaskTracker.Web/package.json TaskTracker.Web/package-lock.json ./
RUN npm ci
COPY TaskTracker.Web/ ./
# Writes the app to ../TaskTracker.Api/wwwroot (vite.config.ts).
RUN npm run build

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
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskTracker.Api.dll"]
