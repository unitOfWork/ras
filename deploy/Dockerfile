FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Ras.Domain/Ras.Domain.csproj src/Ras.Domain/
COPY src/Ras.Application/Ras.Application.csproj src/Ras.Application/
COPY src/Ras.Infrastructure/Ras.Infrastructure.csproj src/Ras.Infrastructure/
COPY src/Ras.Api/Ras.Api.csproj src/Ras.Api/
RUN dotnet restore src/Ras.Api/Ras.Api.csproj

COPY src/ src/
RUN dotnet publish src/Ras.Api/Ras.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# EF migrations bundle: one executable that applies pending migrations, so the migrate image needs no SDK.
FROM build AS bundle
COPY dotnet-tools.json ./
RUN dotnet tool restore
RUN dotnet ef migrations bundle --project src/Ras.Infrastructure --startup-project src/Ras.Api --configuration Release -o /efbundle

# ASP.NET runtime, not the plain .NET one: the bundle runs Ras.Api's startup code, which needs the ASP.NET Core framework.
# The connection string comes from the environment at run time (ConnectionStrings__Default), so no secret is baked into the image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrate
WORKDIR /migrate
COPY --from=bundle /efbundle ./
USER $APP_UID
ENTRYPOINT ["./efbundle"]

# Last stage, so a build without --target (the api service) produces the API image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["dotnet", "Ras.Api.dll"]
