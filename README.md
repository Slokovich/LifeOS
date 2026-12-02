# LifeOS

App personale **multi-agente** per organizzare la vita quotidiana (lettura, studio, e in futuro sport, cibo e vita sociale).
Ogni ambito ha un agente IA (Claude Haiku) con i suoi strumenti; un **orchestratore** riceve la domanda e la passa all'agente giusto.

**Cosa fa oggi**
- **Libri:** import da Goodreads (CSV), reading challenge (a numero, alfabeto, sfida a punti contro un'altra persona), statistiche con grafici, consigli di lettura.
- **Apprendimento:** corsi creati da playlist YouTube, progressi importati dalla cronologia di Google Takeout.
- **Chat:** si parla con gli agenti in linguaggio naturale; ogni modifica ai dati proposta dall'IA va **confermata** dall'utente.
- **Recap mensile:** gli agenti riassumono il mese e il recap viene pubblicato su Notion tramite **MCP**.

## Tecnologie

.NET 9 · ASP.NET Core Minimal API · Blazor WebAssembly · SQLite + Entity Framework Core · Microsoft Agent Framework · Anthropic API · Model Context Protocol · Docker · GitHub Actions · xUnit · Playwright

## Struttura del progetto

```
LifeOS/
├── LifeOS.Api/            Backend (API)
│   ├── Agents/            agenti IA e loro strumenti + orchestratore
│   ├── Endpoints/         endpoint HTTP, un file per area
│   ├── Models/            classi = tabelle del database
│   ├── Dtos/              oggetti scambiati con il frontend
│   ├── Data/              DbContext e migrazioni EF Core
│   ├── Services/          integrazioni (Goodreads, YouTube, Notion/MCP, recap automatico)
│   └── Program.cs         avvio e configurazione
├── LifeOS.Web/            Frontend Blazor WebAssembly
│   ├── Pages/             pagine: Libri, Chat, Statistiche, Corsi
│   ├── Layout/            menu e layout
│   └── wwwroot/           file statici e configurazione (indirizzo dell'API)
├── LifeOS.Api.Tests/      test unitari (xUnit)
├── LifeOS.E2E.Tests/      test end-to-end (Playwright)
├── .github/workflows/     automatismi GitHub Actions
├── docker-compose.yml     avvio di API + frontend in Docker
├── docker-compose.e2e.yml variante per i test e2e (database usa e getta)
├── .env.example           modello delle chiavi necessarie
└── CLAUDE.md              guida dettagliata del progetto (decisioni, problemi noti, storico)
```

## Come avviarlo

### Con Docker (consigliato)

Serve [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
cp .env.example .env          # poi inserisci le chiavi nel file .env
docker compose up --build -d  # avvia API e frontend
```

- Frontend: http://localhost:5222
- API: http://localhost:5219

Il database (`data/lifeos.db`) viene creato da solo al primo avvio. Per spegnere: `docker compose down`.

**Chiavi nel `.env`**

| Variabile | Obbligatoria | A cosa serve |
|---|---|---|
| `ANTHROPIC_API_KEY` | sì | agenti IA e chat |
| `NOTION_TOKEN`, `NOTION_PARENT_PAGE_ID` | no | pubblicazione del recap mensile su Notion |
| `YOUTUBE_API_KEY` | no | creazione di corsi da playlist YouTube |

### Senza Docker

Serve il [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```bash
dotnet tool install --global dotnet-ef --version 9.0.22   # una volta sola
dotnet ef database update --project LifeOS.Api             # crea il database
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..." --project LifeOS.Api

dotnet run --project LifeOS.Api   # terminale 1 → http://localhost:5219
dotnet run --project LifeOS.Web   # terminale 2 → http://localhost:5222
```

## Test

**Test unitari** (`LifeOS.Api.Tests`): controllano la logica che non usa l'IA né il database, ad esempio l'abbinamento dei libri di una sfida, la lettura dei link e delle durate di YouTube, l'import della cronologia, il titolo del recap e lo smistamento dell'orchestratore.

```bash
dotnet build LifeOS.sln          # compila tutto e segnala eventuali errori
dotnet test LifeOS.Api.Tests     # esegue i test unitari
```

**Test end-to-end** (`LifeOS.E2E.Tests`): un browser vero (Chromium, con Playwright) apre l'app avviata in Docker e la usa come farebbe una persona (aggiunge un libro, apre le statistiche). Usano un database temporaneo, quindi non toccano i dati veri.

Con Docker Desktop acceso, un solo comando (Windows) fa tutto: spegne il LifeOS normale, avvia quello di prova, aspetta che risponda, esegue i test e riaccende il LifeOS normale.

```powershell
powershell -File run-e2e.ps1
```

Gli stessi passi a mano:

```bash
docker compose down   # il LifeOS normale usa le stesse porte
docker compose -f docker-compose.yml -f docker-compose.e2e.yml -p lifeos-e2e up -d --build
# aspetta che http://localhost:5222 risponda
dotnet build LifeOS.E2E.Tests
powershell -File LifeOS.E2E.Tests/bin/Debug/net9.0/playwright.ps1 install chromium   # solo la prima volta
dotnet test LifeOS.E2E.Tests
docker compose -p lifeos-e2e down -v   # spegne la prova e cancella il suo database
docker compose up -d                   # riaccende il LifeOS normale
```

## Automatismi

**GitHub Actions** (cartella `.github/workflows/`)

| Workflow | Quando parte | Cosa fa |
|---|---|---|
| `ci.yml` | push e pull request su `main` | compila la soluzione, esegue i test unitari, costruisce le immagini Docker |
| `e2e.yml` | push e pull request su `main` | avvia l'app in Docker ed esegue i test end-to-end con Playwright |
| `claude-review.yml` | apertura e aggiornamento di una pull request | Claude legge le modifiche e lascia commenti di code review (non modifica il codice) |
| `release.yml` | push di un tag `v*` (es. `v0.1.0`) | riesegue la CI e, se è verde, pubblica le immagini Docker su GitHub Container Registry (`ghcr.io/slokovich/lifeos-api` e `lifeos-web`) |

**Nell'app**

- **Recap mensile automatico:** in Docker, il 1° di ogni mese il recap del mese precedente viene generato dagli agenti e pubblicato su Notion. Il controllo avviene ogni 6 ore, quindi se l'app era spenta il recap esce alla prima accensione; se è già pubblicato non viene duplicato.
- **Migrazioni del database:** in Docker vengono applicate all'avvio.

## Documentazione

Tutti i dettagli (architettura, modello dei dati, decisioni prese e problemi noti) sono in [CLAUDE.md](CLAUDE.md).
