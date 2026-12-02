# Esegue i test end-to-end in locale con un solo comando (dalla cartella LifeOS):
#     powershell -File run-e2e.ps1
# Fa gli stessi passi del workflow .github/workflows/e2e.yml: spegne il LifeOS normale, avvia quello di
# prova (database usa e getta), aspetta che risponda, esegue i test, spegne tutto e riaccende il LifeOS normale.
# Serve Docker Desktop acceso. Scritto per Windows PowerShell 5.1 (quello già presente in Windows).

# Si ferma al primo errore di un comando PowerShell (i programmi esterni si controllano con $LASTEXITCODE).
$ErrorActionPreference = "Stop"

# Lavora sempre nella cartella dello script (la radice di LifeOS), da qualunque cartella venga lanciato.
Set-Location $PSScriptRoot

# ─── 1. CONTROLLI ───
# Docker Desktop deve essere acceso: "docker info" fallisce se non lo è.
docker info *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Docker non risponde: accendi Docker Desktop e riprova." -ForegroundColor Red
    exit 1
}

# Esito dei test, deciso più avanti; 1 = fallito finché non si dimostra il contrario.
$testExitCode = 1

try {
    # ─── 2. SPEGNE IL LIFEOS NORMALE ───
    # Usa le stesse porte (5219/5222): con lui acceso il frontend di prova parlerebbe con l'API vera (CLAUDE.md #32).
    Write-Host "`n[1/6] Spengo il LifeOS normale..." -ForegroundColor Cyan
    docker compose down
    if ($LASTEXITCODE -ne 0) { throw "docker compose down non è riuscito." }

    # ─── 3. AVVIA IL LIFEOS DI PROVA ───
    # docker-compose.e2e.yml sostituisce la cartella data/ con un volume usa e getta: i dati veri non si toccano.
    Write-Host "`n[2/6] Avvio il LifeOS di prova (database vuoto)..." -ForegroundColor Cyan
    docker compose -f docker-compose.yml -f docker-compose.e2e.yml -p lifeos-e2e up -d --build
    if ($LASTEXITCODE -ne 0) { throw "Avvio del LifeOS di prova non riuscito." }

    # ─── 4. ASPETTA CHE RISPONDA ───
    # Come nel workflow: frontend e API devono rispondere entro 60 secondi (30 tentativi ogni 2 secondi).
    Write-Host "`n[3/6] Aspetto che frontend e API rispondano..." -ForegroundColor Cyan
    $ready = $false
    for ($i = 1; $i -le 30 -and -not $ready; $i++) {
        try {
            Invoke-WebRequest -Uri "http://localhost:5222" -UseBasicParsing -TimeoutSec 5 | Out-Null
            Invoke-WebRequest -Uri "http://localhost:5219/api/books" -UseBasicParsing -TimeoutSec 5 | Out-Null
            $ready = $true
        }
        catch {
            Start-Sleep -Seconds 2   # non ancora pronto: riprova
        }
    }
    if (-not $ready) { throw "LifeOS di prova non risponde dopo 60 secondi (log: docker compose -p lifeos-e2e logs)." }

    # ─── 5. COMPILA I TEST E PREPARA IL BROWSER ───
    Write-Host "`n[4/6] Compilo i test..." -ForegroundColor Cyan
    dotnet build LifeOS.E2E.Tests
    if ($LASTEXITCODE -ne 0) { throw "Compilazione dei test non riuscita." }

    # Scarica Chromium la prima volta; le volte successive vede che c'è già e finisce subito.
    Write-Host "`n[5/6] Controllo il browser Chromium di Playwright..." -ForegroundColor Cyan
    powershell -File LifeOS.E2E.Tests/bin/Debug/net9.0/playwright.ps1 install chromium
    if ($LASTEXITCODE -ne 0) { throw "Installazione di Chromium non riuscita." }

    # ─── 6. ESEGUE I TEST ───
    # --no-build: i test sono appena stati compilati.
    Write-Host "`n[6/6] Eseguo i test end-to-end..." -ForegroundColor Cyan
    dotnet test LifeOS.E2E.Tests --no-build
    $testExitCode = $LASTEXITCODE
}
catch {
    Write-Host "`nErrore: $($_.Exception.Message)" -ForegroundColor Red
}
finally {
    # ─── 7. PULIZIA (sempre, anche se qualcosa è andato storto) ───
    # Spegne il LifeOS di prova cancellandone il database, poi riaccende quello normale.
    Write-Host "`nSpengo il LifeOS di prova e riaccendo quello normale..." -ForegroundColor Cyan
    docker compose -p lifeos-e2e down -v
    docker compose up -d
}

# Esito finale: 0 = test passati (utile anche se lo script viene lanciato da un altro programma).
if ($testExitCode -eq 0) {
    Write-Host "`nTest end-to-end PASSATI." -ForegroundColor Green
}
else {
    Write-Host "`nTest end-to-end FALLITI o non eseguiti (vedi sopra)." -ForegroundColor Red
}
exit $testExitCode
