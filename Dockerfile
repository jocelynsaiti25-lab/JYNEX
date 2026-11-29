
# Etapa 1: Compilar la API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore backend/EtbotFarma.slnx

RUN dotnet publish backend/src/EtbotFarma.Api/EtbotFarma.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Etapa 2: Ejecutar la API
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:10000

EXPOSE 10000

ENTRYPOINT ["sh", "-c", "dotnet EtbotFarma.Api.dll --urls http://0.0.0.0:${PORT:-10000}"]
