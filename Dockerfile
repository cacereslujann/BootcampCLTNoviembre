# ---------- Etapa 1: compilar ----------
# Imagen con el SDK completo de .NET (pesada, solo se usa para compilar).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo los .csproj: así Docker reutiliza el "restore" mientras no cambien los paquetes.
COPY ["src/Products.Domain/Products.Domain.csproj", "src/Products.Domain/"]
COPY ["src/Products.Application/Products.Application.csproj", "src/Products.Application/"]
COPY ["src/Products.Infrastructure/Products.Infrastructure.csproj", "src/Products.Infrastructure/"]
COPY ["src/Products.Api/Products.Api.csproj", "src/Products.Api/"]

RUN dotnet restore "src/Products.Api/Products.Api.csproj"

# Después el código fuente, y se publica la API.
COPY src/ src/
RUN dotnet publish "src/Products.Api/Products.Api.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Imagen liviana: solo el runtime de ASP.NET sobre Alpine Linux (sin SDK ni código fuente).
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

# Usuario sin privilegios (incluido en las imágenes oficiales de .NET).
USER $APP_UID

ENTRYPOINT ["dotnet", "Products.Api.dll"]