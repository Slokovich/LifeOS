# Dockerfile del frontend (LifeOS.Web, Blazor WebAssembly).
# Blazor WebAssembly, una volta pubblicato, è solo un insieme di file statici
# (HTML, CSS, .wasm) che girano nel browser: non serve .NET per servirli.
#   1) "build": l'SDK .NET pubblica il progetto;
#   2) "final": nginx, un piccolo web server, consegna i file al browser.
# Si costruisce da docker-compose.yml (contesto = cartella principale LifeOS/).

# ─── 1. COMPILAZIONE ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore separato per sfruttare la cache (vedi il Dockerfile dell'API).
COPY LifeOS.Web/LifeOS.Web.csproj LifeOS.Web/
RUN dotnet restore LifeOS.Web/LifeOS.Web.csproj

COPY LifeOS.Web/ LifeOS.Web/
RUN dotnet publish LifeOS.Web/LifeOS.Web.csproj -c Release -o /app --no-restore

# ─── 2. ESECUZIONE ───────────────────────────────────────────────────────────
FROM nginx:1.27-alpine AS final

# Configurazione di nginx (accanto a questo file): fa funzionare gli indirizzi come /books.
COPY LifeOS.Web/nginx.conf /etc/nginx/conf.d/default.conf

# I file da servire sono nella cartella wwwroot del risultato della pubblicazione.
COPY --from=build /app/wwwroot /usr/share/nginx/html

EXPOSE 80
