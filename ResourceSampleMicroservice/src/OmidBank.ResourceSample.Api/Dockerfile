# از پوشهٔ ResourceSampleMicroservice: docker build -f src/OmidBank.ResourceSample.Api/Dockerfile -t omidbank/resource-sample .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/OmidBank.ResourceSample.Api/OmidBank.ResourceSample.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "OmidBank.ResourceSample.Api.dll"]
