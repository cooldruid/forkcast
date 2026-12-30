# syntax=docker/dockerfile:1

# 1. Build the static frontend
FROM node:24-alpine AS frontend
WORKDIR /src
COPY src/frontend/package.json src/frontend/package-lock.json ./
RUN npm ci
COPY src/frontend/ ./
RUN npm run build

# 2. Publish the backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /repo/src/backend
COPY src/backend/Forkcast.Api/Forkcast.Api.csproj Forkcast.Api/
COPY src/backend/Forkcast.Application/Forkcast.Application.csproj Forkcast.Application/
COPY src/backend/Forkcast.Domain/Forkcast.Domain.csproj Forkcast.Domain/
COPY src/backend/Forkcast.Infrastructure.Accounts/Forkcast.Infrastructure.Accounts.csproj Forkcast.Infrastructure.Accounts/
COPY src/backend/Forkcast.Infrastructure.Files/Forkcast.Infrastructure.Files.csproj Forkcast.Infrastructure.Files/
COPY src/backend/Forkcast.Infrastructure.Mealie/Forkcast.Infrastructure.Mealie.csproj Forkcast.Infrastructure.Mealie/
COPY src/backend/Forkcast.Infrastructure.Search/Forkcast.Infrastructure.Search.csproj Forkcast.Infrastructure.Search/
COPY src/backend/Forkcast.Infrastructure.Settings/Forkcast.Infrastructure.Settings.csproj Forkcast.Infrastructure.Settings/
RUN dotnet restore Forkcast.Api/Forkcast.Api.csproj
COPY src/backend/ ./
COPY catalog/ /repo/catalog/
RUN dotnet publish Forkcast.Api/Forkcast.Api.csproj -c Release -o /app --no-restore

# 3. Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist ./wwwroot
RUN mkdir /data && chown $APP_UID:$APP_UID /data
ENV Settings__Path=/data/settings.json
ENV Accounts__Path=/data/accounts.json
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Forkcast.Api.dll"]
