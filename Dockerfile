FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# Copiar os ficheiros de projeto e restaurar dependências
COPY ["HoraDeAprender.API/HoraDeAprender.API.csproj", "HoraDeAprender.API/"]
RUN dotnet restore "HoraDeAprender.API/HoraDeAprender.API.csproj"

# Copiar o resto do código e publicar em /out
COPY . .
WORKDIR /app/HoraDeAprender.API
RUN dotnet publish -c Release -o /out

# Estágio final (runtime) com a dependência nativa necessária pelo Npgsql
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /out .
ENTRYPOINT ["dotnet", "HoraDeAprender.API.dll"]