# BackOfficeIdentity Host. Build from this folder: docker build -t omidbank/backoffice-identity .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Endpoints/OmidBank.BackOffice.Identity.Endpoints.Host/OmidBank.BackOffice.Identity.Endpoints.Host.csproj \
    -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "OmidBank.BackOffice.Identity.Endpoints.Host.dll"]
