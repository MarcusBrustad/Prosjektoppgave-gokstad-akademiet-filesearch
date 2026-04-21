# 🛠️ Refaktorering — Konkrete endringer
 
> Skrevet: 20. april 2026  
> Kontekst: Kursendring fra fillagrings-system til lokal søkemotor
 
---
 
## 1. `FileData`-modellen
 
**Før:** `FileName`, `ContentStream`, `ContentType`  
**Etter:** Kun `FilePath` (full sti til filen på disk)
 
- `Path.GetFileName(filePath)` brukes ved behov for filnavn
- `Path.GetExtension(filePath)` brukes ved behov for filtype
- Ingen stream-håndtering lenger — service åpner filen selv via path
```csharp
public record FileData
{
    public string FilePath { get; init; }
    // Path.GetFileName() og Path.GetExtension() ved behov
}
```
 
---
 
## 2. `HashedContent`-modellen
 
**Før:** `Id`, `ContentHash`, `ICollection<Title> Titles`  
**Etter:** `Id`, `ContentHash`, `LastWriteTime`
 
- `BucketPath` fjernes
- `LastWriteTime` flyttes til `FilePath`-tabellen (se punkt 3)
- Relasjonen til `FilePath`-tabellen beholdes (se punkt 3)
```csharp
public record HashedContent
{
    public Guid Id { get; init; }
    public string ContentHash { get; set; }
    public ICollection<FilePathEntry> Paths { get; set; } = new HashSet<FilePathEntry>();
}
```
 
---
 
## 3. `Title`-tabellen → `FilePathEntry`-tabellen
 
**Før:** `Title` — lagret filnavn, knyttet til `HashedContent`  
**Etter:** `FilePath` — lagrer full sti, knyttet til `HashedContent`
 
- Samme relasjon (`HashedContent` 1 → mange `FilePath`)
- Cascade delete beholdes
- `LastWriteTime` ligger her — ett DB-oppslag på path gir deg både `LastWriteTime` og koblingen til `HashedContent`
- Formål: samme innhold kan ligge på flere steder på disk — vi indekserer ikke duplikater
```csharp
public record FilePathEntry
{
    public Guid Id { get; init; }
    public string Path { get; init; }
    public DateTime LastWriteTime { get; set; }
    public Guid HashedContentId { get; init; }
}
```
 
---
 
## 4. Re-indekserings-logikk (ny)
 
Når worker finner en fil som allerede eksisterer i DB og hash har endret seg:
 
```
Har denne HashedContent flere paths linket?
    Ja → Fjern denne pathen fra listen → Indekser som ny fil
    Nei → Oppdater ContentHash i DB → Re-indekser i ES
```
 
---
 
## 5. Two-step sjekk før hashing (optimalisering)
 
For å unngå å lese hele filinnholdet unødvendig:
 
```
1. Sjekk LastWriteTime fra filsystem mot LastWriteTime i DB
    Uendret → Skip (ingen videre sjekk)
    Endret  → Hent og sammenlign ContentHash
                Uendret → Skip (fil åpnet men ikke endret)
                Endret  → Re-indekser
```
 
Bruker `File.GetLastWriteTimeUtc(filePath)` for first-pass.
 
---
 
## 6. `FileProcessingService`
 
- Fjern all S3-logikk (`UploadAsync` etc.)
- Ta inn `FileData` med `FilePath` istedenfor stream
- Legg til path-basert oppslag: finnes denne pathen allerede i DB?
- Legg til re-indekserings-logikk (se punkt 4)
- Rollback-mønster beholdes som før
---
 
## 7. Konfigurasjon
 
- Fjern `S3Options`
- Legg til `IndexingOptions`:
  - Liste over mapper som skal indekseres
  - `IncludeSubfolders` (bool)