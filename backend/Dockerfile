FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY nuget.config ./
COPY Ledger.Api/Ledger.Api.csproj Ledger.Api/
RUN dotnet restore Ledger.Api
COPY Ledger.Api Ledger.Api
RUN dotnet publish Ledger.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ledger.Api.dll"]
