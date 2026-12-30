# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
FROM build AS publish-api
RUN dotnet publish src/MovieCrawler.Api/MovieCrawler.Api.csproj -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=publish-api /app/publish .
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_EnableDiagnostics=0
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet","MovieCrawler.Api.dll"]
FROM build AS publish-worker
RUN dotnet publish src/MovieCrawler.Worker/MovieCrawler.Worker.csproj -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS worker
WORKDIR /app
COPY --from=publish-worker /app/publish .
ENV DOTNET_EnableDiagnostics=0
USER $APP_UID
ENTRYPOINT ["dotnet","MovieCrawler.Worker.dll"]
