# از ریشهٔ مخزن (چون به ResourceSampleMicroservice/src/OmidBank.BackOffice.Identity.Client ارجاع دارد):
# docker build -f FacilityContractsMicroservice/src/OmidBank.FacilityContracts.Api/Dockerfile -t omidbank/facility-contracts .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ResourceSampleMicroservice/Directory.Build.props ResourceSampleMicroservice/nuget.config ResourceSampleMicroservice/
COPY ResourceSampleMicroservice/src/OmidBank.BackOffice.Identity.Client ResourceSampleMicroservice/src/OmidBank.BackOffice.Identity.Client
COPY FacilityContractsMicroservice FacilityContractsMicroservice
RUN dotnet publish FacilityContractsMicroservice/src/OmidBank.FacilityContracts.Api/OmidBank.FacilityContracts.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "OmidBank.FacilityContracts.Api.dll"]
