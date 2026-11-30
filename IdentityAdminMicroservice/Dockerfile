# IdentityAdmin Host. Build from this folder: docker build -t omidbank/identity-admin .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Endpoints/OmidBank.IdentityAdmin.Endpoints.Host/OmidBank.IdentityAdmin.Endpoints.Host.csproj \
    -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "OmidBank.IdentityAdmin.Endpoints.Host.dll"]
