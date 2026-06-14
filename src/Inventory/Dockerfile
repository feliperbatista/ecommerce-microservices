FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY EcommerceMicroservices.slnx .
COPY src/Inventory/*.csproj ./src/Inventory/
COPY src/Contracts/*.csproj ./src/Contracts/
RUN dotnet restore src/Inventory

COPY src/Inventory ./src/Inventory
COPY src/Contracts ./src/Contracts
RUN dotnet publish src/Inventory -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "Inventory.dll"]