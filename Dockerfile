# Usa la imagen oficial del SDK de .NET 10 para compilar la aplicación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia el archivo .csproj y restaura las dependencias
COPY ["FerreCompara.Api/FerreCompara.Api.csproj", "FerreCompara.Api/"]
RUN dotnet restore "FerreCompara.Api/FerreCompara.Api.csproj"

# Copia el resto del código y compila la aplicación
COPY . .
WORKDIR "/src/FerreCompara.Api"
RUN dotnet build "FerreCompara.Api.csproj" -c Release -o /app/build

# Publica la aplicación
FROM build AS publish
RUN dotnet publish "FerreCompara.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Usa la imagen de ASP.NET en tiempo de ejecución
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Exponer el puerto para Render (8080)
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "FerreCompara.Api.dll"]
