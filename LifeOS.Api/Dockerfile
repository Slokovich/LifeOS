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

# ─── 2. SERVER MCP DI NOTION ─────────────────────────────────────────────────
# Il recap mensile si pubblica su Notion tramite il server MCP ufficiale, scritto in JavaScript:
# serve Node.js. Lo installiamo in una fase a parte, partendo dall'immagine ufficiale di Node
# (stessa base Debian "bookworm" dell'immagine ASP.NET), e nella fase finale copiamo solo
# l'eseguibile di Node e il pacchetto: niente npm né download all'avvio del container.
# La versione deve restare uguale a NotionPublisher.ServerPackage.
FROM node:22-bookworm-slim AS mcp
RUN npm install -g @notionhq/notion-mcp-server@2.6.1

# ─── 3. ESECUZIONE ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app .

# Node.js e il server MCP di Notion dalla fase 2; il collegamento "notion-mcp-server" è il comando
# che NotionPublisher avvia (Notion__McpCommand in docker-compose.yml).
COPY --from=mcp /usr/local/bin/node /usr/local/bin/node
COPY --from=mcp /usr/local/lib/node_modules/@notionhq/notion-mcp-server /usr/local/lib/node_modules/@notionhq/notion-mcp-server
RUN ln -s /usr/local/lib/node_modules/@notionhq/notion-mcp-server/bin/cli.mjs /usr/local/bin/notion-mcp-server

# Cartella del database: in docker-compose.yml è collegata (volume) a ./data del tuo PC,
# così lifeos.db sopravvive quando il container viene ricreato.
RUN mkdir -p /data && chown app /data
USER app

# L'API ascolta sulla porta 8080 dentro il container (predefinita delle immagini .NET);
# docker-compose.yml la collega alla 5219 del tuo PC.
EXPOSE 8080
ENTRYPOINT ["dotnet", "LifeOS.Api.dll"]
