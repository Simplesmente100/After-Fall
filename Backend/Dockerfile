# Multi-stage .NET 8 Linux Dedicated Game Server for AFTERFALL
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Afterfall.Server/Afterfall.Server.csproj Afterfall.Server/
RUN dotnet restore Afterfall.Server/Afterfall.Server.csproj
COPY Afterfall.Server/ Afterfall.Server/
RUN dotnet publish Afterfall.Server/Afterfall.Server.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Afterfall.Server.dll"]
