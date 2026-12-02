FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/MiniShop.Api/MiniShop.Api.csproj src/MiniShop.Api/packages.lock.json src/MiniShop.Api/
RUN dotnet restore src/MiniShop.Api/MiniShop.Api.csproj --locked-mode
COPY src/MiniShop.Api/ src/MiniShop.Api/
RUN dotnet publish src/MiniShop.Api/MiniShop.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out .
EXPOSE 8443
USER $APP_UID
ENTRYPOINT ["dotnet", "MiniShop.Api.dll"]
