# Systemdesign

  **Prosjekt:** Filsøk med Elastic Search
  **Versjon:** 0.1
  **Dato:** DD.MM.YYYY
  **Forfattere:** Benjamin Myhre Søiland, Marcus Hidle Brustad

  ---

  ## 1. System Oppsummering

  ### 1.1 Mål
  <!-- 1〜2 setninger om hva systemet skal utføre -->

  ### 1.2 Scope
  <!-- Hva skal inkluderes / Hva skal ikke inkluderes -->

  ---

  ## 2. Arkitektur

  ### 2.1 Arkitektur Diagram
```mermaid
  graph TD
      UI[Blazor WASM - Frontend]
      API[.NET API - Backend]
      ES[Elasticsearch]
      S3[S3 Bucket - Storage]

      UI -->|HTTP / REST| API
      API -->|Index / Search| ES
      API -->|Store / Retrieve files| S3
```
 
 ### 2.2 Komponenter

  
  |   Komponenter      |        Verktøy      |         Rolle                             |
  | -------------------|------------------   | ----------------------------------        |
  | Frontend           | Blazor WASM         | UI og brukerhåndtering                    |
  | Backend API        | .NET / ASP.NET Core | Business logikk、Elasticsearch tilkobling |
  | Søkemotor          | Elasticsearch       | Index definisjon, full-text search        |
  | Fillagring         | AWS S3              | Oppbevaring av filer                      |
  
---

 ## 3. Komponenter Detaljert

  3.1 Frontend (Blazor WASM)

  Hovedside/Komponenter:
  - SearchPage - Display for søkemotoren
  - ResultComponent - Resultat fra søk
  - UploadPage - Last opp ny fil

  3.2 Backend API (.NET)

  Arkitektur Lag:
  Controller → Service → Repository → Elasticsearch / S3

  Hoved Endpoints（Forslag）:

  
  | Metode   |         Path          |               Beskrivelse  │
  | -------- | -------------------   | -------------------------- |
  | POST     | /api/files/upload     | Filopplastning og indexing |
  | GET      | /api/search?q={query} | Full-text search           |
  | DELETE   | /api/files/{id}       | Fil-og-index sletting      |

  3.3 Elasticsearch

  Indexnavn: files

  Mapping（Forslag）:
  {
    "mappings": {
      "properties": {
        "fileName":  { "type": "keyword" },
        "fileType":  { "type": "keyword" },
        "content":   { "type": "text", "analyzer": "standard" },
        "uploadedAt":{ "type": "date" },
        "s3Key":     { "type": "keyword" }
      }
    }
  }

### 3.4 Fillagring (S3)

---

##  4. Dataflyt

  4.1 Filopplastningsflyt
```mermaid
  sequenceDiagram
      participant UI as Blazor WASM
      participant API as .NET API
      participant S3 as AWS S3
      participant ES as Elasticsearch

      UI->>API: POST /api/files/upload (file)
      API->>S3: Fillagring
      S3-->>API: S3 key returneres
      API->>ES: Indexere innhold
      ES-->>API: Returner index ID
      API-->>UI: 200 OK
```
### 4.2 Referanseflyt
```mermaid
  sequenceDiagram
      participant UI as Blazor WASM
      participant API as .NET API
      participant ES as Elasticsearch

      UI->>API: GET /api/search?q=query
      API->>ES: Sende search query
      ES-->>API: Returnere matchet resultat
      API-->>UI: Søkeresultat som JSON
```

---

## 5. Sikkerhet

  
  |   Item        |            Policy                       |
  |------------   |---------------------------------------  |
  | Autentisering | (Ubestemt / JWT / Ingen)                |
  | Filvalidering | Extension sjekk、Størrelsesbegrensning  |
  | CORS          | Begrens tillatet opprinnelser           |

---

##  6. Ikke-funksjonelle krav

  
  | Krav ID |             Krav                   |              Svarpolicy                         |
  |-------- |----------------------------        |-----------------------------------              |
  | NF-01   | Rask søkerespons                   | Utnyttelse av elasticsearch native search       |
  | NF-02   | Intuitivt UI                       | Enhetlig design med Blazorkomponenter           |
  | NF-03   | Håndtering av spesielle tegn（ÆØÅ）| Konfigurering av ES Analyzer for Unicode-støtte |
  | NF-04   | Forståelig feilmelding             | Vanlig feilhåndtering via Middleware            |

---

##  7. Åpne Spørsmål 

  Matcher Kravspesifikasjoner.md 6. Åpne spørsmål


  
  |  ID  |                            Spørsmål                            | Status |
  |------|------------------------------------------------------|-----------------|
  | Q-01 | Skal søket matche på alt innhold eller bare metadata?                 | Åpen     |
  | Q-02 | Skal brukeren kunne laste opp filer direkte på UI?                    | Åpen     |
  | Q-03 | Hva skjer hvis en fil slettes? Blir den slettet fra Indexering?       | Åpen     |
  | Q-04 | Skal man kunne spisse ned søket til mapper eller globalt alltid?      | Åpen     |

---
##  8. Endringslogg

  
  | Versjon |    Dato    | Endring | Forfatter |
  |----------|--------------|--------|------|
  | 0.1        | DD.MM.YYYY | Første utkast |      |

