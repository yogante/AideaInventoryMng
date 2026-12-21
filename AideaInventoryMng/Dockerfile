FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AideaInventoryMng/AideaInventoryMng.csproj AideaInventoryMng/
RUN dotnet restore AideaInventoryMng/AideaInventoryMng.csproj

COPY AideaInventoryMng/ AideaInventoryMng/
RUN dotnet publish AideaInventoryMng/AideaInventoryMng.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "AideaInventoryMng.dll"]

