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
WORKDIR /src
COPY src/backend/Forkcast.Api/Forkcast.Api.csproj Forkcast.Api/
COPY src/backend/Forkcast.Domain/Forkcast.Domain.csproj Forkcast.Domain/
COPY src/backend/Forkcast.Infrastructure.Search/Forkcast.Infrastructure.Search.csproj Forkcast.Infrastructure.Search/
RUN dotnet restore Forkcast.Api/Forkcast.Api.csproj
COPY src/backend/ ./
RUN dotnet publish Forkcast.Api/Forkcast.Api.csproj -c Release -o /app --no-restore

# 3. Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist ./wwwroot
# aspnet images listen on 8080 and run as the non-root "app" user by default
EXPOSE 8080
ENTRYPOINT ["dotnet", "Forkcast.Api.dll"]
