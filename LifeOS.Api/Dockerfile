# Dockerfile dell'API (LifeOS.Api).
# Costruisce l'immagine in due fasi ("multi-stage"):
#   1) "build": un'immagine con l'SDK .NET compila e pubblica il progetto;
#   2) "final": un'immagine più piccola, con il solo runtime ASP.NET, esegue il risultato.
# Così l'immagine finale non contiene l'SDK né il codice sorgente.
# Si costruisce da docker-compose.yml (contesto = cartella principale LifeOS/).

# ─── 1. COMPILAZIONE ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Prima solo il .csproj e il restore dei pacchetti NuGet: Docker salva questo passaggio
# in cache e lo rifà solo se cambiano i pacchetti, non a ogni modifica del codice.
COPY LifeOS.Api/LifeOS.Api.csproj LifeOS.Api/
RUN dotnet restore LifeOS.Api/LifeOS.Api.csproj

# Poi il resto del codice e la pubblicazione (versione Release, ottimizzata).
COPY LifeOS.Api/ LifeOS.Api/
RUN dotnet publish LifeOS.Api/LifeOS.Api.csproj -c Release -o /app --no-restore

# ─── 2. ESECUZIONE ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app .

# Cartella del database: in docker-compose.yml è collegata (volume) a ./data del tuo PC,
# così lifeos.db sopravvive quando il container viene ricreato.
RUN mkdir -p /data && chown app /data
USER app

# L'API ascolta sulla porta 8080 dentro il container (predefinita delle immagini .NET);
# docker-compose.yml la collega alla 5219 del tuo PC.
EXPOSE 8080
ENTRYPOINT ["dotnet", "LifeOS.Api.dll"]
