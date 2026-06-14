FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY EcommerceMicroservices.slnx .
COPY src/Orders/*.csproj ./src/Orders/
COPY src/Contracts/*.csproj ./src/Contracts/
RUN dotnet restore src/Orders

COPY src/Orders ./src/Orders
COPY src/Contracts ./src/Contracts
RUN dotnet publish src/Orders -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT [ "dotnet", "Orders.dll" ]