# Etapa 1: compilar
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ProyectoGalacticoWebApi.csproj ./
RUN dotnet restore ProyectoGalacticoWebApi.csproj
COPY . .
RUN dotnet publish ProyectoGalacticoWebApi.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Etapa 2: ejecutar
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Carpeta de logs con permiso para el usuario no administrador
RUN mkdir -p /app/logs && chown $APP_UID /app/logs

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# La imagen no trae curl: se usa bash para consultar /health
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=3 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health HTTP/1.0\r\nHost: localhost\r\n\r\n" >&3 && grep -q Healthy <&3'

# No ejecutar como administrador
USER $APP_UID
ENTRYPOINT ["dotnet", "ProyectoGalacticoWebApi.dll"]