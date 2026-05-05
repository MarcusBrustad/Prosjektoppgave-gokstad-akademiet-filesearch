# FileSearch

Course project for Subject 9 — file indexing and search using Elasticsearch and MySQL.

## Quickstart

### Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (to run the Worker locally)

---

### 1. Start infrastructure, API and Web

```bash
# With output in the terminal (useful the first time to verify everything starts correctly)
docker compose up

# Silent background start
docker compose up -d

# For first time setup you can also the following command to build the projects
docker compose up -d --build
```

This starts:

| Service        | URL                     |
| -------------- | ----------------------- |
| Web (frontend) | <http://localhost:8081> |
| API            | <http://localhost:8080> |
| Elasticsearch  | <http://localhost:9200> |
| MySQL          | localhost:3306          |

The first startup takes a little while — the Elasticsearch image is built with the `ingest-attachment` plugin.

---

### 2. Run the Worker locally

The Worker must run on the machine where the files you want to index are located, since it needs direct access to the file system.

```bash
# Run in the current terminal
dotnet run --project src/FileSearch.Worker --environment Development

# Run the Worker in its own terminal window
.\start-worker.ps1
```

---

### 3. Index files

Open <http://localhost:8081>, select a folder via the client, and search through indexed files.

---

## Stop and clean up

```bash
# Stop containers
docker compose down

# Stop and delete all data (database + Elasticsearch)
docker compose down -v
```

### Stop the Worker

To stop the Worker, close the terminal window it is running in, or use the script below.

> **Warning:** `stop-all-dotnet.ps1` kills **all** running .NET processes on your machine — not just the Worker. Do not run this if you have other .NET applications running that you do not want to stop.

```powershell
.\stop-all-dotnet.ps1
```
