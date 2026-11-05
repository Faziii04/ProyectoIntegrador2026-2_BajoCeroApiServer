# Imagen de produccion para la API BajoCero (Render / Docker).
# Contexto de build: la carpeta BajoCeroBackend.
#   docker build -t bajocero-api .
#   docker run -p 8080:8080 -e PORT=8080 -e ConnectionStrings__DefaultConnection="..." bajocero-api

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY BajoCero_API_Server/BajoCero_API_Server.csproj BajoCero_API_Server/
RUN dotnet restore BajoCero_API_Server/BajoCero_API_Server.csproj

COPY BajoCero_API_Server/ BajoCero_API_Server/
RUN dotnet publish BajoCero_API_Server/BajoCero_API_Server.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1

COPY --from=build /app/publish .

# Render inyecta PORT en tiempo de ejecucion; el fallback es 8080 para docker run local.
EXPOSE 8080
CMD ["sh", "-c", "dotnet BajoCero_API_Server.dll --urls http://0.0.0.0:${PORT:-8080}"]
