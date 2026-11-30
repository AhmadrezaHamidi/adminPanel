# AdminPanel Host. Build from this folder: docker build -t omidbank/admin-panel .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Endpoints/OmidBank.AdminPanel.Endpoints.Host/OmidBank.AdminPanel.Endpoints.Host.csproj \
    -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "OmidBank.AdminPanel.Endpoints.Host.dll"]
