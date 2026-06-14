FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY EcommerceMicroservices.slnx .
COPY src/Notifications/*.csproj ./src/Notifications/
COPY src/Contracts/*.csproj ./src/Contracts/
RUN dotnet restore src/Notifications

COPY src/Notifications ./src/Notifications
COPY src/Contracts ./src/Contracts
RUN dotnet publish src/Notifications -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "Notifications.dll"]