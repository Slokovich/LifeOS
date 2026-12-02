# LifeOS — Guida al progetto

> **A cosa serve questo file.** È il punto di partenza per chiunque lavori su LifeOS: persone (anche non esperte di programmazione) e assistenti IA (Claude Code, Copilot, ecc.). Spiega cos'è il progetto, com'è organizzato, come avviarlo, quali scelte sono state fatte e quali problemi sono noti.
> Claude Code lo legge automaticamente all'inizio di ogni sessione, quindi tutto ciò che è scritto qui diventa "contesto" per l'IA.

**Ultimo aggiornamento:** 2026-12-02 (README.md per GitHub, script run-e2e.ps1)
**Repository GitHub (pubblico):** https://github.com/Slokovich/LifeOS — branch principale `main`

---

## 0. Regola fondamentale: tenere aggiornato questo file

> **Perché questa sezione:** un file di istruzioni vecchio è peggio di nessun file, perché porta persone e IA a fare scelte sbagliate. Questa sezione stabilisce *quando* e *come* aggiornarlo.

**Istruzioni per gli assistenti IA (obbligatorie):**
Dopo ogni modifica rilevante al progetto, aggiorna questo file **nella stessa sessione**, prima di dichiarare il lavoro concluso. Una modifica è "rilevante" se:
- aggiunge, rimuove o rinomina file, cartelle, progetti, agenti, modelli, endpoint o pagine;
- aggiunge o aggiorna pacchetti NuGet;
- cambia la configurazione (porte, stringhe di connessione, segreti necessari, CORS…);
- crea una migrazione del database;
- introduce una convenzione o una scelta di stile/architettura;
- scopre, causa o risolve un bug o un problema.

**Cosa aggiornare:**
1. La sezione interessata (struttura, modelli, comandi…).
2. La **§9 Problemi noti**: aggiungi i nuovi problemi, segna come risolti quelli risolti (non cancellarli: spostali in "Risolti" con la soluzione).
3. La **§8 Decisioni** se hai fatto una scelta non ovvia, spiegando il *perché*.
4. La **§11 Registro modifiche** con una riga datata.
5. La data di "Ultimo aggiornamento" in cima.

**Per le persone:** se modifichi il progetto a mano, fai lo stesso. Se non sai come, chiedi a Claude: *"aggiorna CLAUDE.md con le modifiche che ho fatto"*.

---

## 1. Cos'è LifeOS

> **Perché questa sezione:** spiega lo scopo dell'app, così ogni modifica può essere valutata rispetto all'obiettivo.

LifeOS è un'**app personale** che aiuta a organizzare la vita quotidiana (sport, alimentazione, lettura, vita sociale, studio). È **multi-agente**: invece di un unico assistente, ci sono più "agenti" IA, ognuno esperto di un ambito, coordinati da un agente principale (l'orchestratore).

> **Glossario minimo**
> - **Agente IA:** un programma che usa un modello linguistico (qui Claude Haiku) per ragionare, con accesso a "strumenti" (es. leggere il database o il calendario).
> - **Orchestratore:** l'agente che riceve la richiesta dell'utente e decide quali agenti specializzati coinvolgere.
> - **API / backend:** la parte che gira "dietro le quinte": logica, database, chiamate all'IA.
> - **Frontend:** l'interfaccia che si vede nel browser.

### Gli agenti previsti

| Agente | Legge da | Cosa fa | Stato |
|---|---|---|---|
| **Orchestratore** | tutti gli agenti | Riceve la richiesta, la smista agli agenti giusti, combina le risposte | **prototipo** (2026-11-29, `Agents/OrchestratorAgent.cs`): versione "router", una chiamata breve a Claude sceglie UN agente (Libri o Apprendimento) e gli passa la conversazione; non combina ancora le risposte nella chat (#34). La pagina `/chat` passa da qui (`POST /api/agents/chat`) e mostra quale agente ha risposto. **Recap mensile** (2026-12-01, `RecapAsync`, `POST /api/recap`): qui sì combina, chiedendo il riassunto del mese a entrambi gli agenti e unendoli; e lo pubblica come sottopagina di "LifeOS recap" su Notion tramite **MCP** (`Services/NotionPublisher.cs`, client MCP del server ufficiale di Notion). **Automatico** il 1° del mese (`Services/RecapScheduler.cs`), senza duplicati |
| **Sport** | Google Calendar, `MenstrualCycle` | Pianifica allenamenti in base a impegni e fase del ciclo | da fare |
| **Cibo** | `MealLog`, impegni del calendario | Suggerisce cosa mangiare evitando ripetizioni e tenendo conto della giornata | da fare |
| **Libri** | `Book` (import CSV Goodreads) | Gestisce la reading challenge annuale (cosa vogliamo che faccia: vedi **§12**) | **prima versione funzionante**: risponde a domande su libri letti per anno e per stato e sulle challenge a numero, alfabeto e competitiva (ritmo atteso, lettere mancanti, punteggio contro Fra, piano di recupero con meno pagine); statistiche di Fra; crea/modifica challenge e liste, registra letture iniziate, finite o abbandonate (tue e di Fra, con data di inizio e/o fine) solo con la conferma dell'utente; consiglia libri partendo dalla pila dei "da leggere" e dal profilo dei gusti ricavato dai voti |
| **Sociale** | Google Calendar, `Friend` | Ricorda le sedute dallo psicologo, suggerisce uscite con gli amici | da fare |
| **Apprendimento** | `Course`, `StudySession` | Pianifica il tempo di studio nei corsi | **prototipo** (2026-11-29, `Agents/LearningAgent.cs` + `LearningTools.cs`): elenca i corsi con ore fatte/mancanti, dice quanto hai studiato in un periodo, propone (con conferma) nuovi corsi e sessioni di studio già fatte. Niente pianificazione automatica né calendario. Dal 2026-12-01 i corsi possono venire da **playlist di YouTube** e i progressi dalla **cronologia di Google Takeout** (pagina `/courses`): diventano sessioni di studio, quindi l'agente li vede senza modifiche |

---

## 2. Tecnologie usate

> **Perché questa sezione:** dice con quali strumenti è costruito il progetto e con quali versioni. Le versioni contano: pacchetti di versioni diverse possono non funzionare insieme.

| Ambito | Tecnologia | Versione | Note |
|---|---|---|---|
| Linguaggio / runtime | C# su .NET | SDK 9.0.320, target `net9.0` | |
| Backend | ASP.NET Core (Minimal API) | 9.0 | progetto `LifeOS.Api` |
| Frontend | Blazor WebAssembly | 9.0.22 | progetto `LifeOS.Web`, gira interamente nel browser |
| Database | SQLite | — | un singolo file, `lifeos.db` |
| Accesso al DB | Entity Framework Core | 9.0.22 | `Microsoft.EntityFrameworkCore.Sqlite` + `.Design` |
| Agenti | Microsoft Agent Framework | 1.27.0 | pacchetto `Microsoft.Agents.AI` |
| Modello IA | Anthropic API, Claude Haiku | — | connettore: `Microsoft.Agents.AI.Anthropic` 1.27.0 (porta l'SDK ufficiale `Anthropic` 12.53.0 e `Microsoft.Extensions.AI` 10.10.0); registrato in `Program.cs` come `IChatClient`, modello `claude-haiku-5-5` (in `appsettings.json` → `Anthropic:Model`), limite risposta `Anthropic:MaxOutputTokens` = 8000 (non abbassarlo: vedi #18) |
| MCP (Model Context Protocol) | SDK C# `ModelContextProtocol.Core` | 2.4.0 | solo la parte **client** (niente hosting); usata da `NotionPublisher` |
| Server MCP di Notion | `@notionhq/notion-mcp-server` (Node.js) | 2.6.1 | avviato da `NotionPublisher` come processo figlio (trasporto stdio). In Docker è già nell'immagine dell'API con Node.js 22 (`LifeOS.Api/Dockerfile`, fase 2, da `node:22-bookworm-slim`); con `dotnet run` parte con `npx` e serve Node.js sul PC (oggi v26). La versione va cambiata in due punti: `NotionPublisher.ServerPackage` e il Dockerfile |
| Corsi da YouTube | YouTube Data API v3 (REST, nessun pacchetto) | v3 | `Services/YouTubeService.cs` con `HttpClient`; chiave API (solo dati pubblici) in `YouTube:ApiKey`. Quota gratuita 10.000 unità/giorno, una playlist costa ~2 unità ogni 50 video |
| Markdown → HTML | Markdig | 1.5.1 | nel progetto `LifeOS.Web`, per mostrare le risposte dell'agente nella chat |
| Lettura CSV | CsvHelper | 33.0.1 | usato da `GoodreadsImportService` per leggere l'export di Goodreads |
| Documentazione API | OpenAPI | 9.0.22 | disponibile su `/openapi/v1.json` in Development |
| UI | Bootstrap | (incluso in `wwwroot/lib`) | template di default |
| Test | xUnit | `xunit` 2.9.2, `xunit.runner.visualstudio` 2.8.2, `Microsoft.NET.Test.Sdk` 17.12.0, `coverlet.collector` 6.0.2 | progetto `LifeOS.Api.Tests` (modello `dotnet new xunit`); si lanciano con `dotnet test` |
| Test end-to-end | Playwright per .NET | `Microsoft.Playwright` 1.65.1 (browser Chromium scaricato a parte) | progetto `LifeOS.E2E.Tests`: pilota un browser vero contro l'app avviata in Docker |
| Container | Docker + Docker Compose | immagini `mcr.microsoft.com/dotnet/sdk:9.0`, `aspnet:9.0`, `nginx:1.27-alpine` | facoltativo: alternativa a `dotnet run` (vedi §5) |

> **Regola:** i pacchetti `Microsoft.EntityFrameworkCore.*` e `Microsoft.AspNetCore.*` devono restare sulla **stessa versione 9.0.x**. Non aggiornarli alla 10.x senza prima portare tutto il progetto a .NET 10.

---

## 3. Struttura delle cartelle

> **Perché questa sezione:** aiuta a capire dove si trova ogni cosa e dove mettere il codice nuovo.

```
LifeOS/
├── CLAUDE.md                  ← questo file
├── README.md                  ← presentazione per GitHub: cosa fa, struttura, avvio, test, automatismi (sintesi di questo file)
├── run-e2e.ps1                ← esegue i test e2e in locale con un comando (stessi passi di e2e.yml, poi riaccende il LifeOS normale)
├── LifeOS.sln                 ← "soluzione": raggruppa i due progetti (aprila con Visual Studio)
├── docker-compose.yml         ← avvia API + frontend in Docker con un comando (§5)
├── docker-compose.e2e.yml     ← solo per i test e2e: sostituisce data/ con un volume usa e getta (§5)
├── .dockerignore              ← file da non copiare nelle immagini (bin, obj, db, segreti)
├── .env.example               ← modello del file .env (il .env vero, con la chiave, NON va su git)
├── .github/workflows/ci.yml   ← CI su GitHub Actions: a ogni push/PR su main compila .NET, esegue i test e costruisce le immagini Docker (§5)
├── .github/workflows/release.yml ← CD: a ogni tag v* costruisce e pubblica le immagini Docker su GHCR (§5)
├── .github/workflows/e2e.yml  ← test end-to-end a ogni push/PR su main: Docker + Playwright (§5)
├── .github/workflows/claude-review.yml ← code review di Claude su ogni PR (commenti sulla PR, nessuna modifica al codice) (§5)
├── data/                      ← database usato da Docker (volume; escluso da git)
│
├── LifeOS.Api/                ← BACKEND (server)
│   ├── Program.cs             ← punto di avvio: registra servizi, DB, endpoint (con Database:MigrateOnStartup applica le migrazioni all'avvio)
│   ├── Dockerfile             ← immagine Docker dell'API (compilazione .NET + Node.js e server MCP di Notion + runtime)
│   ├── LifeOS.Api.csproj      ← elenco pacchetti NuGet e impostazioni del progetto (UserSecretsId = nome della cartella dei segreti, non è un segreto)
│   ├── LifeOS.Api.http        ← richieste HTTP di prova (eseguibili da VS / VS Code)
│   ├── appsettings.json       ← configurazione (stringa di connessione, log)
│   ├── appsettings.Development.json ← configurazione solo in sviluppo
│   ├── Properties/launchSettings.json ← porte e profili di avvio
│   ├── Agents/                ← un file per agente + orchestratore (oggi: BookAgent.cs + BookTools.cs; LearningAgent.cs + LearningTools.cs; OrchestratorAgent.cs, che sceglie l'agente)
│   ├── Endpoints/             ← un file per area con gli endpoint HTTP (oggi: BookEndpoints.cs → /api/books e /api/books/import; ReaderEndpoints.cs → GET /api/readers e POST /api/readers/{nome}/import; CourseEndpoints.cs → GET /api/courses, POST /api/courses/youtube (corso da playlist), POST /api/courses/youtube/history (cronologia di Takeout); PendingEndpoints.cs → /api/pending/{id}/confirm|reject; StatsEndpoints.cs → GET /api/stats/books?year= (statistiche per i grafici, sola lettura); AiEndpoints.cs → POST /api/agents/chat (conversazione tramite l'orchestratore, usata da /chat), POST /api/recap?month=2026-11 (recap del mese, senza month = mese scorso) e POST /api/agents/books (agente Libri diretto, per le prove))
│   ├── Models/                ← classi che rappresentano le tabelle del DB (le challenge: Challenge astratta + CountChallenge, AlphabetChallenge; ChallengeProgress è solo il risultato di un calcolo)
│   ├── Dtos/                  ← classi che servono solo a trasportare dati tra frontend e API, non sono tabelle (oggi: ChatMessageDto, ProposalDto, AgentReply, RecapDto, CourseDto con AddYouTubeCourseRequest, ReadingStatsDto con PersonStatsDto e CompetitionDto)
│   ├── Data/                  ← LifeOSDbContext + Migrations/ (migrazioni generate da EF: non modificarle a mano)
│   └── Services/              ← integrazioni esterne (oggi: GoodreadsImportService.cs = import CSV; PendingActionService.cs = crea/conferma/rifiuta le modifiche proposte dagli agenti; ReadingQueries.cs = query comuni "libri letti nell'anno" e challenge, usate da BookTools e StatsEndpoints; NotionPublisher.cs = client MCP che pubblica il recap su Notion (o aggiorna la pagina se c'è già); RecapService.cs = recap completo, generato + pubblicato, usato dall'endpoint e da RecapScheduler.cs = servizio in background che pubblica da solo il recap del mese scorso; YouTubeService.cs = playlist e durate dalla YouTube Data API; WatchHistoryImporter.cs = cronologia di Takeout → video visti e sessioni di studio); in futuro Google Calendar
│
├── LifeOS.Api.Tests/          ← TEST AUTOMATICI (xUnit) del backend; riferimento a LifeOS.Api, non finisce nell'app
│   ├── BookMatchingTests.cs   ← 6 test delle regole di abbinamento dei libri della sfida (BookMatching)
│   ├── YouTubeServiceTests.cs ← 10 test: id di playlist e video dai link, durate ISO 8601
│   ├── WatchHistoryImporterTests.cs ← 4 test: lettura di watch-history.json, una sessione per corso e giorno
│   ├── RecapServiceTests.cs   ← 6 test: titolo del recap (riconosce i duplicati) e pulizia del testo prima di Notion
│   └── LearningTests.cs       ← 7 test: lettura della scelta dell'orchestratore (ParseRoute, 5 casi), etichette delle risposte degli altri agenti (ForAgent), conteggio dei minuti di studio
│
├── LifeOS.E2E.Tests/          ← TEST END-TO-END (xUnit + Playwright): nessun riferimento all'API, usa il browser
│   └── BooksPageTests.cs      ← aggiunta di un libro da /books; caricamento di /stats
│
└── LifeOS.Web/                ← FRONTEND (Blazor WebAssembly, ancora template di default)
    ├── Program.cs             ← avvio dell'app nel browser, registra HttpClient
    ├── Dockerfile, nginx.conf ← immagine Docker: i file pubblicati serviti da nginx
    ├── App.razor              ← router: decide quale pagina mostrare per ogni URL
    ├── _Imports.razor         ← "using" comuni a tutte le pagine
    ├── Layout/                ← struttura della pagina (menu laterale, layout)
    ├── Models/                ← classi dei dati come li vede il frontend (oggi: BookItem, ImportResultItem, ChatMessageItem, ChatReplyItem, ProposalItem, ReadingStatsItem, CourseItem con WatchHistoryResultItem)
    ├── Pages/                 ← pagine: Home (template), Books (/books: elenco, aggiunta libri, import CSV Goodreads tuo e di un'altra persona, es. Fra), Chat (/chat: conversazione con gli agenti tramite l'orchestratore; sopra ogni risposta "Agente: ..."), Stats (/stats: riquadri e grafici SVG, tu e Fra a confronto, con Stats.razor.css), Courses (/courses: corsi con barra di avanzamento, aggiunta da playlist YouTube, import della cronologia di Takeout)
    └── wwwroot/               ← file statici: index.html, appsettings.json (ApiBaseUrl), CSS, icone, Bootstrap
```

`bin/` e `obj/` (in entrambi i progetti) contengono i file generati dalla compilazione: **non vanno modificati né salvati in git**.

### Dove mettere il codice nuovo
- Nuovo agente → `LifeOS.Api/Agents/<Nome>Agent.cs`
- Nuovi endpoint HTTP → `LifeOS.Api/Endpoints/<Area>Endpoints.cs` (metodo `Map<Area>Endpoints` richiamato da `Program.cs`)
- Nuova tabella → classe in `LifeOS.Api/Models/` + `DbSet` e configurazione in `Data/LifeOSDbContext.cs` + migrazione
- Integrazione esterna (API, file) → `LifeOS.Api/Services/`
- Nuova pagina web → `LifeOS.Web/Pages/<Nome>.razor` + link in `Layout/NavMenu.razor`

---

## 4. Database

> **Perché questa sezione:** descrive quali dati salva l'app e come sono collegati. È il "vocabolario" condiviso da tutti gli agenti.

Il database è un file SQLite (`lifeos.db`). Il percorso è definito in `appsettings.json` → `ConnectionStrings:LifeOS` = `Data Source=lifeos.db` (percorso relativo: il file viene creato nella cartella da cui si avvia l'API, normalmente `LifeOS.Api/`).
**Con Docker** il database è un altro file: `data/lifeos.db` (volume, vedi `docker-compose.yml`). Il 2026-11-06 è stato creato copiando `LifeOS.Api/lifeos.db`; da lì in poi i due file sono **indipendenti** (vedi §9 #27).

`Data/LifeOSDbContext.cs` è la classe che "traduce" tra oggetti C# e tabelle; è registrata in `Program.cs` con `AddDbContext`.

### Tabelle (modelli in `Models/`)

| Modello | Tabella | Usato da | Campi principali | Note |
|---|---|---|---|---|
| `MealLog` | `MealLogs` | Cibo | `EatenAt`, `Type` (Breakfast/Lunch/Dinner/Snack), `Description` (max 500), `Calories?`, `Notes?` | indice su `EatenAt` |
| `MenstrualCycle` | `MenstrualCycles` | Sport | `StartDate`, `PeriodEndDate?`, `CycleLengthDays?`, `Notes?` | `StartDate` unico; un record = un ciclo |
| `Book` | `Books` | Libri | `GoodreadsId?`, `Title`, `Author`, `AuthorLastFirst?` ("Cognome, Nome", colonna "Author l-f" del CSV), `Isbn13?`, `Pages?`, `MyRating` (`decimal` 0–5, anche 3.5 o 2.25), `Status` (ToRead/Reading/Read/Abandoned), `DateAdded?`, `DateStarted?` (inizio lettura, solo dalla chat: non è nel CSV), `DateRead?` | `GoodreadsId` unico → evita duplicati reimportando il CSV |
| `Challenge` (astratta) → `CountChallenge`, `AlphabetChallenge` | `Challenges` (tabella unica, TPH) | Libri | `Name`, `Year`, `CreatedAt`, `Kind` (colonna discriminante: `Count`/`Alphabet`), `TargetBooks?` (solo Count) | metodo astratto `Evaluate(libriLettiNellAnno, oggi)` → `ChallengeProgress`; `IsGoalReached()`. Al massimo una per tipo per anno (controllo in `PendingActionService`). Scritte solo dopo conferma (`PendingAction`). Alfabeto: iniziale del **cognome**, 26 lettere A-Z, accenti ignorati |
| `CompetitiveChallenge` (sottoclasse di `Challenge`) | `Challenges` (`Kind` = `Competitive`) | Libri | `OpponentId` → `Reader` (Restrict), `Items` | sfida contro un'altra persona su una lista fissa con punti per libro, anno solare; vince chi ha più punti a fine anno |
| `ChallengeListItem` | `ChallengeListItems` | Libri | `ChallengeId`, `Title`, `Author?`, `Points` (`decimal`, 0,5–10, 5 se non indicato), `AnyBookByAuthor` | libro della lista di una sfida; eliminando la sfida si elimina la lista (cascade). Regole di `BookMatching`: senza autore → titolo normalizzato identico (senza accenti, maiuscole, punteggiatura, sottotitolo); con autore → cognome presente nell'autore letto **e** un titolo è l'inizio (o la fine) dell'altro ("Jurassic Park (Jurassic Park, #1)", "M. Il figlio del secolo"); `AnyBookByAuthor` → vale un libro qualsiasi di quell'autore (es. Asimov). L'autore serve anche a escludere edizioni diverse (Ben-Hur per ragazzi di Dirk Maggs ≠ Lew Wallace) |
| `Reader` | `Readers` | Libri | `Name` (unico, max 100) | un'altra persona che legge (es. Fra); creata confermando una sfida o una sua lettura, o importando il suo CSV |
| `ReaderBook` | `ReaderBooks` | Libri | `ReaderId`, `GoodreadsId?`, `Title`, `Author`, `AuthorLastFirst?`, `Pages?`, `MyRating`, `Status`, `DateStarted?`, `DateRead?`, `DateAdded?`, `ReadYearUnknown` | i libri di un `Reader`, separati da `Books`; un libro letto **senza** `DateRead` conta per l'anno di `DateAdded` (data di registrazione in chat o "Date Added" del CSV), **tranne** se `ReadYearUnknown` (letto senza data e aggiunto su Goodreads in un anno passato: non conta per nessun anno); indice unico (`ReaderId`, `GoodreadsId`) per reimportare senza duplicati. `Book` e `ReaderBook` implementano `IReadingRecord` |
| `PendingAction` | `PendingActions` | tutti gli agenti | `Type` (SetChallengeGoal, CreateAlphabetChallenge, CreateCompetitiveChallenge, AddChallengeItem, AddReaderBook, AddMyBook; agente Apprendimento: AddCourse, AddStudySession), `PayloadJson`, `Summary`, `Status` (Pending/Confirmed/Rejected), `CreatedAt`, `ResolvedAt?` | modifiche proposte dagli agenti in attesa di conferma (§12.1 regola 2); indice su `Status` |
| `Friend` | `Friends` | Sociale | `Name`, `LastSeen?`, `DesiredFrequencyDays?`, `Interests?`, `Notes?` | |
| `Course` | `Courses` | Apprendimento | `Title`, `Topic`, `Platform`, `TotalHours`, `IsCompleted`, `YouTubePlaylistId?` (max 64, unico) | ha molte `StudySession` e, se importato da YouTube, molti `CourseVideo` |
| `CourseVideo` | `CourseVideos` | Apprendimento | `CourseId`, `YouTubeVideoId` (max 20), `Title` (max 300), `Position`, `DurationSeconds`, `WatchedAt?` | video di un corso di YouTube; `WatchedAt` = prima visione secondo la cronologia di Takeout (ora italiana), si riempie una volta sola; indice unico (`YouTubeVideoId`, `CourseId`); cascade con il corso |
| `StudySession` | `StudySessions` | Apprendimento | `CourseId`, `ScheduledStart`, `PlannedMinutes`, `ActualMinutes?`, `IsCompleted`, `Notes?` | eliminando un corso si eliminano le sue sessioni (cascade) |

`?` = campo facoltativo (può essere vuoto).

### Migrazioni
Una **migrazione** è uno script generato automaticamente che crea o modifica le tabelle nel DB per farle corrispondere ai modelli. Migrazioni esistenti (in `LifeOS.Api/Data/Migrations/`):

| Migrazione | Cosa fa |
|---|---|
| `20261102133805_InitialCreate` | Crea le 6 tabelle (MealLogs, MenstrualCycles, Books, Friends, Courses, StudySessions) e i relativi indici. |
| `MakeBookRatingDecimal` | Cambia `Books.MyRating` da intero a `decimal` (in SQLite è salvato come testo). Applicata il 2026-11-03. |
| `AddReadingChallenge` | Crea la tabella `ReadingChallenges` con indice unico su `Year`. Applicata il 2026-11-03. |
| `AddPendingActions` | Crea la tabella `PendingActions` (proposte in attesa di conferma). Applicata il 2026-11-03. |
| `ChallengeHierarchy` | Crea `Challenges` (TPH), aggiunge `Books.AuthorLastFirst`, **copia** gli obiettivi da `ReadingChallenges` come challenge `Count` e poi elimina `ReadingChallenges`. **Modificata a mano** (vedi §8). Applicata il 2026-11-03: l'obiettivo 60/2026 è stato conservato. |
| `CompetitiveChallenge` | Crea `Readers`, `ReaderBooks`, `ChallengeListItems` e la colonna `Challenges.OpponentId`. Applicata il 2026-11-04. |
| `DecimalChallengePoints` | `ChallengeListItems.Points` da intero a decimale, `Author` facoltativo. Applicata il 2026-11-04 (tabella vuota). |
| `ListItemAnyAuthorAndReaderDateAdded` | Aggiunge `ChallengeListItems.AnyBookByAuthor` e `ReaderBooks.DateAdded`. Applicata il 2026-11-04. |
| `AddDateStarted` | Aggiunge `DateStarted` (data di inizio lettura) a `Books` e `ReaderBooks`. Applicata il 2026-11-04. |
| `ReaderBookYearUnknown` | Aggiunge `ReaderBooks.ReadYearUnknown`. Applicata il 2026-11-04. |
| `AddCourseVideos` | Aggiunge `Courses.YouTubePlaylistId` (indice unico) e la tabella `CourseVideos`. Solo aggiunte, nessun dato toccato. Applicata da Docker all'avvio il 2026-12-01 (copia del DB prima, nello scratchpad della sessione). |

I file in `Migrations/` sono tre: la migrazione (`..._InitialCreate.cs`), il suo `.Designer.cs` e `LifeOSDbContextModelSnapshot.cs` (fotografia dei modelli, usata da EF per calcolare la differenza alla prossima migrazione). Vanno **committati** su git. Il file `lifeos.db` invece **no** (è già nel `.gitignore`). EF crea anche due tabelle di servizio, `__EFMigrationsHistory` (migrazioni già applicate) e `__EFMigrationsLock` (blocco temporaneo durante l'applicazione).
Il database è stato creato (`dotnet ef database update`) il 2026-11-02; per ricrearlo da zero basta cancellare `lifeos.db*` (solo con conferma dell'utente, vedi §10) e rieseguire il comando.

---

## 5. Come avviare il progetto

> **Perché questa sezione:** i comandi pronti da copiare per compilare, avviare e gestire il database.

Tutti i comandi vanno eseguiti nella cartella principale `LifeOS/`.

```bash
# Compilare tutto (verifica che non ci siano errori)
dotnet build LifeOS.sln

# Avviare il backend  → http://localhost:5219  (profilo https: https://localhost:7290)
dotnet run --project LifeOS.Api

# Avviare il frontend → http://localhost:5222  (profilo https: https://localhost:7232)
dotnet run --project LifeOS.Web
```

Backend e frontend sono due programmi separati: per usarli insieme vanno avviati entrambi (due terminali).

> **Dopo ogni `dotnet build` riavvia il frontend** (Ctrl+C e di nuovo `dotnet run --project LifeOS.Web`): il server di sviluppo di Blazor conosce solo i file presenti quando è partito; la compilazione crea file con nomi nuovi e la pagina resta bloccata su "Loading" (nel browser: 404 su `_framework/LifeOS.Web.<codice>.wasm`). Anche l'API va riavviata per vedere le modifiche, e se è accesa la build fallisce perché il file `LifeOS.Api.exe` è bloccato.

### In alternativa: avviare con Docker
Serve **Docker Desktop** installato e acceso. Una sola volta: copiare `.env.example` in `.env` e metterci la chiave Anthropic (`ANTHROPIC_API_KEY=sk-ant-...`). Il `.env` è nel `.gitignore`.
```bash
docker compose up --build -d   # costruisce le immagini e avvia API + frontend in background
docker compose logs -f api     # guarda i log dell'API (Ctrl+C per uscire dai log)
docker compose down            # spegne tutto (i dati in data/ restano)
```
Poi apri http://localhost:5222 (API su http://localhost:5219, stesse porte di `dotnet run`: non usare i due modi insieme). Dopo una modifica al codice rieseguire `docker compose up --build -d`. In Docker l'API gira in ambiente **Production** (niente OpenAPI, niente user-secrets: la chiave arriva da `.env` come variabile `Anthropic__ApiKey`) e applica da sola le migrazioni all'avvio (`Database__MigrateOnStartup`). Su un altro PC: `git clone`, creare il `.env`, `docker compose up --build -d` (il database parte vuoto se `data/` non c'è).

### Notion (recap mensile)
Facoltativo: senza, `POST /api/recap` genera il recap ma non lo pubblica. Configurato il 2026-12-01.
1. In Notion: Impostazioni → Connessioni → **dev connection** (integrazione interna) chiamata `LifeOS`; copiare il token (`ntn_...`). Non il *personal access token* (vede tutto il workspace) né "Notion MCP"/"Custom MCP connection" (servono ad altro, vedi §8).
2. Creare la pagina "LifeOS recap" e collegarla: menu **•••** → **Connections** → **LifeOS**. Senza questo passo la connessione non vede la pagina (404 "Make sure the relevant pages... are shared"); attenzione a collegare la connessione giusta (successo il 2026-12-01).
3. Nel `.env`: `NOTION_TOKEN=ntn_...` e `NOTION_PARENT_PAGE_ID=` (le 32 cifre esadecimali in fondo al link della pagina). `docker-compose.yml` li passa all'API come `Notion__Token` e `Notion__ParentPageId`. Con `dotnet run`: `dotnet user-secrets set "Notion:Token" ...` e `"Notion:ParentPageId"`.
**In automatico:** in Docker (`Recap__AutoPublish: "true"` in `docker-compose.yml`) il recap del mese scorso si pubblica da solo il 1° del mese; nei log: `docker compose logs api | grep -A1 RecapScheduler` ("già su Notion, niente da fare" oppure "pubblicato: <link>"). Con `dotnet run` è spento.
**A mano** (per rifarlo o per un mese passato): `curl -X POST "http://localhost:5219/api/recap?month=2026-11"` (`&publish=false` per non scrivere su Notion). Se il mese è già pubblicato la pagina viene **aggiornata** (`notionReplaced: true`), non duplicata.

### YouTube (corsi e progressi)
1. **Chiave API:** Google Cloud Console → il progetto (lo stesso di Google Calendar va bene) → API e servizi → Libreria → abilitare **YouTube Data API v3** → Credenziali → Crea credenziali → **Chiave API**, limitata a quella sola API. Nel `.env`: `YOUTUBE_API_KEY=AIza...` (`docker-compose.yml` la passa come `YouTube__ApiKey`). Non serve OAuth: la chiave legge solo dati pubblici.
2. **Corso:** in `/courses` incollare il link di una playlist (contiene `list=`); LifeOS crea il corso con i video e la durata totale esatta.
3. **Progressi:** [Google Takeout](https://takeout.google.com) → deselezionare tutto → YouTube → solo *cronologia*, formato **JSON** (di default è HTML) → scaricare lo zip e caricare `watch-history.json` in `/courses`. Si può ripetere: contano solo i video visti per la prima volta. **Il file contiene tutta la cronologia: non metterlo nella cartella del progetto** (repository pubblico).

### Salvare le modifiche su GitHub
Dal 2026-11-29 si lavora **con un branch e una pull request** per ogni modifica, non con push diretti su `main`:
```bash
git switch -c tipo/descrizione   # nuovo branch e ci si sposta sopra (tipo: feature, fix, docs, ci, test, refactor)
git status                       # cosa è cambiato rispetto all'ultimo salvataggio
git add -A                       # prepara tutte le modifiche
git commit -m "Descrizione breve" # crea un "punto di salvataggio" locale
git push -u origin tipo/descrizione   # primo push del branch (poi basta git push)
gh pr create --fill              # apre la pull request verso main (la CI parte da sola)
# dopo review e merge su GitHub:
git switch main; git pull; git branch -d tipo/descrizione
```
**CI (GitHub Actions):** dopo ogni `git push` su `main` GitHub esegue `.github/workflows/ci.yml` su una macchina pulita: `dotnet restore` + `dotnet build` (Release), `dotnet test LifeOS.Api.Tests` (solo i test unitari, `--no-build`: gli e2e hanno bisogno dell'app accesa e girano in `e2e.yml`) e `docker compose build` (con una `ANTHROPIC_API_KEY` finta: serve solo perché `docker-compose.yml` la esige). Risultato nella scheda **Actions** del repository o con `gh run list`. Si può avviare a mano (`workflow_dispatch`). Parte anche su ogni pull request verso `main`: prima del merge controllare che sia verde.

**Code review di Claude:** `.github/workflows/claude-review.yml` (action `anthropics/claude-code-action@v1`) parte quando si apre una PR e a ogni nuovo push sulla PR: Claude legge le modifiche e lascia commenti in italiano seguendo questo file. Può **solo** leggere la PR e commentare (`--allowedTools`). Modello `claude-haiku-5-5` (`--model` in `claude_args`), lo stesso dell'app e più economico; senza `--model` l'action usa Opus (visto nel log della PR #5). **Il secret va impostato senza caratteri in più** (vedi #31): il modo più sicuro è `gh secret set ANTHROPIC_API_KEY` e incollare la chiave quando lo chiede. Servono la **Claude GitHub App** installata sul repository e il secret `ANTHROPIC_API_KEY` (Settings → Secrets and variables → Actions; creato il 2026-11-29). Costo: qualche centesimo a PR sulla stessa chiave dell'app (vedi #16 per la scadenza: rinnovarla anche nel secret). I commenti vanno valutati, non applicati a occhi chiusi. Nota: sulla PR che **modifica** il workflow la review fallisce, perché l'action esige che il file sia identico a quello su `main`.

**Release (immagini Docker su GHCR):** `.github/workflows/release.yml` parte solo al push di un **tag di versione** (`v*`, es. `v0.1.0`): prima esegue tutta la CI richiamando `ci.yml` come **workflow riutilizzabile** (`workflow_call`, con l'input `skip_docker: true` per non costruire le immagini due volte) e solo se è verde (`needs: ci`) costruisce le due immagini e le pubblica su GitHub Container Registry come `ghcr.io/slokovich/lifeos-api` e `ghcr.io/slokovich/lifeos-web`, ciascuna con il tag della versione e `latest` (nomi tutti minuscoli). Accesso con il `GITHUB_TOKEN` automatico (`packages: write`): nessun secret da creare. Le immagini non contengono database né segreti (`.dockerignore`); la chiave arriva all'avvio dal `.env`. Per pubblicare una versione, da `main` aggiornato:
```bash
git tag v0.1.0            # etichetta l'ultimo commit con il numero di versione
git push origin v0.1.0    # manda il tag su GitHub: parte release.yml
```
Le immagini compaiono nella sezione **Packages** del profilo GitHub. **Dopo il primo rilascio** controllare la visibilità di `lifeos-api` e `lifeos-web` (Package settings → Danger Zone → Change visibility): i pacchetti creati con `GITHUB_TOKEN` possono nascere privati, e allora `docker pull` da un altro PC richiede `docker login ghcr.io`. Possono essere pubblici: non contengono dati né segreti. Idee future dalla review: un *smoke test* (avviare il container e controllare che risponda) prima di pubblicare (vedi #28), e `latest` solo per le versioni definitive (non per `-rc`). Numeri di versione nella forma `vMAGGIORE.MINORE.CORREZIONE` (versionamento semantico).

**Test end-to-end (`LifeOS.E2E.Tests`, workflow `e2e.yml`):** **Con un comando:** `powershell -File run-e2e.ps1` (fa tutti i passi qui sotto, anche se un test fallisce). un browser Chromium senza finestra (Playwright) apre l'app avviata in Docker e fa ciò che farebbe una persona. Il database è un **volume usa e getta** (`docker-compose.e2e.yml` sostituisce `./data:/data` con `!override`, che richiede Docker Compose 2.24.4 o successivo), quindi i test non toccano mai i dati veri. Niente chat nei test (costerebbe token e le risposte non sono ripetibili). In locale, con Docker Desktop acceso:
```bash
docker compose down                     # spegne il LifeOS normale: usa le stesse porte (5219/5222)
docker compose -f docker-compose.yml -f docker-compose.e2e.yml -p lifeos-e2e up -d --build
dotnet build LifeOS.E2E.Tests
powershell -File LifeOS.E2E.Tests/bin/Debug/net9.0/playwright.ps1 install chromium   # solo la prima volta
dotnet test LifeOS.E2E.Tests
docker compose -p lifeos-e2e down -v    # spegne e cancella il database di prova
docker compose up -d                    # riaccende il LifeOS normale
```
**Attenzione:** non tenere acceso il LifeOS normale durante gli e2e. Il frontend ha l'indirizzo dell'API fisso (`localhost:5219`, #32): con le porte cambiate, il frontend di prova scriverebbe nell'API vera. Per vedere il browser mentre il test gira: `LaunchAsync(new() { Headless = false, SlowMo = 500 })` (riga commentata nei test; non in CI).

Test unitari in locale: `dotnet test LifeOS.Api.Tests`. **Non** `dotnet test` dalla radice: lancerebbe anche `LifeOS.E2E.Tests`, che senza l'ambiente e2e acceso fallisce (vedi sopra).

La GitHub CLI è in `C:\Program Files\GitHub CLI\gh.exe` (login già fatto come `Slokovich`).

### Database (prima volta)
```bash
# 1. Installare lo strumento EF Core (una sola volta per PC; già installato su questo PC, versione 9.0.22)
dotnet tool install --global dotnet-ef --version 9.0.22

# 2. Creare una migrazione dopo ogni modifica ai modelli
dotnet ef migrations add <NomeDescrittivo> --project LifeOS.Api --output-dir Data/Migrations

# 3. Applicare le migrazioni al database (crea lifeos.db se non esiste)
dotnet ef database update --project LifeOS.Api
```

### Segreti (chiavi API)
Le chiavi **non vanno mai** in `appsettings.json` o nel codice. Usare *user-secrets* (salvati fuori dal progetto, solo sul proprio PC):
```bash
dotnet user-secrets init --project LifeOS.Api
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..." --project LifeOS.Api
```
Nel codice si leggono con `builder.Configuration["Anthropic:ApiKey"]`.

---

## 6. Come funziona (architettura)

> **Perché questa sezione:** descrive come le parti dovranno parlare tra loro. Serve a non prendere strade incompatibili.

```
Browser (LifeOS.Web, Blazor)
        │  HTTP/JSON
        ▼
LifeOS.Api ──► Orchestratore ──► Agenti (Sport, Cibo, Libri, Sociale, Apprendimento)
        │                              │                │
        ▼                              ▼                ▼
   SQLite (lifeos.db)            Anthropic API     Google Calendar
```

- Il **frontend** non accede mai direttamente al DB né all'IA: passa sempre dall'API.
- Ogni **agente** riceve strumenti (*tools*) solo per i dati che gli servono (es. l'agente Libri legge solo `Books`).
- L'**orchestratore** è l'unico punto d'ingresso per le richieste in linguaggio naturale. Oggi (prototipo) fa da *router*: `RouteAsync` chiede a Claude, senza strumenti e con al massimo 10 token di risposta, "libri" o "apprendimento" guardando gli ultimi 3 messaggi; `ParseRoute` legge la risposta (se non riconosciuta → Libri); poi passa la cronologia all'agente scelto con `ForAgent`, che **etichetta le risposte degli altri agenti** ("[Risposta dell'agente libri, NON tua...]"; la chat rimanda il campo `agent` di ogni risposta), e chiama il suo `AskAsync`; restituisce la sua `AgentReply` con `Agent` = il nome. Le proposte con Conferma/Rifiuta funzionano per entrambi perché passano tutte da `PendingActionService`. **Recap mensile** (`RecapAsync(anno, mese)`): catena in 3 passi con più agenti. (1) l'agente Libri riassume il mese con `GetMonthSummary` e `GetChallengeProgress`; (2) l'agente Apprendimento con `GetStudySummary` e `GetCourses`; (3) una chiamata senza strumenti unisce i due testi in Markdown, con il divieto di cambiare o aggiungere numeri. I passi 1 e 2 sono in sequenza, non in parallelo, perché i due agenti condividono lo stesso `LifeOSDbContext` (non regge operazioni contemporanee). `RecapDto` restituisce anche i due riassunti intermedi, per controllare a mano il testo finale. Poi l'endpoint pubblica il recap su Notion con **MCP**: `NotionPublisher` avvia il server MCP di Notion come processo figlio (comando `Notion:McpCommand`, di default `npx -y @notionhq/notion-mcp-server@2.6.1`), gli passa il token nella variabile d'ambiente `NOTION_TOKEN` (mai sulla riga di comando) e chiama due strumenti: `API-post-page` (sottopagina con il titolo, preso dalla prima riga `# ...` del recap) e `API-update-page-markdown` (`replace_content` con il resto del Markdown). Prima di creare la pagina cerca tra le sottopagine (`API-get-block-children`) una con lo stesso titolo: se c'è ne sostituisce il contenuto (niente duplicati). Il titolo lo decide il codice (`OrchestratorAgent.RecapTitle`, es. "Recap di novembre 2026"), non Claude, proprio perché deve essere sempre identico. Se la pubblicazione fallisce il recap si restituisce lo stesso, con il motivo in `NotionError`. **Recap automatico:** `RecapScheduler` (un `BackgroundService`, registrato con `AddHostedService`) parte con l'API, aspetta un minuto e poi ogni 6 ore controlla se il recap del mese scorso è su Notion; se manca chiama `RecapService` (generazione + pubblicazione). Crea uno *scope* a ogni controllo perché agenti e database sono servizi "scoped" (vivono una richiesta), mentre il servizio vive quanto l'API. **Per aggiungere un agente:** classe `<Nome>Agent` + `<Nome>Tools` sul modello di `LearningAgent`, registrazione in `Program.cs`, una riga nel prompt di `RouteAsync` e un ramo in `OrchestratorAgent.AskAsync`.

### 6.1 Come è fatto il frontend (Blazor WebAssembly)

> **Perché questa sottosezione:** chi apre `LifeOS.Web` trova file HTML e CSS e può pensare che il frontend non sia in Blazor. Qui si spiega perché ci sono e come si combinano.

**Blazor sostituisce JavaScript con C#, non HTML e CSS.** Il browser sa mostrare solo HTML e CSS: qualunque tecnologia web, Blazor compreso, alla fine produce quelli.

| Linguaggio | A cosa serve | In LifeOS |
|---|---|---|
| **HTML** | struttura (titoli, pulsanti, tabelle, moduli) | dentro i file `.razor` |
| **CSS** | aspetto (colori, spazi, disposizione) | `app.css`, file `.razor.css`, Bootstrap |
| **C#** | logica (clic, dati, chiamate all'API) | dentro i blocchi `@code { }` dei file `.razor` |
| **JavaScript** | — | **non si scrive**; solo `blazor.webassembly.js` (avvio di Blazor) |

**Come funziona all'avvio**
1. Il browser scarica `wwwroot/index.html`, un guscio quasi vuoto.
2. `index.html` carica `_framework/blazor.webassembly.js`, che scarica il runtime .NET e il codice C# compilato (WebAssembly) ed esegue tutto **dentro il browser**.
3. `Program.cs` inserisce il componente `App` in `<div id="app">`; da lì Blazor disegna e aggiorna la pagina da solo.

**I tipi di file**
- **`.razor`** — un *componente*: HTML + C# nello stesso file. Se contiene `@page "/indirizzo"` è una **pagina** (in `Pages/`), altrimenti è un pezzo riutilizzabile (es. `NavMenu`, `MainLayout` in `Layout/`). Esempio:
  ```razor
  <button @onclick="Aumenta">Clic</button>   @* HTML *@
  <p>Valore: @valore</p>                      @* @ inserisce un valore C# *@
  @code {
      private int valore = 0;                  // C#
      private void Aumenta() => valore++;      // Blazor ridisegna la pagina da solo
  }
  ```
- **`.razor.css`** — stile *isolato*: vale **solo** per il componente con lo stesso nome (es. `NavMenu.razor.css` → solo `NavMenu.razor`). Blazor li unisce nel file generato `LifeOS.Web.styles.css`.
- **`wwwroot/css/app.css`** — stile **globale**, vale per tutta l'app.
- **`wwwroot/index.html`** — pagina ospite: si modifica solo per titolo, lingua, icona o per aggiungere un foglio di stile.
- **`wwwroot/lib/bootstrap/`** — libreria CSS esterna (pulsanti, tabelle, griglia). Si usa tramite le classi (`class="btn btn-primary"`), **non si modifica**.
- **`_Imports.razor`** — `@using` validi per tutti i componenti.

**Regole per il frontend**
- Nuova pagina → `Pages/<Nome>.razor` con `@page "/nome"` + link in `Layout/NavMenu.razor`.
- Pezzo riutilizzabile in più pagine → componente in una cartella `Components/` (da creare quando serve).
- Stile di un solo componente → file `<Nome>.razor.css` accanto; stile comune → `app.css`. Prima di scrivere CSS, controlla se basta una classe Bootstrap.
- Logica complessa o chiamate all'API → non nel `.razor`, ma in una classe di servizio C# (`Services/`, da creare) iniettata con `@inject`.
- JavaScript solo se indispensabile (es. una libreria esterna senza equivalente .NET), tramite `IJSRuntime`; documentarlo in §8.
- Il frontend parla **solo** con `LifeOS.Api` via HTTP/JSON, mai direttamente con DB o IA.

---

## 7. Convenzioni di codice e stile

> **Perché questa sezione:** codice scritto sempre allo stesso modo è più facile da leggere e modificare, per persone e IA.

**Lingua**
- Codice (nomi di classi, proprietà, metodi, tabelle, enum): **inglese**.
- Commenti XML (`/// <summary>`), testi visibili all'utente, documentazione: **italiano**.

**Commenti (obbligatori)**
- Ogni pezzo di codice, nuovo o modificato, va **commentato in italiano** spiegando *cosa fa* e, quando non è ovvio, *perché*. Chi legge può non essere un programmatore esperto.
- C#: `/// <summary>` su classi, proprietà e metodi pubblici; `//` per i passaggi interni. Nei file lunghi, separatori di sezione come `// ─── 1. TITOLO ───`.
- Razor (`.razor`): `@* commento *@` per l'HTML, `//` dentro i blocchi `@code { }`.
- Il codice demo del template va segnalato come tale ("DEMO del template, da eliminare").
- Quando cambi il codice, aggiorna anche i commenti: un commento sbagliato è peggio di nessun commento.
- Non si commentano i file generati o di librerie esterne (`bin/`, `obj/`, `wwwroot/lib/`, migrazioni).

**C#**
- Namespace in stile file (`namespace LifeOS.Api.Models;`) e uguale alla cartella.
- Una classe pubblica per file, con nome file = nome classe.
- `Nullable` attivo: i campi facoltativi hanno `?`; i campi obbligatori di tipo stringa sono `required`.
- Chiave primaria: `int Id`. Chiavi esterne: `<Entità>Id` + proprietà di navigazione.
- Costruttori primari dove semplificano (es. `LifeOSDbContext(DbContextOptions<...> options)`).
- Collezioni inizializzate con `= [];`.

**Database / EF Core**
- **Enum salvati come stringhe** (`HasConversion<string>()`): il DB resta leggibile e aggiungere valori non rompe i dati esistenti.
- `DateOnly` per date senza orario (cicli, libri, amici); `DateTime` per momenti precisi (pasti, sessioni).
- Lunghezze massime, indici e relazioni si configurano in `OnModelCreating`, non con attributi sui modelli.
- Ogni modifica ai modelli richiede una migrazione con un nome descrittivo (es. `AddWorkoutTable`).

**Test (progetto `LifeOS.Api.Tests`)**
- Un file di test per classe: `<Classe>Tests.cs` (es. `BookMatchingTests.cs`).
- Nome del test `Situazione_RisultatoAtteso`, in italiano (es. `StessoTitoloAutoreDiverso_NonCoincide`): se fallisce, il nome dice quale regola si è rotta.
- Schema **Prepara → Esegui → Verifica** (Arrange/Act/Assert), un solo comportamento per test.
- **La risposta attesa viene dalle regole** (questo file, le decisioni dell'utente), **non** da ciò che il codice fa oggi: un test copiato dall'output del codice fotografa anche i suoi bug. Vale soprattutto per i test scritti da un'IA: rivederli controllando l'`Assert`, non solo che passino.
- Test unitari senza database né rete: i dati si creano in memoria (es. `new Book { Title = ..., Author = ... }`).
- **Test end-to-end:** cercare gli elementi come li vede l'utente (`GetByPlaceholder`, `GetByRole` con il testo del pulsante o del titolo, presi dai file `.razor`), non con classi CSS; verificare con `Expect(...)`, che aspetta fino a 5 secondi (Blazor disegna con un piccolo ritardo); dati unici a ogni esecuzione (es. `Guid` nel titolo).
- Prova del nove per un test nuovo: cambiare apposta un dato e verificare che fallisca.

**Workflow GitHub Actions**
- Ogni job ha `timeout-minutes` (oggi 15, in tutti e quattro i workflow): senza, un job bloccato resta acceso fino a 6 ore. Un job che richiama un workflow riutilizzabile (`uses:`) non lo accetta: eredita quello del workflow chiamato.
- Commenti numerati sugli step (`# 1. ...`), come nel codice.

**Versioni pacchetti**: sempre una versione esatta (es. `9.0.22`), mai jolly come `9.*`, così la compilazione è ripetibile.

---

## 8. Decisioni prese (e perché)

> **Perché questa sezione:** spiega le scelte non ovvie, così nessuno le cambia per errore senza conoscerne il motivo.

| Data | Decisione | Motivo |
|---|---|---|
| 2026-11-01 | SQLite come database | App personale, un solo utente: nessun server da installare, il DB è un unico file facile da salvare. |
| 2026-11-01 | Enum come stringhe nel DB | Leggibilità e robustezza se si aggiungono o riordinano valori. |
| 2026-11-01 | `GoodreadsId` unico su `Book` | Permette di reimportare il CSV di Goodreads aggiornando i libri invece di duplicarli. |
| 2026-11-01 | EF Core fissato a 9.0.22 | Il progetto è su .NET 9; EF Core 10 richiede .NET 10. |
| 2026-11-01 | Claude Haiku come modello | Veloce ed economico, adatto a molte chiamate brevi tra agenti. |
| 2026-11-02 | Enum come parole anche nel JSON dell'API (`JsonStringEnumConverter` in `Program.cs`) | Coerenza con il DB e leggibilità (`"Read"` invece di `2`). Nel frontend lo stato è quindi una `string`. |
| 2026-11-02 | Endpoint in file dedicati (`Endpoints/<Area>Endpoints.cs`) invece che tutti in `Program.cs` | `Program.cs` resta corto e leggibile man mano che le aree crescono. |
| 2026-11-03 | Import Goodreads con la libreria CsvHelper invece di un lettore CSV scritto a mano | Il CSV di Goodreads ha campi tra virgolette con virgole e a capo (es. recensioni): un `Split(',')` li romperebbe. |
| 2026-11-03 | `Book.MyRating` come `decimal` e non `int` | Nel CSV di Goodreads i voti hanno mezze stelle e decimali (3.5, 2.25): con un intero si perdevano. Attenzione: SQLite salva i `decimal` come testo, quindi `Sum`/`Average` sui voti non si possono fare nella query EF (vanno calcolati in memoria dopo `ToListAsync()`). |
| 2026-11-03 | La cronologia della chat sta nel browser e viene rimandata all'API a ogni messaggio (`POST /api/agents/books` con la lista dei messaggi); l'API ne tiene solo gli ultimi 20 e ne limita la lunghezza (4000 caratteri) | L'API resta senza stato (niente tabella o sessioni da gestire) e l'agente "ricorda" comunque la conversazione. Limite: ricaricando la pagina la conversazione si perde. Il tetto di 20 messaggi contiene i costi. |
| 2026-11-03 | Risposte dell'agente mostrate con Markdig e `DisableHtml()` | Claude scrive in Markdown; l'HTML grezzo viene ignorato così nessun testo (es. un titolo di libro) può inserire codice nella pagina. |
| 2026-11-03 | `.DisableAntiforgery()` su `POST /api/books/import` | .NET richiede un token antiforgery per i moduli con file; qui non servono perché l'API non usa cookie di login e accetta solo il frontend (CORS). Da rivedere se si aggiunge l'autenticazione. |
| 2026-11-03 | Challenge come classe astratta `Challenge` con sottoclassi, in **una sola tabella** (TPH, colonna `Kind`) | Pochi campi specifici per tipo; un'unica query elenca tutte le challenge. Ogni sottoclasse calcola da sola il suo stato (`Evaluate`): i conti li fa il codice, non l'IA. Se i tipi crescono molto si può passare a tabelle separate con una migrazione. |
| 2026-11-03 | Migrazione `ChallengeHierarchy` **modificata a mano** (eccezione alla regola §3 "non modificare le migrazioni") | EF generava un `DropTable` di `ReadingChallenges` prima di tutto, perdendo gli obiettivi salvati. Aggiunto un `Sql(INSERT … SELECT …)` e spostato il `DropTable` in fondo. Regola: **controllare sempre** le migrazioni che EF segnala con "may result in the loss of data". |
| 2026-11-04 | Le letture registrate dalla chat (`ProposeReading`) **aggiornano** il libro se esiste già (`PendingActionService.FindReadingToUpdate`): stesso libro da leggere/in lettura → aggiornato; già letto senza data → si aggiungono le date; stessa data di fine → rifiutato come doppione; altrimenti nuovo record (rilettura) | Così "ho iniziato X il 30/10" e poi "ho finito X" restano un solo libro, e un libro dei "da leggere" importati da Goodreads passa a "in lettura" invece di duplicarsi. `IReadingRecord` ha quindi anche i "set" di stato, date e pagine. |
| 2026-11-04 | Profilo dei gusti **calcolato al momento** dai voti (`GetTasteProfile`), senza una tabella apposita; generi e temi li deduce Claude dai titoli | I voti sono già nel DB: una tabella "profilo" andrebbe tenuta aggiornata a ogni import. Generi e temi non sono nel CSV: arriveranno con i metadati della fase 3. |
| 2026-11-04 | Libri abbandonati come nuovo valore `ReadingStatus.Abandoned` (non una tabella né un campo a parte) | L'enum è salvato come testo: nessuna migrazione e nessun dato da convertire. Un abbandonato non conta per le challenge (contano solo i `Read`) ed è escluso dai candidati di alfabeto e sfida. |
| 2026-11-04 | Import CSV di un'altra persona: un libro letto **senza data** e aggiunto su Goodreads **prima dell'anno in corso** diventa `ReadYearUnknown` (non conta per nessun anno); il valore si decide solo per i libri nuovi, un reimport non lo cambia | Scelta dell'utente: il CSV di Fra non ha nessuna data di lettura; 145 libri aggiunti in blocco a maggio-settembre 2025 sono letture passate e avrebbero gonfiato il suo 2025, mentre i 42 aggiunti a novembre 2026 sono le letture del 2026. |
| 2026-11-04 | Import CSV: i libri registrati dalla chat (senza `GoodreadsId`) si **collegano** alla riga del CSV corrispondente (titolo + cognome, o titolo identico) invece di duplicarsi; lo stato "da leggere" del CSV non sovrascrive uno stato più avanzato, e date/pagine mancanti nel CSV non cancellano quelle salvate | Chi registra una lettura in chat e poi reimporta Goodreads non deve ritrovarsi doppioni o perdere ciò che ha detto in chat. |
| 2026-11-04 | Grafici della pagina `/stats` disegnati in **SVG direttamente in Razor**, senza librerie (decide il punto aperto di §12.7) | Nessun pacchetto o JavaScript in più (§6.1), pieno controllo su colori e accessibilità; per due grafici semplici basta. Colori: coppia blu/arancione della palette di riferimento, verificata per il daltonismo. Coordinate SVG sempre con `CultureInfo.InvariantCulture` (con l'italiano "12,5" rompe il disegno); il `<text>` SVG dentro un ciclo va racchiuso in `<g>` (Razor lo scambia per un suo tag). Se servono grafici più ricchi, valutare ApexCharts.Blazor. |
| 2026-11-04 | Query "libri letti nell'anno" e challenge spostate in `Services/ReadingQueries.cs` | Le usano sia l'agente sia la pagina delle statistiche: un solo posto = stessi numeri in chat e nei grafici. |
| 2026-11-06 | Docker **in aggiunta** a `dotnet run`, non al suo posto; chiave in `.env` solo per Docker, user-secrets per `dotnet run` | Docker rende ripetibile l'avvio (anche su un altro PC) ed è uno standard da imparare; per sviluppare `dotnet run` resta più veloce (niente ricostruzione dell'immagine a ogni modifica). Gli user-secrets restano per lo sviluppo perché stanno fuori dal progetto e non si possono committare per errore. Frontend servito da nginx perché Blazor WebAssembly pubblicato è solo un insieme di file statici. |
| 2026-11-06 | Migrazioni all'avvio solo se `Database:MigrateOnStartup` = true (attivo solo in Docker) | Su un PC nuovo il container crea il DB da solo; con `dotnet run` si continua con `dotnet ef database update`, così una migrazione non si applica mai per sbaglio. |
| 2026-11-04 | Libri di un'altra persona in una tabella separata (`ReaderBook`) con l'interfaccia comune `IReadingRecord`, invece di un campo "chi l'ha letto" in `Books` | Scelta fatta all'arrivo di Fra (fase 5a): il codice esistente usava `db.Books` come "i miei libri", quindi una tabella separata evitava che i libri di Fra finissero per errore nelle tue statistiche e challenge; i libri di Fra hanno regole diverse (anno da `DateAdded`, `ReadYearUnknown`). **Superata dalla decisione del 2026-11-11** (riga sotto). |
| 2026-11-11 | **Decisione dell'utente** (va contro la soluzione precedente, proposta dall'assistente IA): separare il **libro** dalla **lettura**. Modello futuro: `Books` = catalogo (titolo, autore, pagine, ISBN, `GoodreadsId`), `People` = chi legge (tu, Fra…), `Readings` = tabella ponte molti-a-molti (`PersonId`, `BookId`, stato, voto, date). Sparisce `ReaderBook` e probabilmente `IReadingRecord` | Titolo e autore sono del libro, voto/stato/date sono di chi lo legge: oggi lo stesso libro letto da entrambe è salvato due volte. Con il catalogo unico: niente duplicazioni, riletture e altre persone naturali, query tipo "libri letti da entrambe" semplici. Il rischio di mescolare i dati si gestisce con un filtro centralizzato (es. `MyReadings()`). Da fare **prima** di altre funzioni sui libri (fase 3 e seguenti), perché più codice si appoggia al modello attuale più costa cambiarlo. **Non ancora implementata**: vedi §9 #29. |
| 2026-11-29 | Code review automatica con `claude-code-action` sulle PR, con strumenti limitati a leggere e commentare | Secondo parere su ogni modifica (anche su quelle scritte con l'IA) senza dare all'agente il potere di cambiare il codice o fare merge: la decisione resta all'utente. Sicuro sul repository pubblico perché l'action parte solo per chi ha accesso in scrittura e salta le PR da fork. |
| 2026-11-29 | Immagini Docker pubblicate su **GHCR** a ogni tag di versione; **niente deploy** su un server (es. Render) per ora | GHCR sta accanto al codice e usa il token automatico del workflow (Docker Hub richiederebbe un account e un secret in più). Il deploy pubblico aspetta: l'API non ha autenticazione (#15), ci sono dati personali (#11) e SQLite su un disco non persistente perderebbe i dati. Tag e non ogni push: separa il lavoro in corso dalle versioni. |
| 2026-11-29 | Orchestratore come **router** (sceglie un agente per domanda) invece che con gli agenti come strumenti (`AsAIFunction`) | Prototipo da fare in poche ore per mostrare l'architettura multi-agente: il router riusa gli agenti così come sono (comprese le proposte e i nuovi tentativi di `BookAgent`), costa una sola chiamata minuscola in più ed è facile da testare (`ParseRoute`). Contro: una domanda su due ambiti ("ho studiato più di quanto ho letto?") va a un solo agente (#34). Agente Apprendimento scelto per il prototipo perché le tabelle `Course`/`StudySession` esistevano già (nessuna migrazione) e non servono dati sensibili né Google Calendar. |
| 2026-12-01 | Recap su Notion con LifeOS come **client MCP** del server ufficiale di Notion (stdio, processo figlio) e token di una **dev connection** (integrazione interna), invece del "Notion MCP" ospitato da Notion o di chiamate dirette all'API REST | Il server ospitato usa OAuth (una persona deve cliccare "Consenti"), mentre il recap deve poter girare da solo; la dev connection vede **solo** le pagine condivise con lei (permessi minimi, come gli strumenti degli agenti). MCP invece dell'API REST perché è lo standard per collegare agenti a strumenti esterni: lo stesso server si può dare in futuro come strumento a un agente. Node.js nell'immagine con una fase separata del Dockerfile che copia solo `node` e il pacchetto (niente npm né download all'avvio). Recap scritto dagli agenti esistenti (Libri, Apprendimento) e unito dall'orchestratore: scelta dell'utente, mostra più agenti che collaborano. |
| 2026-12-01 | Recap automatico con un **controllo ogni 6 ore** ("il recap del mese scorso è su Notion?") invece di un timer che scatta alle 00:00 del 1° del mese | Se il container è spento proprio il 1°, il recap esce alla prima accensione invece di saltare il mese; dopo un riavvio non ripubblica, perché prima guarda su Notion (stessa regola che evita i duplicati, decisa con l'utente). Il controllo costa poco: avvio del server MCP e una lettura, nessuna chiamata a Claude. Attivo solo in Docker (`Recap:AutoPublish`) perché due copie di LifeOS accese insieme pubblicherebbero lo stesso recap. |
| 2026-12-01 | Progressi dei corsi da **YouTube** con API ufficiale + **export di Google Takeout**, non con lo scraping di siti di corsi | Verificato (ricerca del 2026-12-01): l'API di YouTube non dà la cronologia di visione dal 2016, e le piattaforme di corsi (DeepLearning.AI, Coursera, Udemy...) non offrono API dei progressi per il singolo utente. Lo scraping con login (Playwright) si rompe a ogni cambio del sito, richiede di salvare password o cookie ed è di solito contro i termini d'uso. La playlist (pubblica) si legge con una chiave API; la cronologia arriva da un file esportato dall'utente, come il CSV di Goodreads. I video visti diventano `StudySession` (una per corso e giorno, minuti = durata dei video): così agente Apprendimento, chat e recap mensile non cambiano. Approssimazione accettata: un video aperto conta per intero. |
| 2026-11-02 | Indirizzo dell'API in `LifeOS.Web/wwwroot/appsettings.json`, non nel codice | Si cambia (es. in produzione) senza toccare il C#. Non metterci segreti: il file è pubblico, scaricato dal browser. |

---

## 9. Problemi noti, bug e soluzioni

> **Perché questa sezione:** raccoglie ciò che non funziona ancora o che potrebbe dare problemi, con la soluzione prevista. Prima di segnalare un "bug nuovo", controlla qui.

### Aperti

| # | Problema | Effetto | Soluzione proposta |
|---|---|---|---|
| 15 | **Endpoint IA `POST /api/agents/chat` (usato da `/chat`) e `POST /api/agents/books`** (`Endpoints/AiEndpoints.cs`) senza autenticazione: chiunque raggiunga l'API può chiamarli e far spendere token. (L'endpoint di prova `GET /api/ping-ai`, con lo stesso problema, è stato eliminato il 2026-11-29.) | Costo piccolo in locale, ma da chiudere prima di esporre l'API su internet. | Eliminare `/api/agents/books` (la chat passa già dall'orchestratore); aggiungere autenticazione. |
| 16 | **Scadenza della chiave API Anthropic** circa 2027-02-01. | Dopo quella data le chiamate IA falliscono (errore 401), anche la code review sulle PR. | Creare una nuova chiave, rieseguire `dotnet user-secrets set "Anthropic:ApiKey" ... --project LifeOS.Api` e aggiornare il secret `ANTHROPIC_API_KEY` su GitHub (`gh secret set ANTHROPIC_API_KEY`). |
| 6 | **`UseHttpsRedirection` con profilo `http`**. | Avviso nei log "Failed to determine the https port"; nessun effetto pratico. | Avviare con `--launch-profile https` oppure attivare il redirect solo fuori da Development. |
| 8 | **Modelli condivisi assenti**: i modelli stanno solo in `LifeOS.Api`. | Il frontend ridefinisce le stesse classi (già successo con `Web/Models/BookItem`, copia semplificata di `Book`: se cambia `Book`, aggiornarla a mano). | Creare un progetto `LifeOS.Shared` per i DTO usati da entrambi. |
| 9 | **Modelli mancanti** per alcune funzioni: allenamenti pianificati, sedute dallo psicologo (oggi previste solo da calendario). (Le challenge di lettura ci sono dal 2026-11-03: `Challenge` e sottoclassi.) | Gli agenti Sport e Sociale non hanno dove salvare questi dati. | Valutare `Workout` ed eventuale `TherapySession`. |
| 10 | **Integrazione Google Calendar assente**. | Agenti Sport, Cibo e Sociale non possono leggere gli impegni. | Pacchetto `Google.Apis.Calendar.v3` + OAuth, servizio in `Services/`. |
| 11 | **Dati sensibili** (ciclo mestruale, salute, terapia) inviati all'API Anthropic. | Questione di privacy. | Inviare all'IA solo i dati minimi necessari (es. "fase del ciclo: follicolare" invece dello storico completo). Non esporre l'API su internet senza autenticazione. |
| 12 | **Test automatici solo per `BookMatching` e per le parti senza IA di orchestratore, agente Apprendimento, recap e import da YouTube** (`LifeOS.Api.Tests`, 34 test, eseguiti dalla CI). | Il resto della logica (challenge, `ReadingQueries`, import CSV, `PendingActionService`) si verifica ancora a mano. | Aggiungere test, in particolare prima del refactoring #29: `CountChallenge`/`AlphabetChallenge`/`CompetitiveChallenge.Evaluate`, `GoodreadsImportService`, regole di `FindReadingToUpdate`. |
| 20 | **Cognome degli autori impreciso finché non si reimporta il CSV**: `Books.AuthorLastFirst` è vuoto per i libri già importati, quindi la challenge alfabeto usa l'ultima parola dell'autore (saltando Jr./Sr./II…). | Cognomi composti sbagliati, es. Carlos Ruiz Zafón → Z invece di R. | Reimportare il CSV di Goodreads da `/books`: l'import ora legge "Author l-f". |
| 21 | **Riconoscimento dei libri della sfida per titolo**: un libro della lista "conta" solo se il titolo letto coincide (ignorando maiuscole, accenti, punteggiatura e sottotitolo). | Se tu o Fra leggete un'edizione con titolo diverso (es. tradotto: "Il nome della rosa" vs "The Name of the Rose") il libro non viene contato. | Aggiungere alla lista il titolo come compare su Goodreads; in futuro collegare gli elementi della lista a un ISBN o a più titoli alternativi. Caso noto nella sfida 2026: "Asimov (Fondazione / Destinazione cervello)" non coincide con nessun titolo reale. |
| 22 | **Mancano rimozione e modifica** di libri della lista, di letture di Fra e di challenge. | Un errore confermato per sbaglio si corregge solo a mano nel DB. | Aggiungere proposte `Remove...`/`Update...` con lo stesso meccanismo di conferma. |
| 24 | **Generi e temi dedotti dall'IA; traslitterazioni diverse dello stesso autore** (spazi doppi, maiuscole e accenti sono già normalizzati con `BookMatching.AuthorKey`, ma "Dostoevskij"/"Dostoevsky" restano due autori). | L'IA può generalizzare troppo (es. "ti piace Calvino" con voti da 2,25 a 5). | Metadati con generi (fase 3). |
| 27 | **Due database separati**: `dotnet run` usa `LifeOS.Api/lifeos.db`, Docker usa `data/lifeos.db` (copia del 2026-11-06). | Ciò che aggiungi in un modo non si vede nell'altro. | Usare un solo modo per i dati veri (consigliato: Docker), oppure ricopiare il file a server spenti. In futuro: puntare anche `dotnet run` a `data/`. |
| 29 | **Libro e lettura mescolati nel modello**: `Book` (tuoi) e `ReaderBook` (di Fra) contengono sia i dati del libro sia quelli della lettura; lo stesso libro letto da due persone è salvato due volte, e serve `IReadingRecord` per non duplicare i calcoli. | Codice duplicato, riletture e una terza persona scomode, refactoring più costoso a ogni nuova funzione. | Refactoring deciso il 2026-11-11 (§8): `Books` catalogo + `People` + `Readings`. Passi: piano dettagliato → migrazione scritta a mano che unisce i ~620 libri tuoi e i 187 di Fra (doppioni per `GoodreadsId` o titolo + autore) → riscrittura di import, `PendingActionService`, `ReadingQueries`, strumenti dell'agente, challenge, statistiche, `/books` → verifica che i numeri restino identici (tu 43 / Fra 44 nel 2026, sfida 26–39, obiettivo 60). |
| 32 | **Immagine Web con l'indirizzo dell'API fisso**: `LifeOS.Web/wwwroot/appsettings.json` ha `ApiBaseUrl` = `http://localhost:5219`, e finisce così nell'immagine pubblicata su GHCR (segnalato dalla review di Claude, 2026-11-29). | L'immagine funziona solo con l'API sullo stesso PC (come con `docker compose`); su un altro server non si può puntarla a un'API diversa senza ricostruirla. | Prima di un deploy (es. Render): generare `appsettings.json` all'avvio del container da una variabile d'ambiente (script in nginx), e aggiornare l'elenco CORS dell'API. |
| 25 | **Impaginazione di `/stats` con dati veri non ancora vista**: la pagina si carica (vista dall'utente il 2026-11-29 con il database vuoto, e test e2e `PaginaStatistiche_SiCarica`), ma riquadri e grafici pieni non sono stati controllati. | Possibili difetti di impaginazione con molti libri. | Aprire `/stats` con il LifeOS normale (dati veri) e correggere. |
| 33 | **Avvio del browser ripetuto in ogni test e2e** (`BooksPageTests.cs`): Playwright, browser e scheda si creano in ogni test (segnalato dalla review, 2026-11-29). | Con più test: righe copiate, e per il debug (`Headless = false`) bisogna cambiarle tutte. | PR `refactor/...`: la classe implementa `IAsyncLifetime` (`InitializeAsync` apre, `DisposeAsync` chiude) e i test usano un campo `page`. |
| 34 | **L'orchestratore sceglie un solo agente per domanda** (prototipo "router"). | Domande su più ambiti (es. "questa settimana ho studiato più di quanto ho letto?") ricevono una risposta parziale; una conversazione che cambia argomento a metà dipende dal classificatore. | Versione 2: gli agenti come strumenti dell'orchestratore (`AIAgent.AsAIFunction()` di Microsoft Agent Framework), raccogliendo le proposte di tutti gli agenti in `PendingActionService`. |
| 36 | **Corsi duplicati**: `ProposeCourse` e la conferma `AddCourse` non controllano se il corso esiste già (review di Claude sulla PR #11). | Confermando due proposte uguali, `Courses` ha due righe e `GetCourses` divide le ore. | Controllare il titolo normalizzato (come `FindReadingToUpdate` per i libri) prima di proporre o di salvare. |
| 37 | **`Results.Problem` mostra al browser il messaggio delle eccezioni** negli endpoint IA (`/api/agents/chat`, `/api/agents/books`, `/api/recap`) (review di Claude sulla PR #11). | Rischio basso (la chiave non compare nei messaggi dell'SDK), ma su un'API pubblica rivela dettagli interni. | Con l'autenticazione (#15): scrivere l'eccezione nel log con `ILogger` e rispondere con un messaggio generico. |
| 40 | **Recap automatico che fallisce ripetutamente** (es. Notion irraggiungibile o pagina scollegata dalla connessione): `RecapScheduler` rigenera il recap a ogni controllo (ogni 6 ore) prima di provare a pubblicarlo. | Qualche centesimo di token sprecato per ogni tentativo finché il problema resta; errore visibile solo nei log. | Ricordare l'ultimo recap generato e riprovare solo la pubblicazione, oppure un limite di tentativi al giorno. |
| 41 | **Progressi da YouTube approssimati**: un video della cronologia conta per intero anche se guardato a metà (Takeout non dice quanto), e conta solo la prima visione. | Ore studiate un po' gonfiate sui video lasciati a metà. | Accettato per ora (§8). In futuro: segnare a mano un video come "non finito" dalla pagina `/courses`. |
| 43 | **Non modificare `data/lifeos.db` da Windows mentre l'API in Docker è accesa.** SQLite coordina chi scrive con i lock sul file, ma tra Windows e il container (cartella condivisa) i lock non funzionano: il 2026-12-01 un'eliminazione fatta con uno script dal PC è andata persa, perché il container ha scritto sopra la sua versione (database rimasto integro, `pragma integrity_check` = ok). Nel caso peggiore il file può corrompersi. | Rischio di perdere o corrompere dati. | Regola: per modifiche a mano `docker compose stop api` → copia di `data/lifeos.db` → modifica → `docker compose start api`. Meglio ancora passare dall'API: manca un endpoint per eliminare un corso (vedi #22). |
| 13 | **Frontend non personalizzato**: titolo "LifeOS.Web", `lang="en"`, testi in inglese. | Aspetto da template. | Aggiornare `index.html` (`lang="it"`, titolo "LifeOS") e i testi. |

### Risolti

| # | Problema | Soluzione | Data |
|---|---|---|---|
| 42 | La regola `data/` del `.gitignore` (per il database di Docker, dal 2026-11-06) escludeva anche `LifeOS.Api/Data/`: su Windows git non distingue maiuscole e minuscole (`core.ignorecase`). Ogni file nuovo in `Data/` (migrazioni comprese) sarebbe rimasto fuori da git, e su un altro PC o nella CI il database non avrebbe avuto le tabelle nuove. Scoperto il 2026-12-01 con la migrazione `AddCourseVideos`, prima del commit | Regola cambiata in `/data/` (solo la cartella nella radice); verificato con `git check-ignore` che `data/lifeos.db` resta escluso e la migrazione no. Le migrazioni precedenti erano già su git perché create prima del 2026-11-06 | 2026-12-01 |
| 39 | Il recap mensile si generava solo chiamando `POST /api/recap` | `Services/RecapScheduler.cs` (`BackgroundService`): ogni 6 ore controlla se il recap del mese scorso è su Notion e, se manca, lo genera e lo pubblica; attivo in Docker con `Recap__AutoPublish`. Provato: pagina di novembre spostata nel cestino → riavvio → dopo un minuto "non è ancora su Notion, lo genero" → pubblicata; nuovo riavvio → "già su Notion, niente da fare" | 2026-12-01 |
| 38 | Ogni `POST /api/recap` creava una pagina nuova su Notion, anche per un mese già pubblicato | `NotionPublisher.PublishAsync` cerca prima una sottopagina con lo stesso titolo (`API-get-block-children`) e ne sostituisce il contenuto; titolo fisso deciso dal codice (`OrchestratorAgent.RecapTitle`); la risposta dice `notionReplaced: true`. Provato: novembre ripubblicato a mano → stessa pagina aggiornata, sempre una sola sottopagina | 2026-12-01 |
| 35 | In Docker "oggi" era in UTC (`DateTime.Today` nel container): tra mezzanotte e l'una (le due con l'ora legale) una lettura o una sessione di studio di "oggi" veniva rifiutata come futura e l'agente credeva di essere al giorno prima (segnalato dalla review di Claude sulla PR #11; c'era già per l'agente Libri) | `TZ: Europe/Rome` nell'`environment` dell'API in `docker-compose.yml` (vale anche per gli e2e). Con `dotnet run` si usa l'ora del PC, già giusta | 2026-11-29 |
| 28 | Docker non era mai stato avviato davvero (la CI costruiva solo le immagini) | Avviato il 2026-11-29 con `docker-compose.e2e.yml`: i container partono, le migrazioni creano il database vuoto, `/books` e `/stats` rispondono. Ora lo verifica a ogni PR il workflow `e2e.yml`. Il LifeOS normale (`docker compose up -d`) era già stato avviato in passato e si riaccende da solo con Docker Desktop (`restart: unless-stopped`) | 2026-11-29 |
| 31 | La code review di Claude falliva in meno di un secondo, a costo zero (`is_error: true`), con Opus e con Haiku; la chiave sul PC era valida e con credito | Il valore del secret `ANTHROPIC_API_KEY` su GitHub era sbagliato: era stato impostato con una catena `dotnet user-secrets list \| grep \| sed \| gh secret set`, che su Windows lascia un `\r` finale (e in PowerShell `grep`/`sed` non esistono). Reimpostato con `gh secret set ANTHROPIC_API_KEY` incollando la chiave. Lezione: l'output dell'action è nascosto, quindi si verifica la chiave a parte (chiamata di prova all'API) prima di dare la colpa ad altro | 2026-11-29 |
| 30 | Avviso nella CI: `actions/checkout@v4` e `actions/setup-dotnet@v4` usano Node.js 20, deprecato | Passate a `@v5` (Node.js 24) in `ci.yml` con la PR #1; nel run successivo l'avviso non compare più | 2026-11-29 |
| 26 | Un libro aggiunto come "Letto" da `/books` non compariva in `/stats`: il modulo non aveva la data di fine, e senza `DateRead` un tuo libro non conta per nessun anno | Il modulo ha i campi pagine e "finito il" (proposta: oggi, solo se lo stato è Letto); la tabella mostra la data; `POST /api/books` mette `DateAdded` = oggi se manca e rifiuta date future e pagine ≤ 0. Il libro già inserito ("La stanza dei gatti") resta senza data finché non la si aggiunge | 2026-11-05 |
| 23 | Libri aggiunti dalla chat duplicati reimportando il CSV di Goodreads; il reimport cancellava stato/date registrati in chat | L'import collega i libri senza `GoodreadsId` alla riga corrispondente (`FindUnlinked`) e unisce i dati senza perderli (`MergeReading`). Provato con il CSV di Fra: 8 collegati, nessun doppione | 2026-11-04 |
| 19 | Chat: errore 400 "Messaggi non validi" dopo risposte vuote (#18) o lunghe (>4000 caratteri) dell'agente: l'API rifiutava la cronologia rimandata dal browser | In `POST /api/agents/books` il limite di 4000 caratteri e il controllo "non vuoto" valgono solo per la nuova domanda; nella cronologia le risposte vuote si scartano e quelle lunghe si accorciano a 4000. Provato con cronologia contenente un messaggio vuoto e uno da 5000 caratteri | 2026-11-03 |
| 18 | Con domande complesse (es. "prospetto di lettura per due mesi") l'agente rispondeva **a vuoto** circa 4 volte su 10: dopo aver chiamato gli strumenti il modello si fermava senza scrivere il testo (nei log, ultimo messaggio con solo ragionamento vuoto) | **Causa vera:** il limite predefinito di token in uscita del connettore Anthropic è basso (~1000); il modello lo esauriva ragionando e il testo usciva vuoto o tagliato. **Soluzione:** `AsIChatClient(model, maxTokens)` in `Program.cs` con `Anthropic:MaxOutputTokens` = 8000 in `appsettings.json`. Reti di sicurezza in `BookAgent.AskAsync`: un secondo tentativo se il testo è vuoto (non se è stata creata una proposta), poi una chiamata senza strumenti con i dati già letti, infine un messaggio di cortesia. Provato: 6 prospetti su 6 completi (9-14 s) | 2026-11-03 |
| 17 | `SetChallengeGoal` scriveva senza conferma nel codice (il "chiedi prima" era solo un'istruzione al modello) | Sostituito da `ProposeChallengeGoal`, che crea solo una `PendingAction`; la modifica avviene in `PendingActionService.ConfirmAsync` (`POST /api/pending/{id}/confirm`), chiamato dal pulsante Conferma della chat. Provato: prima della conferma la challenge non esiste, dopo sì; confermare/rifiutare due volte → 409, id inesistente → 404 | 2026-11-03 |
| 2 | Mancava il connettore Anthropic: gli agenti non potevano chiamare Haiku | Pacchetto `Microsoft.Agents.AI.Anthropic` 1.27.0; in `Program.cs` un `IChatClient` singleton creato alla prima richiesta (chiave da user-secrets `Anthropic:ApiKey`, modello da `Anthropic:Model`). Verificato: `GET /api/ping-ai` → 200 `{"answer":"Ciao"}` | 2026-11-03 |
| 3 | CORS non configurato nell'API (il browser bloccava le chiamate dal frontend) | `AddCors` con policy `Frontend` (origini `http://localhost:5222` e `https://localhost:7232`) + `app.UseCors("Frontend")` in `Program.cs`. Verificato: l'API risponde con `Access-Control-Allow-Origin`. Se cambiano le porte del Web, aggiornare l'elenco | 2026-11-02 |
| 4 | `HttpClient` del frontend puntava al frontend stesso | `BaseAddress` ora letto da `wwwroot/appsettings.json` → `ApiBaseUrl` (`http://localhost:5219`); se manca la chiave l'app si ferma con un errore chiaro | 2026-11-02 |
| 5 | Codice demo del template (endpoint `/weatherforecast`, record `WeatherForecast`, pagine `Counter`/`Weather`, `sample-data/weather.json`, richiesta nel `.http`) | Eliminato; restano solo `Home.razor` (ancora testo del template, vedi #13) e il layout | 2026-11-02 |
| 1 | Database non creato: nessuna migrazione e `dotnet-ef` non installato (errore "no such table") | Installato `dotnet-ef` 9.0.22, creata la migrazione `InitialCreate` e applicata: `lifeos.db` ora esiste con le 6 tabelle | 2026-11-02 |
| — | Versioni EF Core inserite come `9.*` | Fissate a `9.0.22` | 2026-11-01 |
| 14 | Credenziali Google salvate come `credentials.json.json` (Windows nasconde l'estensione e ne aggiunge una seconda): la regola `credentials.json` del `.gitignore` non le escludeva e sarebbero finite sul repository pubblico | Aggiunte al `.gitignore` le regole `credentials*.json`, `token*.json`, `client_secret*.json`; verificato con `git check-ignore`. Il file non è mai stato committato | 2026-11-01 |
| 7 | Nessun repository git e nessun `.gitignore` | `git init` (branch `main`), `.gitignore` standard .NET + esclusione di `*.db`, `*.db-shm`, `*.db-wal`; repository pubblico su GitHub | 2026-11-01 |

---

## 10. Istruzioni specifiche per assistenti IA

> **Perché questa sezione:** regole operative per Claude o altre IA che modificano il progetto.

- Leggi questo file per intero prima di iniziare; per dettagli verifica sempre il codice reale (il codice ha la precedenza se c'è discrepanza, e in quel caso correggi questo file).
- Rispondi all'utente **in italiano**.
- Dopo ogni modifica al codice esegui `dotnet build LifeOS.sln` e riporta onestamente eventuali errori o avvisi.
- Non aggiungere segreti in file del progetto; usa user-secrets. **Il repository GitHub è pubblico**: tutto ciò che viene committato è visibile a chiunque, quindi niente chiavi, dati personali o file `.db`.
- Prima di ogni commit esegui `git status` e verifica che non compaiano file di credenziali (`credentials*.json`, `token*.json`, `client_secret*.json`, `*.db`); se compaiono, fermati e aggiorna il `.gitignore`.
- Fai commit solo quando l'utente lo chiede; messaggi di commit brevi e in italiano.
- Non aggiornare pacchetti a una versione maggiore (es. 9 → 10) senza chiedere.
- Dopo una modifica ai modelli, ricorda di creare la migrazione (o segnala che manca).
- Non eliminare `lifeos.db` né dati dell'utente senza conferma esplicita.
- Proponi le modifiche in passi piccoli e verificabili; l'utente sta imparando, quindi spiega brevemente cosa fai e perché.
- **Aggiorna questo file** secondo la §0.

---

## 11. Registro modifiche

> **Perché questa sezione:** una cronologia breve di cosa è cambiato e quando, utile finché non c'è git (e anche dopo, come riassunto leggibile).

| Data | Modifica |
|---|---|
| 2026-12-02 | Aggiunto `README.md` (presentazione per GitHub: funzioni, struttura, avvio con Docker e senza, test, workflow e recap automatico). Solo documentazione. |
| 2026-12-02 | Script `run-e2e.ps1`: esegue i test e2e in locale con un comando (spegne il LifeOS normale, avvia la prova, aspetta 60 s al massimo che risponda, compila, installa Chromium, testa, e in ogni caso spegne la prova e riaccende il LifeOS normale). Salvato in UTF-8 con BOM (Windows PowerShell 5.1 legge male gli accenti senza). README: comandi manuali corretti (`powershell -File`, `docker compose up -d` finale). |
| 2026-11-01 | Creata la soluzione con `LifeOS.Api` e `LifeOS.Web` (template .NET 9). |
| 2026-11-01 | Aggiunti pacchetti EF Core SQLite/Design 9.0.22 e Microsoft.Agents.AI 1.27.0. |
| 2026-11-01 | Create cartelle `Agents/`, `Models/`, `Data/`, `Services/`; modelli `MealLog`, `MenstrualCycle`, `Book`, `Friend`, `Course`, `StudySession`; `LifeOSDbContext` registrato con SQLite. |
| 2026-11-01 | Riscritto `CLAUDE.md` come guida completa in italiano. Compilazione: 0 errori, 0 avvisi. |
| 2026-11-01 | Aggiunti commenti esplicativi in italiano a tutto il codice di `LifeOS.Api` e `LifeOS.Web`; aggiunta in §7 la regola sui commenti obbligatori. |
| 2026-11-01 | Inizializzato git con `.gitignore`; progetto collegato a un repository **pubblico** su GitHub. |
| 2026-11-01 | Aggiunta §6.1 sul frontend Blazor (ruolo di HTML/CSS/C#, tipi di file, regole); aggiunti in §5 i comandi git. |
| 2026-11-02 | Installato `dotnet-ef` 9.0.22; creata e applicata la migrazione `InitialCreate` (cartella `Data/Migrations/`); creato `lifeos.db`. Risolto problema #1. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Aggiunti pacchetto CsvHelper 33.0.1, `Services/GoodreadsImportService.cs` e endpoint `POST /api/books/import` (riceve il CSV, aggiunge/aggiorna i libri per `GoodreadsId`, risponde con aggiunti/aggiornati/saltati). Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Provato l'import con il CSV reale: 619 libri (DB: 620 con un libro inserito a mano). Bug trovato e corretto: i voti decimali del CSV (`3.5`) erano letti come interi e finivano a 0. `MyRating` ora `decimal`, migrazione `MakeBookRatingDecimal` applicata, CSV reimportato (253 libri con voto). Un secondo import non crea duplicati. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Aggiunto in `/books` il selettore "Importa da Goodreads" (`InputFile`, limite 10 MB) che invia il CSV a `POST /api/books/import` e mostra il riepilogo; nuovo `Web/Models/ImportResultItem.cs` (copia di `ImportResult` dell'API: se cambia, aggiornarla a mano, vedi #8). Build: 0 errori, 0 avvisi. **Non ancora provato nel browser.** |
| 2026-11-03 | Commit `f59cd91` (import CSV, voto decimale, pulsante). Creata la chiave API Anthropic (scadenza 90 giorni, circa 2027-02-01) e salvata con `dotnet user-secrets` (`UserSecretsId` aggiunto a `LifeOS.Api.csproj`: non è un segreto). Aggiunto `Microsoft.Agents.AI.Anthropic` 1.27.0. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Registrato l'`IChatClient` Anthropic in `Program.cs`, aggiunto `Anthropic:Model` (`claude-haiku-5-5`) in `appsettings.json`, creato `Endpoints/AiEndpoints.cs` con `GET /api/ping-ai` (prova temporanea). Provato: Haiku risponde. Risolto #2; aperti #15 (eliminare la prova) e #16 (scadenza chiave). Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Primo agente: `Agents/BookAgent.cs` (istruzioni in italiano, data di oggi, "usa sempre gli strumenti") e `Agents/BookTools.cs` con due strumenti di sola lettura su `Books` (`GetYearSummary`, `GetBooksByStatus`); endpoint `GET /api/agents/books?question=...`. Provato con domande vere: "libri letti nel 2025" → 36 libri, 8130 pagine, voto medio 3,92, numeri **verificati sul CSV**; "libri in lettura" → elenco corretto. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Reading challenge: modello `ReadingChallenge` (`Year` unico, `TargetBooks`), `DbSet` e indice in `LifeOSDbContext`, migrazione `AddReadingChallenge` applicata. Nuovi strumenti in `BookTools`: `GetChallengeProgress` (obiettivo, letti, ritmo atteso a oggi, differenza) e `SetChallengeGoal` (**primo strumento che scrive nel DB**, validato 1–1000). Istruzioni di `BookAgent` aggiornate. Provato in sola lettura: senza obiettivo l'agente lo chiede invece di inventarlo. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Interfaccia di chat: nuova pagina `Pages/Chat.razor` (`/chat`) con `Chat.razor.css`, link "Chat" nel menu, modelli `ChatMessageItem` e `ChatReplyItem`, pacchetto Markdig 1.5.1. Backend: nuova cartella `Dtos/` con `ChatMessageDto`; `BookAgent.AskAsync` ora riceve la conversazione; `/api/agents/books` passa da `GET` a `POST` con validazione (ruoli, lunghezza, ultimi 20 messaggi). Provato via curl: la memoria funziona ("E nel 2024?" capita) e i dati non validi danno 400. Build: 0 errori, 0 avvisi. **La pagina non è ancora stata provata nel browser.** |
| 2026-11-03 | Scritta la §12 (specifica dell'agente Libri: cosa deve saper fare, principi, fasi, punti aperti). **Solo documentazione: nessuna modifica al codice.** Aperto #17 (`SetChallengeGoal` non rispetta ancora la regola "proponi e conferma"). |
| 2026-11-03 | Ampliata la §12 con le note sulle challenge (numero 60 nel 2026, alfabeto, competitiva con Fra), gerarchia `Challenge` con sottoclassi, confronto con Fra, prospetti a meno pagine possibili; aggiunta §12.7 (Home e data visualization). **Solo documentazione.** |
| 2026-11-03 | Fase 1a: meccanismo proponi/conferma. Nuovi `Models/PendingAction.cs`, `Services/PendingActionService.cs`, `Endpoints/PendingEndpoints.cs` (`POST /api/pending/{id}/confirm` e `/reject`), `Dtos/ProposalDto.cs` (+`AgentReply`), migrazione `AddPendingActions` applicata. `SetChallengeGoal` → `ProposeChallengeGoal` (non scrive); `BookAgent.AskAsync` ora restituisce `AgentReply` e `/api/agents/books` risponde `{answer, proposals}`. Frontend: `ProposalItem`, pulsanti Conferma/Rifiuta in `Chat.razor`. Provato via API (dati di prova rimossi dal DB). Risolto #17. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Corretto il bug delle risposte vuote dell'agente Libri (#18, vedi "Risolti"): nuovi tentativi in `BookAgent.AskAsync`. Build: 0 errori, 0 avvisi. |
| 2026-11-04 | Sfida con Fra completata con le regole dell'utente: punti 0,5–10 (5 di default); autori ricavati dai titoli (ortografia di Goodreads dove il libro è in libreria; vuoti per Delitto e castigo, Il massacro di Dio, L'energetismo segreto della vita); voce "Un libro qualsiasi di Isaac Asimov" (`AnyBookByAuthor`); aggiunti "La vita istruzioni per l'uso" (5) e "M. Il figlio del secolo" (8), ignorato "L'invenzione di Morel"; Ben-Hur con autore Lew Wallace (la versione per ragazzi letta dall'utente non vale). `BookMatching` ora accetta titoli che iniziano/finiscono con quello della lista se l'autore coincide. Date facoltative per i libri di Fra (`ReaderBook.DateAdded`). Registrati i 9 libri di Fra senza data. Migrazione `ListItemAnyAuthorAndReaderDateAdded` applicata. Verifica: Eli 26, Fra 39 (il foglio dell'utente dice 37,5 ma la somma dei suoi 9 libri è 39). Lista: 58 libri, 273 punti. Build: 0 errori, 0 avvisi. |
| 2026-11-04 | `ChallengeListItem.Points` da `int` a `decimal` (0,5–100: i punteggi reali sono 1,5, 6,5…) e `Author` facoltativo (la lista reale ha solo titoli: si confronta per titolo). Migrazione `DecimalChallengePoints` applicata (tabella vuota, nessun dato perso). Caricata con uno script (su richiesta dell'utente, non dall'agente) la **Sfida 2026 contro Fra**: 56 libri, 260 punti totali; 3 libri senza punteggio esclusi. Verifica: il codice riconosce da solo i 7 libri dell'utente (26 punti, come nel suo foglio) più Ben-Hur (letto il 2026-01-29, da chiarire). Letture di Fra ancora da inserire (servono le date). Build: 0 errori, 0 avvisi. |
| 2026-11-06 | Docker: `LifeOS.Api/Dockerfile`, `LifeOS.Web/Dockerfile` + `nginx.conf`, `docker-compose.yml` (porte 5219/5222, volume `data/`), `.dockerignore`, `.env.example`; `data/` nel `.gitignore`; in `Program.cs` migrazioni all'avvio con `Database:MigrateOnStartup`. Copiato il DB in `data/`. Verificato che la chiave Anthropic non è mai stata committata. Aperti #27, #28. Build: 0 errori, 0 avvisi. **Docker non ancora provato.** |
| 2026-11-11 | Decisione dell'utente: separare il catalogo dei libri dalle letture (`Books` + `People` + `Readings`), contro la soluzione attuale a due tabelle (`Book`/`ReaderBook` + `IReadingRecord`). Annotata in §8 e §9 #29. **Solo documentazione: nessuna modifica al codice.** |
| 2026-11-29 | Prototipo multi-agente: `Agents/OrchestratorAgent.cs` (router), `Agents/LearningAgent.cs` + `LearningTools.cs` (GetCourses, GetStudySummary, ProposeCourse, ProposeStudySession), nuovi `PendingActionType` AddCourse e AddStudySession (nessuna migrazione: enum come testo), `AgentReply.Agent`; `AiEndpoints.cs` con `POST /api/agents/chat` e validazione comune; `/chat` usa l'orchestratore e mostra l'agente; `LearningTests.cs` (6 test, totale 12; dopo la correzione sotto 7 e 13). Provato via API: "libri letti nel 2025" → libri (36, 8.130 pagine, 3,92: come la verifica del 3/11), "ore studiate questa settimana" → apprendimento, "ho iniziato un corso" → proposta corretta (rifiutata, DB invariato). Aperto #34. Build: 0 errori, 0 avvisi. Provato dall'utente nel browser (Docker): smistamento giusto, 10 corsi aggiunti con conferma; **bug trovato**: ogni agente credeva sue le risposte degli altri (l'agente Apprendimento "correggeva" i numeri dei libri). Corretto con `ChatMessageDto.Agent` + `OrchestratorAgent.ForAgent` e una regola nelle istruzioni di entrambi gli agenti (anche: non dire "ho controllato" senza aver chiamato lo strumento); riprovato con la stessa cronologia: nessuna correzione impropria. Test: 13. |
| 2026-12-01 | Aggiunti da `/courses` (API) i corsi "Explainers" (3Blue1Brown, 28 video, 10,7 ore) e "Antropologia culturale Pietro Vereni 2026/27" (35 video, 32,7 ore), che sostituisce l'edizione 2025/26 (eliminata a mano, senza progressi). Scoperto e annotato #43 (scrivere nel DB da Windows con Docker acceso). |
| 2026-12-01 | Corsi da YouTube: modello `CourseVideo` + `Course.YouTubePlaylistId` (migrazione `AddCourseVideos`), `Services/YouTubeService.cs` (playlist e durate, YouTube Data API v3), `Services/WatchHistoryImporter.cs` (cronologia di Takeout → `WatchedAt` + `StudySession` per corso e giorno, corso completato quando tutti i video sono visti), `Endpoints/CourseEndpoints.cs`, `Dtos/CourseDto.cs`, pagina `Pages/Courses.razor` con `Models/CourseItem.cs` e link "Corsi" nel menu; `YOUTUBE_API_KEY` in `.env.example` e `docker-compose.yml`. Corretto il `.gitignore` che escludeva le migrazioni (#42). Test: `YouTubeServiceTests.cs` (10) e `WatchHistoryImporterTests.cs` (4), totale 34. Migrazione applicata da Docker all'avvio; `GET /api/courses` restituisce i 10 corsi esistenti. Chiave API verificata. Aperto #41. Build: 0 errori, 0 avvisi. |
| 2026-12-01 | Recap automatico e senza duplicati (richiesta dell'utente): `Services/RecapScheduler.cs` (servizio in background, controllo ogni 6 ore), `Services/RecapService.cs` (generazione + pubblicazione, condiviso da endpoint e scheduler), `NotionPublisher` con `FindPageAsync` e aggiornamento della pagina esistente, `OrchestratorAgent.PeriodName`/`RecapTitle`, `RecapDto.NotionReplaced`, `Recap__AutoPublish` in `docker-compose.yml`; `RecapServiceTests.cs` (6 test, totale 19). Provato in Docker (vedi #38 e #39 risolti). Aperto #40. Build: 0 errori, 0 avvisi. |
| 2026-12-01 | Recap pubblicato su Notion tramite MCP: pacchetto `ModelContextProtocol.Core` 2.4.0, `Services/NotionPublisher.cs` (client MCP di `@notionhq/notion-mcp-server` 2.6.1: `API-post-page` + `API-update-page-markdown`), `POST /api/recap` pubblica (parametro `publish=false` per non farlo) e restituisce `NotionUrl`/`NotionError`; Dockerfile dell'API con Node.js 22 e il server MCP (fase `mcp`); `docker-compose.yml` e `.env.example` con `NOTION_TOKEN`, `NOTION_PARENT_PAGE_ID`, `Notion__McpCommand`. Configurata la dev connection "LifeOS" e la pagina "LifeOS recap" (§5). Provato in Docker: recap di novembre 2026 pubblicato in 20 s, la pagina ha 2 titoli, 18 punti elenco e 3 paragrafi. Verificato anche #35 (nel container `date` dà CET). Aperti #38 (duplicati) e #39 (automatico). Build: 0 errori, 0 avvisi. |
| 2026-12-01 | Recap mensile (prima metà del piano "recap su Notion via MCP"): `BookTools.GetMonthSummary(anno, mese)` (anche per la chat: "cosa ho letto a ottobre?"), `OrchestratorAgent.RecapAsync` (agente Libri → agente Apprendimento → unione), `Dtos/RecapDto.cs`, `POST /api/recap?month=`. Provato con `dotnet run` sul database di Docker (Docker Desktop spento): recap di novembre 2026 in 17 s, numeri del testo finale uguali a quelli dei riassunti degli agenti (1 libro, 107 pagine; 43/60; 28 minuti di studio). Aperti #36 e #37 (dalla review della PR #11). Build: 0 errori, 0 avvisi. Da fare: pubblicazione su Notion. |
| 2026-11-29 | Correzioni dalla review di Claude sulla PR #11: `TZ: Europe/Rome` in `docker-compose.yml` (risolto #35); in `LearningTools` titolo del corso max 200 caratteri (riassunto della proposta < 500) e note della sessione max 500; in `AiEndpoints.Validate` il campo `agent` accetta solo `libri`/`apprendimento`; CLAUDE.md: #15 include `/api/agents/chat`, #12 e §3 con il numero giusto di test (7 nuovi, 13 in totale). Non applicato: test di `ParseRoute` con "libri o apprendimento" (caso quasi impossibile con 10 token, e finisce comunque a un agente valido). |
| 2026-11-29 | Test end-to-end: progetto `LifeOS.E2E.Tests` (xUnit + Playwright 1.65.1, scritti dall'utente) con 2 test (aggiunta di un libro, caricamento di `/stats`); `docker-compose.e2e.yml` con database usa e getta; workflow `e2e.yml`; in `ci.yml` i test unitari girano solo su `LifeOS.Api.Tests`. Aggiunto `timeout-minutes: 15` ai job di `ci.yml`, `e2e.yml` e `release.yml` (§7). Aperto #33. Risolto #28; #25 ridotto (resta l'impaginazione con dati veri). Visto in locale che con il LifeOS normale acceso il frontend di prova parla con l'API vera (#32). |
| 2026-11-29 | CD: nuovo `.github/workflows/release.yml` (scritto dall'utente) che a ogni tag `v*` costruisce e pubblica su GHCR le immagini `lifeos-api` e `lifeos-web`. Decisione GHCR vs Docker Hub e rinvio del deploy in §8. Aperto #32 (dalla review di Claude). Su suggerimento della review la release richiama `ci.yml` (workflow riutilizzabile) e pubblica solo se build e test passano. |
| 2026-11-29 | Eliminato l'endpoint di prova `GET /api/ping-ai` (`AiEndpoints.cs`, commento in `Program.cs`): serviva solo a provare la chiave, ora c'è l'agente. Aggiornato #15 (resta aperto per `/api/agents/books`). Build: 0 errori. |
| 2026-11-29 | Review di Claude: aggiunto `--model claude-haiku-5-5` per i costi e corretto un refuso in `ci.yml` (PR #6; questa riga è entrata per errore nella PR #7, come ha notato la review). Risolto #31: la review falliva per il valore del secret, non per il modello. Prima review riuscita sulla PR #7. |
| 2026-11-29 | Code review di Claude sulle PR: nuovo `.github/workflows/claude-review.yml` (scritto insieme all'utente), secret `ANTHROPIC_API_KEY` su GitHub, Claude GitHub App. Decisione in §8, aggiornato #16. |
| 2026-11-29 | Primi test automatici (PR #3): progetto `LifeOS.Api.Tests` (xUnit, .NET 9) nella soluzione, `BookMatchingTests.cs` con 6 test (titolo identico, maiuscole, accenti, aggiunte di Goodreads tra parentesi, Ben-Hur di altro autore, "un libro qualsiasi di Asimov"); step `dotnet test` nella CI (Passed: 6). Convenzioni dei test in §7; aggiornato #12. Build: 0 errori. |
| 2026-11-29 | Prima pull request (#1): action della CI a `@v5`, risolto #30. Introdotto in §5 il lavoro con branch + PR. |
| 2026-11-28 | Workflow CI `.github/workflows/ci.yml` (scritto insieme all'utente): restore + build .NET e `docker compose build` a ogni push/PR su `main`. Primo run riuscito (1m20s). Ripristinato `.env.example`. Aggiornato #28, aperto #30. |
| 2026-11-05 | Corretto #26: in `/books` il modulo ha pagine e data di fine (`BookItem` con `Pages`, `DateRead`, `DateAdded`), la tabella mostra "Finito il"; controlli in `POST /api/books`. Build: 0 errori, 0 avvisi. |
| 2026-11-04 | Scoperto perché `/stats` restava su "Loading": frontend avviato prima della build (404 sul nuovo `.wasm`). Aggiunta in §5 la regola "dopo ogni build riavvia il frontend". |
| 2026-11-04 | Fase 5b: pagina `/stats` (`Pages/Stats.razor` + `.razor.css`, link "Statistiche" nel menu, `Models/ReadingStatsItem.cs`) con riquadri (libri, pagine, voto medio, punteggio sfida), grafico a barre dei libri per mese (tu vs persona scelta, dettaglio al passaggio del mouse) e linea cumulativa della challenge a numero contro il ritmo previsto, più tabella. Nuovi `Endpoints/StatsEndpoints.cs` (`GET /api/stats/books`), `Dtos/ReadingStatsDto.cs`, `Services/ReadingQueries.cs` (query spostate da `BookTools`), `CompetitiveChallenge.Scores`. Profilo dei gusti: autori raggruppati con `BookMatching.AuthorKey`. Verificato l'endpoint: tu 43 libri, Fra 44 (43 senza data), sfida 26–39, obiettivo 60. Aperto #25. Build: 0 errori, 0 avvisi. |
| 2026-11-04 | Importato il CSV di Fra (187 libri, tutti letti e **senza data**): 179 nuovi, 8 collegati ai libri registrati in chat (restano solo-chat "Il quinto figlio" e "Il maestro e Margherita"); 145 con anno sconosciuto, 44 contano per il 2026, 0 per il 2025. Punteggio sfida invariato (Eli 26, Fra 39). Nuovo campo `ReaderBook.ReadYearUnknown` (migrazione `ReaderBookYearUnknown`); `GoodreadsImportService` collega i libri della chat e unisce i dati senza perderli (`FindUnlinked`, `MergeReading`), anche per i tuoi libri: risolto #23. `GetReaderYearSummary` riporta anche i libri ad anno sconosciuto. Copia del DB prima dell'import nello scratchpad della sessione. Build: 0 errori, 0 avvisi. |
| 2026-11-04 | Fase 2, consigli: nuovo stato `ReadingStatus.Abandoned` (import Goodreads: scaffali "dnf", "did-not-finish", "*abandon*", "*abbandon*"; dalla chat: `ProposeReading` con `abandoned = true`; in `/books` "Abbandonato"). Nuovi strumenti in `BookTools`: `GetTasteProfile`, `GetToReadCandidates` (pila ordinata per voto medio dato all'autore), `CheckBooksInLibrary` (evita di consigliare libri già letti). Istruzioni di `BookAgent` per i consigli (prima la pila, poi libri nuovi controllati). Nessuna migrazione necessaria. Provato via API: consigli brevi dalla pila (6 s) e 5 libri nuovi (12 s), con motivazioni verificate sul DB; proposta "abbandonato" corretta (rifiutata). Aperto #24. Build: 0 errori, 0 avvisi. |
| 2026-11-04 | Data di inizio lettura: campo `DateStarted` in `Book` e `ReaderBook` (migrazione `AddDateStarted` applicata). Lo strumento `ProposeReaderBook` è sostituito da `ProposeReading` (libro iniziato o finito, tuo o di un'altra persona, date di inizio/fine facoltative, controlli: non nel futuro, inizio ≤ fine); nuovo `PendingActionType.AddMyBook`; la conferma aggiorna il libro esistente invece di duplicarlo (§8). `GetBooksByStatus` restituisce anche la data di inizio. Provato via API: proposte corrette per te e per Fra; con una lettrice di prova "iniziato il 30/10" + "finito il 2/11" → un solo record Read con entrambe le date (dati di prova cancellati). Aperto #23. Build: 0 errori, 0 avvisi. |
| 2026-11-04 | Fase 5a, sfida competitiva: nuovi modelli `CompetitiveChallenge`, `ChallengeListItem`, `Reader`, `ReaderBook`, `IReadingRecord`, `ChallengeContext`, `BookMatching`; `Challenge.Evaluate` ora riceve un `ChallengeContext` (tuoi libri + libri delle avversarie + oggi). Nuovi `PendingActionType`: CreateCompetitiveChallenge, AddChallengeItem, AddReaderBook. Strumenti: `GetReaderYearSummary`, `GetCatchUpOptions`, `ProposeCompetitiveChallenge`, `ProposeChallengeItem`, `ProposeReaderBook`. `GoodreadsImportService` diviso in lettura righe + `ImportAsync`/`ImportForReaderAsync`; nuovo `Endpoints/ReaderEndpoints.cs`; in `/books` import del CSV di un'altra persona. Migrazione `CompetitiveChallenge` applicata. Provato via API (sfida 2025 contro "Prova": 3 libri in lista, 2 letture, punteggio 8–15, piano di recupero corretto); dati di prova cancellati. Aperti #21, #22. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Fase 1b: nuovi `Models/Challenge.cs` (astratta), `CountChallenge.cs`, `AlphabetChallenge.cs`, `ChallengeProgress.cs`; eliminato `Models/ReadingChallenge.cs`. `Book.AuthorLastFirst` letto dalla colonna "Author l-f" nell'import. Nuovo `PendingActionType.CreateAlphabetChallenge`. Strumenti: `GetChallengeProgress` (tutte le challenge dell'anno), `GetBooksForMissingLetters`, `ProposeAlphabetChallenge`. Migrazione `ChallengeHierarchy` (modificata a mano, §8) applicata: 60/2026 conservato. Provato via API: proposta → conferma → creata la challenge "Alfabeto 2026" (15/26 lettere); consigli per le lettere mancanti corretti. Aperto #20. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Trovata la causa vera delle risposte vuote (#18): limite di token troppo basso. Aggiunto `Anthropic:MaxOutputTokens` (8000) e una chiamata di riserva senza strumenti in `BookAgent`. Build: 0 errori, 0 avvisi. |
| 2026-11-03 | Corretto l'errore 400 della chat con cronologia vuota/lunga (#19): validazione in `AiEndpoints.cs` resa tollerante sulla cronologia. Build: 0 errori, 0 avvisi. |
| 2026-11-02 | Risolti problemi #3 (CORS) e #4 (`HttpClient`); creati endpoint `GET`/`POST /api/books` (`Endpoints/BookEndpoints.cs`), pagina `Books.razor` (`/books`) con `Models/BookItem.cs`, link "Libri" nel menu; rimosso il codice demo (#5). Verificato: API avviata, `GET /api/books` → 200 con CORS corretto. Build: 0 errori, 0 avvisi. |

---

## 12. Specifica degli agenti (cosa vogliamo che facciano)

> **Perché questa sezione:** raccoglie le idee e le decisioni di *prodotto* prima di scrivere il codice, così non vanno perse. È una **specifica, non lo stato dei lavori**: ciò che è scritto qui non è (ancora) implementato, salvo dove indicato. Per lo stato reale vedi §1, §9 e §11.
> Ogni agente nuovo va descritto con lo stesso schema: domande che deve saper gestire, autonomia, fonti, fasi, punti aperti.

### 12.1 Principi comuni a tutti gli agenti

1. **Giudizio all'IA, conti al codice.** Claude decide, consiglia, scrive; i calcoli (punteggi, conteggi, lettere coperte, ritmo di lettura, confronti) li fanno strumenti C# deterministici. L'agente chiama lo strumento e commenta il risultato: i modelli linguistici sbagliano i conti.
2. **Proponi e conferma.** L'agente **non scrive mai** nel database di sua iniziativa. Uno strumento di scrittura crea solo una **proposta in sospeso** ("aggiungo la challenge X?") e la modifica avviene solo quando l'utente preme **Conferma** nell'interfaccia. Il permesso è quindi una regola del codice e non un'istruzione al modello (che potrebbe non rispettarla). Eccezioni: nessuna senza decisione esplicita dell'utente.
3. **Proattivo ma non invadente.** I suggerimenti spontanei partono da un processo pianificato (un agente non si sveglia da solo), con: massimo **un suggerimento a settimana**, solo se c'è qualcosa di notevole (per esempio ritardo oltre una soglia), e un'impostazione per spegnerlo. I suggerimenti si salvano e si mostrano in una sezione dell'app; non interrompono.
4. **Strumenti minimi.** Ogni agente ha solo gli strumenti che gli servono (§6). Preferire strumenti di sola lettura; quelli che scrivono toccano un campo preciso, con controlli (vedi regola 2).
5. **Dati sensibili.** Vale il problema #11: all'IA solo i dati minimi necessari.

### 12.2 Agente Libri — domande che deve saper gestire

*Consigli e scelte*
- "Che libro leggo dopo?" · "Consigliami qualcosa di breve per questo weekend."
- "In base ai libri che mi sono piaciuti, cosa mi consigli?"
- "Consigliami qualcosa di simile a Lorenz, Sacks, Feynman, Peter Smith…"
- "Dimmi 15 libri non famosi e belli, anche in base ai miei gusti."
- "Consigliami altre challenge."

*Challenge e pianificazione*
- "Sono in pari con la challenge?"
- "Fammi un prospetto del prossimo mese per andare in pari con la challenge del numero di libri, integrando libri che mi facciano avanzare anche nelle altre challenge."
- "Quali libri brevi e veloci posso leggere per vincere la challenge X, abbinandoli a libri corposi per vincere le altre?"
- "Fammi un prospetto di lettura per il 2027 e consigliami il nuovo numero di libri per la challenge."
- "Aggiungi questa challenge: …" (con conferma, regola 2). Tipi previsti:
  - **a numero** (es. N libri nell'anno; fatto: `CountChallenge`);
  - **a punti**: lista di libri, ognuno con un punteggio;
  - **competitiva**: a punti contro un'altra persona, di cui l'utente ha le statistiche di lettura;
  - **alfabeto**: un autore per ogni lettera.
- **Dettagli aggiunti il 2026-11-03** (volontà dell'utente):
  - Challenge concrete: (a) **numero di libri** (per il 2026: **60**); (b) **alfabeto** (un autore con iniziale diversa per ogni lettera); (c) **competitiva con "Fra"** (un altro utente): ci si sfida a leggere **più libri possibile da una lista fissata**; dell'utente servono le **statistiche** di Fra.
  - **Modello dati (idea):** una classe base `Challenge` con una sottoclasse per tipo (`CountChallenge`, `AlphabetChallenge`, `CompetitiveChallenge`…), con metodo astratto `ObiettivoRaggiunto()` (in codice: `IsGoalReached()`); a livello di DB, ereditarietà EF Core (TPH, colonna "tipo"). Lo stato di ogni challenge lo calcola il codice (regola 12.1.1).
  - **Inserimento libero via chat:** l'utente può creare/modificare challenge in linguaggio naturale; l'agente le **propone** e le salva solo dopo conferma (regola 12.1.2).
  - **Confronto con Fra:** statistiche di Fra vs. dell'utente, anche con **visualizzazioni grafiche**; domande tipo "quanto sono indietro rispetto a lui?" e "fammi un prospetto per recuperare".
  - **Prospetto ottimizzato:** "libri da leggere il prossimo mese per recuperare **tutte** le challenge leggendo **meno pagine possibili**" (calcolo di ottimizzazione fatto dal codice, l'agente lo commenta).
  - **Libri di Fra:** poter **aggiungere libri alla lista/letture di Fra** dalla chat (sempre con conferma). Serve un modo per rappresentare le letture di Fra (es. `Reader`/`Participant` + sue letture).

### 12.3 Autonomia, fonti e tono

- **Autonomia:** risponde e **propone**; scrive solo dopo conferma (12.1 punto 2). Nessuna azione irreversibile.
- **Proattività:** sì, con i limiti di 12.1 punto 3 (prospetti, avvisi di ritardo, riepilogo mensile e di fine anno).
- **Fonti interne:** `Books` (anche i circa 337 libri "da leggere"), voti, date, challenge.
- **Fonti esterne:** deve poter fare ricerche su internet, basandosi soprattutto su blogger e youtuber indicati dall'utente (tra cui **Matteo Fumagalli**). Limite: l'agente legge testo e non guarda i video, quindi per YouTube servono trascrizioni o pagine di accompagnamento; **da verificare** cosa pubblica ogni fonte in forma leggibile prima di promettere il suo uso.
- **Metadati dei libri** (genere, trama, temi): il CSV di Goodreads non li contiene; valutare una fonte gratuita come Open Library o Google Books, più economica e precisa di una ricerca web a ogni richiesta.

### 12.4 Funzioni aggiuntive concordate (tutte volute dall'utente)

1. **Prima la pila esistente:** prima di consigliare libri nuovi, proporre dai "da leggere" già posseduti.
2. **Profilo dei gusti** ricavato dai voti (autori e temi amati o bocciati), usato in tutti i consigli.
3. **Libri abbandonati:** un modo per segnarli, per non riproporre cose simili.
4. **Riepilogo mensile e di fine anno** ("il tuo anno di lettura").
5. **Varietà:** avvisare se si leggono sempre lo stesso genere, gli stessi autori o paesi (utile per le challenge tipo alfabeto).
6. **Collegamento col calendario** (futuro, con l'agente Sociale/orchestratore): proporre il libro breve per il weekend libero.

### 12.5 Fasi di sviluppo (ognuna utilizzabile da sola)

| Fase | Contenuto | Stato |
|---|---|---|
| 1a | Meccanismo **proponi/conferma** con pulsanti nella chat (`PendingAction`, `PendingActionService`, `/api/pending`) | **fatto** (2026-11-03; pulsanti nel browser non ancora provati a mano) |
| 1b | Challenge multiple: classe base `Challenge` + `CountChallenge` e `AlphabetChallenge` in tabella unica (TPH), migrazione dei dati, strumenti `GetChallengeProgress` (tutte le challenge dell'anno), `GetBooksForMissingLetters`, `ProposeAlphabetChallenge` | **fatto** (2026-11-03). La `CompetitiveChallenge` è rimandata alla fase 5 perché richiede i dati di Fra |
| 2 | Consigli dai libri "da leggere" + profilo dei gusti + libri abbandonati | **fatto** (2026-11-04, provato via API) |
| 3 | Fonti esterne: metadati (Open Library/Google Books), poi ricerche web su siti scelti | da fare |
| 4 | Proattività: processo settimanale, sezione "suggerimenti" nell'app, impostazione per spegnerla | da fare |
| 5a | Sfida competitiva: `CompetitiveChallenge`, `Reader`/`ReaderBook`, lista con punti; dalla chat (con conferma) si crea la sfida, si aggiungono libri alla lista e letture di Fra; import CSV di Fra in `/books`; strumenti `GetReaderYearSummary`, `GetCatchUpOptions` (piano "goloso" per superarla con meno pagine) | **fatto** (2026-11-04, provato via API con dati di prova poi cancellati) |
| 5b | Grafici: statistiche tue e di Fra a confronto (pagina dedicata) | **fatto** (2026-11-04: `/stats`; da guardare nel browser, #25) |
| V | **Data visualization e Home** (§12.7): percorso separato, indipendente dall'agente Libri | da fare |
| — | Già fatto prima della specifica: agente con 4 strumenti (riepilogo annuale, libri per stato, avanzamento challenge a numero, salva obiettivo), pagina `/chat` con memoria della conversazione | fatto (§11) |

### 12.6 Punti aperti (da decidere prima della fase 1)

- **Modello dati delle challenge:** una tabella `Challenge` con tipo e regole (in JSON o campi) più una tabella di collegamento con i libri/punteggi? Come si rappresenta l'altra persona della sfida competitiva e le sue statistiche (inserite a mano? CSV suo?).
- **Pulsante Conferma:** come si salvano le proposte in sospeso (tabella `PendingAction`?) e come la chat le mostra.
- ~~**Un autore per lettera**~~ → deciso il 2026-11-03: iniziale del **cognome** (da "Author l-f" di Goodreads), **26 lettere A-Z**, accenti ignorati.
- **Costi:** le ricerche web e i prospetti lunghi consumano molti token; fissare un limite mensile in console Anthropic e valutare un modello più capace solo dove serve.
- ~~**Dati di Fra**~~ → deciso il 2026-11-04: **chat + CSV** di Goodreads; punteggio **per libro** (1–100, deciso quando lo si aggiunge); durata **anno solare**; la lista vive in `ChallengeListItems`.
- ~~**Ereditarietà EF**~~ → deciso il 2026-11-03: **tabella unica (TPH)**, perché le challenge hanno pochi campi specifici; si può passare a tabelle separate con una migrazione se diventasse scomoda.

### 12.7 Data visualization e Home "recap della vita" (discorso separato)

- **Obiettivo:** una **Home** che dà un recap della vita: sezioni per libri, sport, cibo, sociale, studio, con **grafici e tabelle**. Da sviluppare prima o dopo l'agente Libri: le due cose sono indipendenti.
- **Libri (primo candidato):** libri letti per mese/anno, pagine, voti, avanzamento challenge, confronto con Fra.
- **Altri ambiti:** si aggiungono quando esistono i dati (cibo, ciclo, studio…); attenzione ai dati sensibili (#11) solo se passano dall'IA: i grafici sono calcolati dal codice e non richiedono l'IA.
- ~~**Da decidere:**~~ deciso il 2026-11-04: **SVG scritto in Razor** (vedi §8), già usato in `/stats`. Opzioni valutate: libreria grafici per Blazor WebAssembly (nessun JavaScript a mano, vedi §6.1: valutare librerie .NET come ApexCharts.Blazor o MudBlazor, oppure SVG scritto in Razor); endpoint API dedicati di sola lettura (`/api/stats/...`).
