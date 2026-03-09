# Diagrams

## Sequence diagram

```mermaid

sequenceDiagram
    actor Bruker
    participant UI as Blazor WASM
    participant API as Backend API
    participant ES as Elasticsearch

    Bruker->>UI: Skriver inn søkeord
    UI->>API: GET /search?q=søkeord
    API->>ES: Query (match på innhold/filnavn)
    ES-->>API: Returnerer treff med relevans-score
    API-->>UI: Returnerer formaterte resultater
    UI-->>Bruker: Viser resultater med utdrag og filsti
```

## SystemArkitektur-diagram

```mermaid
flowchart TD
    A[Bruker skriver søkeord] --> B[UI sender request til API]
    B --> C[API spør Elasticsearch]
    C --> D{Fant treff?}
    D -- Ja --> E[Returner resultater til UI]
    D -- Nei --> F[Vis 'ingen treff' melding]
    E --> G[Bruker ser resultater]

```

## Relations

```mermaid

classDiagram
    class SearchController {
        +Search(query: string) SearchResult
    }

    class SearchService {
        +Query(query: string) List~SearchResult~
    }

    class IndexService {
        +IndexFile(file: File) void
        +DeleteFile(fileId: string) void
    }

    class SearchResult {
        +string FileId
        +string FileName
        +string FilePath
        +string Excerpt
    }

    class File {
        +string Id
        +string FileName
        +string FilePath
        +string Content
        +DateTime UploadedAt
    }

    SearchController --> SearchService : bruker
    SearchService --> SearchResult : returnerer
    IndexService --> File : indekserer
```
