# FileSearch

Prosjektoppgave for Emne 9 — filindeksering og søk med Elasticsearch og MySQL.

## Quickstart

### Forutsetninger

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (for å kjøre Worker lokalt)

---

### 1. Konfigurer Worker-passord

Åpne `src/FileSearch.Worker/appsettings.json` og sett passordet i `ConnectionStrings:DefaultConnection`. Standard passord satt i `docker-compose.yml` er `rootpassword`.

---

### 2. Start infrastruktur, API og Web

```bash
# Med output i terminalen (nyttig første gang for å se at alt starter riktig)
docker compose up

# Stille bakgrunnsoppstart
docker compose up -d
```

Dette starter:

| Service        | URL                     |
|----------------|-------------------------|
| Web (frontend) | <http://localhost:8081> |
| API            | <http://localhost:8080> |
| Elasticsearch  | <http://localhost:9200> |
| MySQL          | localhost:3306          |

Første oppstart tar litt tid — Elasticsearch-imagen bygges med `ingest-attachment`-pluginen.

---

### 3. Kjør Worker lokalt

Worker må kjøres på maskinen der filene du vil indeksere ligger, siden den trenger tilgang til filsystemet.

```bash
# To run in current terminal:
dotnet run --project src/FileSearch.Worker

# To run worker in its own terminal window:
.\start-worker.ps1
```

---

### 4. Indekser filer

Åpne <http://localhost:8081>, velg en mappe via klienten, og søk i indekserte filer.

---

## Stopp og rydd opp

```bash
# Stopp containere
docker compose down

# Stopp og slett all data (database + elasticsearch)
docker compose down -v
```
