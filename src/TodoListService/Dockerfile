# Stage 1 – base runtime image (aspnet only, no SDK)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

# Stage 2 – restore dependencies (separate layer for cache efficiency)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src

# Copy only the project files needed to restore, preserving relative paths
COPY src/TodoListService/TodoListService.csproj   src/TodoListService/
COPY src/ServiceDefaults/ServiceDefaults.csproj   src/ServiceDefaults/
COPY src/Shared/Shared.csproj                     src/Shared/

# Copy central package management and build props so restore succeeds
COPY Directory.Packages.props  ./
COPY Directory.Build.props     ./
COPY global.json               ./

RUN dotnet restore src/TodoListService/TodoListService.csproj

# Stage 3 – build & publish (extends restore to reuse cached packages)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Bring in restored packages from the restore stage
COPY --from=restore /root/.nuget /root/.nuget

# Copy central package management and build props
COPY Directory.Packages.props  ./
COPY Directory.Build.props     ./
COPY global.json               ./

# Copy the full source for the projects we need
COPY src/TodoListService/  src/TodoListService/
COPY src/ServiceDefaults/  src/ServiceDefaults/
COPY src/Shared/           src/Shared/

RUN dotnet publish src/TodoListService/TodoListService.csproj \
    -c Release \
    --no-restore \
    -o /app/publish

# Stage 4 – final minimal runtime image (aspnet, no SDK)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

# Run as non-root user (created by the aspnet base image)
USER app

ENTRYPOINT ["dotnet", "TodoListService.dll"]
