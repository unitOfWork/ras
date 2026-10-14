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

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["dotnet", "Ras.Api.dll"]
