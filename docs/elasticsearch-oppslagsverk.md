# Elasticsearch 8.17 — Praktisk Oppslagsverk
> Filsøk-prosjekt | Blazor WASM + ASP.NET Core API + ES 8.17
> N-gram analyzer: innhold (3,3), titles (3,4) | Felt: titles, innhold, content_hash, lastet_opp

---

## Innholdsfortegnelse

- [Elasticsearch 8.17 — Praktisk Oppslagsverk](#elasticsearch-817--praktisk-oppslagsverk)
  - [Innholdsfortegnelse](#innholdsfortegnelse)
  - [1. Indeksering av dokumenter](#1-indeksering-av-dokumenter)
    - [POST — opprett med auto-generert ID](#post--opprett-med-auto-generert-id)
    - [PUT — opprett/erstatt med kjent ID](#put--oppretterstatt-med-kjent-id)
  - [2. Søk med match query + boosting](#2-søk-med-match-query--boosting)
  - [3. Multi-field search — søk på tvers av felt i én query](#3-multi-field-search--søk-på-tvers-av-felt-i-én-query)
  - [4. Partial update — oppdatere titles-array](#4-partial-update--oppdatere-titles-array)
    - [Legg til en ny tittel i arrayen](#legg-til-en-ny-tittel-i-arrayen)
    - [Erstatt hele titles-arrayen](#erstatt-hele-titles-arrayen)
  - [5. Slette dokumenter](#5-slette-dokumenter)
    - [Slett ett dokument](#slett-ett-dokument)
    - [Slett basert på query (delete by query)](#slett-basert-på-query-delete-by-query)
  - [6. Highlighting — marker hva som matchet](#6-highlighting--marker-hva-som-matchet)
  - [7. Score explanation — forstå og debugge relevansscoring](#7-score-explanation--forstå-og-debugge-relevansscoring)
    - [explain på en enkelt query](#explain-på-en-enkelt-query)
    - [explain for ett spesifikt dokument](#explain-for-ett-spesifikt-dokument)
  - [8. Paginering av søkeresultater](#8-paginering-av-søkeresultater)
    - [Offset-basert (enkel, men treg ved store offsets)](#offset-basert-enkel-men-treg-ved-store-offsets)
    - [search\_after (anbefalt for dyp paginering)](#search_after-anbefalt-for-dyp-paginering)
  - [9. Fuzzy search — toleranse for skrivefeil (fase 2)](#9-fuzzy-search--toleranse-for-skrivefeil-fase-2)
  - [10. .NET Elasticsearch-klient — oppsett og grunnleggende bruk](#10-net-elasticsearch-klient--oppsett-og-grunnleggende-bruk)
    - [Installasjon](#installasjon)
    - [Oppsett i Program.cs / DI](#oppsett-i-programcs--di)
    - [Grunnleggende operasjoner](#grunnleggende-operasjoner)
  - [11. Feilhåndtering mot ES fra C#](#11-feilhåndtering-mot-es-fra-c)
    - [Sjekk svar med IsValidResponse](#sjekk-svar-med-isvalidresponse)
    - [Typiske feilscenarier](#typiske-feilscenarier)
    - [Eksempel med try/catch og logging](#eksempel-med-trycatch-og-logging)
  - [12. Kom i gang: steg-for-steg prioriteringsliste](#12-kom-i-gang-steg-for-steg-prioriteringsliste)
  - [13. Sjekk om dokument eksisterer på content\_hash](#13-sjekk-om-dokument-eksisterer-på-content_hash)
    - [Kibana Dev Tools](#kibana-dev-tools)
    - [C# med .NET-klienten](#c-med-net-klienten)
    - [Bruk i opplastingsflyten](#bruk-i-opplastingsflyten)
  - [14. Chunking — håndtering av store filer](#14-chunking--håndtering-av-store-filer)
    - [Dokumentstruktur for et chunk](#dokumentstruktur-for-et-chunk)
    - [Anbefalt chunk-størrelse og overlapp](#anbefalt-chunk-størrelse-og-overlapp)
    - [Søk mot chunk-indeks med highlighting](#søk-mot-chunk-indeks-med-highlighting)
    - [Deduplisering til unike filer i C#](#deduplisering-til-unike-filer-i-c)
    - [Modell for chunk-dokument](#modell-for-chunk-dokument)
  - [Hurtigreferanse — viktigste HTTP-kall](#hurtigreferanse--viktigste-http-kall)

---

## 1. Indeksering av dokumenter

### POST — opprett med auto-generert ID
```json
POST /filsok/_doc
{
  "titles": ["årsrapport-2024.pdf", "annual-report-2024.pdf"],
  "innhold": "Dette er innholdet i filen...",
  "content_hash": "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
  "lastet_opp": "2024-03-15T10:30:00Z"
}
```

### PUT — opprett/erstatt med kjent ID
```json
PUT /filsok/_doc/min-egendefinerte-id
{
  "titles": ["rapport.docx"],
  "innhold": "Filinnhold her...",
  "content_hash": "abc123...",
  "lastet_opp": "2024-03-15T10:30:00Z"
}
```
> ⚠️ PUT med eksisterende ID **erstatter hele dokumentet**. Bruk `_update` for delvise endringer.

📎 [Docs: Index API](https://www.elastic.co/guide/en/elasticsearch/reference/current/docs-index_.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
Indeksering er prosessen der du sender et dokument til Elasticsearch og gjør det søkbart. ES lagrer dokumentet som JSON og bygger samtidig opp en invertert indeks — en struktur som mapper hvert analysert token til hvilke dokumenter det forekommer i.

**Hvorfor bruker vi det?**  
I filsøk-prosjektet vårt indekserer vi filens innhold og titler slik at de blir søkbare via n-gram-analyzeren. Vi velger mellom `POST` (auto-ID) og `PUT` (egendefinert ID) avhengig av om vi ønsker å bruke `content_hash` direkte som dokument-ID for enklere duplikatoppslag.

**Hvordan fungerer det?**  
Når et dokument indekseres, kjøres tekstverdiene gjennom den konfigurerte analyzeren som bryter innholdet opp i tokens og lagrer disse i indeksen. `PUT` med eksisterende ID erstatter hele dokumentet — det er ikke en merge, men en full overskriving. Vil du bare oppdatere enkeltfelt, skal du bruke `_update` i stedet (se seksjon 4).

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 2. Søk med match query + boosting

Boost gjør at treff i `titles` vektes høyere enn treff i `innhold`.

```json
GET /filsok/_search
{
  "query": {
    "bool": {
      "should": [
        {
          "match": {
            "titles": {
              "query": "årsrapport",
              "boost": 3
            }
          }
        },
        {
          "match": {
            "innhold": {
              "query": "årsrapport",
              "boost": 1
            }
          }
        }
      ]
    }
  }
}
```

> 💡 `should` betyr ELLER — dokumentet trenger ikke treffe begge, men det som treffer flere får høyere score.

📎 [Docs: match query](https://www.elastic.co/guide/en/elasticsearch/reference/current/query-dsl-match-query.html) | [Boosting](https://www.elastic.co/guide/en/elasticsearch/reference/current/query-dsl-boosting-query.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
`match`-query er standardmåten å søke i tekstfelt på. Den analyserer søkestrengen med samme analyzer som feltet bruker ved indeksering, og finner dokumenter der de resulterende tokenene matcher.

**Hvorfor bruker vi det?**  
I filsøk-prosjektet ønsker vi at et treff i filnavnet (`titles`) skal veie tyngre enn et treff i selve innholdet. Boost-verdien lar oss uttrykke denne prioriteringen direkte i queryen uten å endre indeksen.

**Hvordan fungerer det?**  
Relevansscoring er basert på BM25-algoritmen, som tar hensyn til hvor ofte søkeordet forekommer i dokumentet og hvor sjeldent det er på tvers av alle dokumenter. `boost` er en multiplikator på den beregnede scoren — `boost: 3` på `titles` betyr at et treff der teller tre ganger så mye som et treff i `innhold`. `bool`-queryen med `should` summerer bidragene fra begge felt, slik at dokumenter som treffer i begge naturlig flyter opp i rangeringen.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 3. Multi-field search — søk på tvers av felt i én query

`multi_match` lar deg søke i flere felt med én spørring.

```json
GET /filsok/_search
{
  "query": {
    "multi_match": {
      "query": "årsrapport regnskap",
      "fields": ["titles^3", "innhold^1"],
      "type": "best_fields"
    }
  }
}
```

**`type`-alternativer:**

| Type | Når bruke |
|---|---|
| `best_fields` | Prioriter feltet med høyest score (default) |
| `most_fields` | Summer score fra alle felt — bra for n-gram |
| `cross_fields` | Søkeord kan fordeles på tvers av felt |

> 💡 For n-gram-indekser er `most_fields` ofte bedre enn `best_fields`, fordi n-gram-matches fra både `titles` og `innhold` summeres.

📎 [Docs: multi_match](https://www.elastic.co/guide/en/elasticsearch/reference/current/query-dsl-multi-match-query.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
`multi_match` er en spørring som søker i flere felt samtidig med én og samme søketekst. Det er i praksis en snarvei for å skrive `bool/should` med separate `match`-queries per felt.

**Hvorfor bruker vi det?**  
I filsøk-prosjektet vil vi alltid søke i både `titles` og `innhold` i én operasjon. `multi_match` med feltboost (`titles^3`) gir oss det kompakt og uten duplisering.

**Hvordan fungerer det?**  
Valget av `type` er kritisk for n-gram-indekser. `best_fields` tar kun scoren fra det feltet som matcher best og ser bort fra resten — dette kan undergrave n-gram-fordelen der mange overlappende tokens bidrar fra begge felt. `most_fields` summerer i stedet scorebidragene fra alle felt, noe som gir mer rettferdig vekting når n-gram-tokens matcher på tvers. `cross_fields` er designet for strukturerte data der ett søkeord kan tilhøre forskjellige felt (f.eks. fornavn og etternavn) og er sjelden riktig for fri tekst.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 4. Partial update — oppdatere titles-array

Bruk `_update` for å endre enkeltfelt uten å sende hele dokumentet.

### Legg til en ny tittel i arrayen
```json
POST /filsok/_update/dokument-id
{
  "script": {
    "source": "if (!ctx._source.titles.contains(params.nyTittel)) { ctx._source.titles.add(params.nyTittel) }",
    "lang": "painless",
    "params": {
      "nyTittel": "kopi-av-rapport.pdf"
    }
  }
}
```

### Erstatt hele titles-arrayen
```json
POST /filsok/_update/dokument-id
{
  "doc": {
    "titles": ["ny-tittel.pdf", "annen-tittel.pdf"]
  }
}
```

> 💡 `doc`-tilnærmingen er enklere for direkte feltoppdatering. Bruk `script` når du trenger logikk (f.eks. "ikke legg til duplikater").

📎 [Docs: Update API](https://www.elastic.co/guide/en/elasticsearch/reference/current/docs-update.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
`_update` lar deg endre enkeltfelt i et eksisterende dokument uten å sende hele dokumentet på nytt. Du kan enten sende en `doc`-blokk med direkte feltoppdatering, eller et Painless-skript for mer avansert logikk.

**Hvorfor bruker vi det?**  
I prosjektet vårt kan den samme filen lastes opp med forskjellige filnavn. I stedet for å indeksere på nytt vil vi bare legge til det nye filnavnet i `titles`-arrayen — og Painless-skriptet lar oss sjekke om tittelen allerede finnes før vi legger den til.

**Hvordan fungerer det?**  
Internt henter ES dokumentet, anvender endringen, og reindekserer det som en ny versjon — dokumentet er teknisk sett immutable. Painless er et server-side skriptspråk som kjøres inne i ES med tilgang til `ctx._source` (dokumentets nåværende tilstand) og `params` (verdier du sender med fra klienten). Å sende parametere via `params` i stedet for å hardkode verdier direkte i `source`-strengen er viktig for ytelse: ES kan kompilere og cache skriptmalen, og kun bytte ut parameterverdiene ved hvert kall.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 5. Slette dokumenter

### Slett ett dokument
```json
DELETE /filsok/_doc/dokument-id
```

### Slett basert på query (delete by query)
```json
POST /filsok/_delete_by_query
{
  "query": {
    "term": {
      "content_hash": "abc123..."
    }
  }
}
```

> ⚠️ `_delete_by_query` er asynkron for store datasett — returner en task-ID du kan følge med `GET /_tasks/<task-id>`.

📎 [Docs: Delete API](https://www.elastic.co/guide/en/elasticsearch/reference/current/docs-delete.html) | [Delete by query](https://www.elastic.co/guide/en/elasticsearch/reference/current/docs-delete-by-query.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
ES støtter to former for sletting: enkel sletting av ett kjent dokument via ID, og query-basert sletting der alle dokumenter som matcher en spørring fjernes.

**Hvorfor bruker vi det?**  
Når en fil slettes i prosjektet vårt, må vi fjerne den fra ES-indeksen slik at den ikke dukker opp i søkeresultater. Query-basert sletting på `content_hash` er nyttig hvis vi ikke kjenner ES-ID-en men har hashen tilgjengelig.

**Hvordan fungerer det?**  
Sletting i ES er internt en "myk" operasjon: dokumentet markeres som slettet (tombstone) og er umiddelbart ute av søkeresultater, men diskplassen frigjøres først når Lucene-segmentene merges i bakgrunnen. `_delete_by_query` itererer gjennom søkeresultater og sletter batch for batch, og er derfor asynkron ved store volumer. Husk at sletting fra ES og S3 er to separate operasjoner uten transaksjonsgaranti — en feil mellom de to kan gi inkonsistente tilstander der filen finnes i én men ikke begge.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 6. Highlighting — marker hva som matchet

Highlighting returnerer utdrag fra dokumentet der søkeordet er fremhevet.

```json
GET /filsok/_search
{
  "query": {
    "multi_match": {
      "query": "årsrapport",
      "fields": ["titles^3", "innhold"]
    }
  },
  "highlight": {
    "fields": {
      "innhold": {
        "fragment_size": 150,
        "number_of_fragments": 3,
        "pre_tags": ["<mark>"],
        "post_tags": ["</mark>"]
      },
      "titles": {
        "number_of_fragments": 0
      }
    }
  }
}
```

**Svar (utdrag):**
```json
{
  "hits": {
    "hits": [
      {
        "_source": { "titles": ["årsrapport-2024.pdf"] },
        "highlight": {
          "innhold": ["... dette er <mark>årsrapport</mark>en for 2024 ..."],
          "titles": ["<mark>årsrapport</mark>-2024.pdf"]
        }
      }
    ]
  }
}
```

> 💡 `number_of_fragments: 0` på `titles` returnerer hele feltet uthevet — bra for korte felt som filnavn.
> `fragment_size` angir tegn per utdrag.

📎 [Docs: Highlighting](https://www.elastic.co/guide/en/elasticsearch/reference/current/highlighting.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
Highlighting er en funksjon som returnerer tekstutdrag fra dokumentet med søkeordet visuelt markert — typisk med HTML-tagger som `<mark>`. Utdragene vises i søkeresultatet slik at brukeren ser i hvilken kontekst søkeordet forekommer.

**Hvorfor bruker vi det?**  
I filsøk-prosjektet ønsker vi å vise relevante tekstbiter fra filinnholdet under hvert treff, slik at brukeren kan vurdere om filen er det de leter etter uten å åpne den. For `titles`-feltet vil vi fremheve hele filnavnet.

**Hvordan fungerer det?**  
Highlighting skjer post-query: ES lokaliserer token-posisjonene som matchet i søket, og henter de omliggende tekstbitene fra `_source`. Et viktig poeng med n-gram-indekser er at ES fremhever de originale ordene fra `_source`, ikke de faktiske n-gram-tokenene — brukeren ser altså lesbar tekst, ikke fragmenterte trigrams. `fragment_size` styrer lengden på hvert utdrag i antall tegn, mens `number_of_fragments: 0` returnerer hele feltinnholdet uthevet, noe som er riktig for korte felt som filnavn.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 7. Score explanation — forstå og debugge relevansscoring

### explain på en enkelt query
```json
GET /filsok/_search
{
  "explain": true,
  "query": {
    "multi_match": {
      "query": "årsrapport",
      "fields": ["titles^3", "innhold"]
    }
  }
}
```

Svaret inneholder en `_explanation`-blokk per treff:

```json
{
  "_explanation": {
    "value": 4.5,
    "description": "sum of:",
    "details": [
      {
        "value": 3.2,
        "description": "weight(titles:ars in 0) [PerFieldSimilarity], result of:",
        "details": [...]
      }
    ]
  }
}
```

### explain for ett spesifikt dokument
```json
GET /filsok/_explain/dokument-id
{
  "query": {
    "match": {
      "innhold": "årsrapport"
    }
  }
}
```

> 💡 Nyttig for å forstå **hvorfor** et dokument scorer høyt/lavt. Bruk `_explain` for å verifisere at n-gram-analyzer fungerer som forventet — du kan se hvilke tokens som faktisk matcher.

📎 [Docs: Explain API](https://www.elastic.co/guide/en/elasticsearch/reference/current/search-explain.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
`explain` er et debug-verktøy som viser den detaljerte beregningen bak relevansscoren `_score` for hvert treff. Du kan bruke det direkte i en søkespørring eller mot ett spesifikt dokument via `_explain`-endepunktet.

**Hvorfor bruker vi det?**  
Med n-gram-indeksering er det ikke alltid åpenbart hvilke tokens som faktisk bidrar til scoren. `explain` lar oss verifisere at analyzeren vår virker som forventet — for eksempel at "årsrapport" brytes opp i trigrams som "års", "rsr", "sra" og at disse faktisk matcher.

**Hvordan fungerer det?**  
ES bruker BM25-algoritmen der scoren er et produkt av termfrekvens (TF), invers dokumentfrekvens (IDF) og feltlengdenormalisering. `explain` eksponerer hele dette beregningstreet som en nestet JSON-struktur, slik at du kan se nøyaktig hvilket bidrag hvert enkelt n-gram-token gir. Slå alltid av `explain: true` i produksjon — det øker responstiden merkbart fordi ES må bygge forklaringstreet for hvert treff.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 8. Paginering av søkeresultater

### Offset-basert (enkel, men treg ved store offsets)
```json
GET /filsok/_search
{
  "from": 0,
  "size": 10,
  "query": {
    "multi_match": {
      "query": "rapport",
      "fields": ["titles^3", "innhold"]
    }
  }
}
```

- `from`: hopp over N treff (offset)
- `size`: antall treff å returnere

**Side 2:** `"from": 10, "size": 10`

> ⚠️ ES tillater maks `from + size = 10 000` som standard. For dypere paginering, bruk `search_after`.

### search_after (anbefalt for dyp paginering)
```json
GET /filsok/_search
{
  "size": 10,
  "sort": [
    { "_score": "desc" },
    { "_id": "asc" }
  ],
  "search_after": [4.5, "forrige-dokument-id"]
}
```

> 💡 Bruk sorteringsverdi fra siste treff i forrige side som `search_after`-parameter i neste kall.

📎 [Docs: Paginate results](https://www.elastic.co/guide/en/elasticsearch/reference/current/paginate-search-results.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
Paginering deler søkeresultater opp i sider slik at ikke alle treff returneres på én gang. ES støtter to mekanismer: offset-basert (`from`/`size`) og markørbasert (`search_after`).

**Hvorfor bruker vi det?**  
I filsøk-prosjektet vil Blazor-frontenden vise resultater side for side. For vanlig bruk der folk klikker seg gjennom de første sidene er `from`/`size` enkel og tilstrekkelig — de fleste brukere går aldri forbi side 3.

**Hvordan fungerer det?**  
`from`/`size` fungerer ved at ES internt henter `from + size` dokumenter, sorterer dem, og kaster de første `from`. Dette betyr at jo dypere inn i resultatsettene du paginer, jo mer arbeid gjør ES — side 100 med 10 treff krever prosessering av 1010 dokumenter. `search_after` løser dette ved å bruke sorteringsverdiene fra siste treff på forrige side som en markør, slik at ES hopper direkte til riktig posisjon. Grensen på `from + size = 10 000` er en sikkerhetsventil som beskytter klyngen mot utilsiktet overbelastning.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 9. Fuzzy search — toleranse for skrivefeil (fase 2)

Fuzzy søk finner treff selv med skrivefeil, basert på Levenshtein-distanse.

```json
GET /filsok/_search
{
  "query": {
    "multi_match": {
      "query": "arsraport",
      "fields": ["titles^3", "innhold"],
      "fuzziness": "AUTO"
    }
  }
}
```

**`fuzziness`-verdier:**

| Verdi | Betyr |
|---|---|
| `"AUTO"` | 0 redigeringer for 1-2 tegn, 1 for 3-5, 2 for 6+ (anbefalt) |
| `0` | Eksakt match |
| `1` | 1 tegns avvik (bytte, sletting, innsetting) |
| `2` | 2 tegns avvik (maks anbefalt) |

> ⚠️ Fuzzy + n-gram kan gi mange irrelevante treff — test grundig. Fuzzy opererer på search-time tokens, ikke n-gram tokens.

📎 [Docs: Fuzziness](https://www.elastic.co/guide/en/elasticsearch/reference/current/common-options.html#fuzziness)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
Fuzzy search finner treff selv om søkeordet inneholder skrivefeil, ved å tillate et visst antall tegnavvik (Levenshtein-distanse) mellom søkeordet og indekserte tokens.

**Hvorfor bruker vi det?**  
N-gram-indeksering dekker allerede partielle ord og deler av ord, men hjelper ikke hvis brukeren skriver "årsrapprot" i stedet for "årsrapport". Fuzzy search er en fase 2-funksjon som legger toleranse for rene skrivefeil oppå n-gram-søket.

**Hvordan fungerer det?**  
Fuzzy opererer på search-time tokens — ikke på n-gram-tokenene i indeksen. "arsraport" analyseres til én token, og ES leter etter indekserte tokens innenfor angitt Levenshtein-avstand. `AUTO` skalerer toleransen automatisk etter ordlengde: korte ord endres ikke, lengre ord tillater inntil 2 avvik. Vær oppmerksom på at fuzzy kombinert med n-gram kan gi mange overlappende og uforutsigbare treff — test grundig med faktiske søkedata før du aktiverer det.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 10. .NET Elasticsearch-klient — oppsett og grunnleggende bruk

### Installasjon
```bash
dotnet add package Elastic.Clients.Elasticsearch
```

> 💡 Dette er den offisielle 8.x-klienten (ikke den gamle `NEST`-pakken).

### Oppsett i Program.cs / DI
```csharp
// Program.cs
var settings = new ElasticsearchClientSettings(new Uri("http://localhost:9200"))
    .DefaultIndex("filsok");

builder.Services.AddSingleton(new ElasticsearchClient(settings));
```

### Grunnleggende operasjoner

```csharp
// Modell
public record FilDokument
{
    public string[] Titles { get; init; } = [];
    public string Innhold { get; init; } = string.Empty;
    public string ContentHash { get; init; } = string.Empty;
    public DateTimeOffset LastetOpp { get; init; }
}

// Indekser et dokument
var response = await client.IndexAsync(new FilDokument
{
    Titles = ["rapport.pdf"],
    Innhold = "Innholdet her...",
    ContentHash = "abc123",
    LastetOpp = DateTimeOffset.UtcNow
}, r => r.Index("filsok").Id("min-id"));

// Søk
var searchResponse = await client.SearchAsync<FilDokument>(s => s
    .Index("filsok")
    .From(0)
    .Size(10)
    .Query(q => q
        .MultiMatch(mm => mm
            .Query("årsrapport")
            .Fields(new[] { "titles^3", "innhold" })
        )
    )
);

foreach (var hit in searchResponse.Hits)
{
    Console.WriteLine($"ID: {hit.Id}, Score: {hit.Score}");
    Console.WriteLine($"Titler: {string.Join(", ", hit.Source!.Titles)}");
}
```

📎 [Docs: .NET Client 8.x](https://www.elastic.co/guide/en/elasticsearch/client/net-api/current/index.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
`Elastic.Clients.Elasticsearch` er den offisielle 8.x .NET-klienten for Elasticsearch. Den tilbyr et sterkt typet, fluent API som oversetter C#-kode til de riktige HTTP-kallene mot ES.

**Hvorfor bruker vi det?**  
I ASP.NET Core-APIet vårt lar klienten oss skrive søk og indeksering som typesikker C#-kode i stedet for rå JSON. Vi registrerer den som `Singleton` i DI-containeren fordi den internt administrerer en HTTP-tilkoblings-pool mot ES — én delt instans er det riktige mønsteret.

**Hvordan fungerer det?**  
Klienten bruker `System.Text.Json` under panseret og serialiserer/deserialiserer automatisk mellom C#-modeller og ES-dokumenter via den generiske typeparameteren (`FilDokument`). `ElasticsearchClientSettings` er konfigurasjonssenteret: her setter du URL, standard indeks, autentisering og debug-modus. I utvikling kan `.EnableDebugMode()` slås på for å logge full request/response, noe som er svært nyttig for å feilsøke queries før du oversetter dem fra Kibana Dev Tools til C#.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 11. Feilhåndtering mot ES fra C#

### Sjekk svar med IsValidResponse
```csharp
var response = await client.SearchAsync<FilDokument>(s => s
    .Index("filsok")
    .Query(q => q.MatchAll())
);

if (!response.IsValidResponse)
{
    // Logg feildetaljer
    var debugInfo = response.DebugInformation;
    var serverError = response.ElasticsearchServerError;
    
    // Kast eller håndter
    throw new InvalidOperationException(
        $"ES-feil: {serverError?.Error?.Reason ?? debugInfo}"
    );
}
```

### Typiske feilscenarier

| Scenario | Hva sjekke |
|---|---|
| Nettverksfeil / ES nede | `response.OriginalException` |
| Indeks eksisterer ikke | `response.ElasticsearchServerError?.Status == 404` |
| Mapping-konflikt | `response.ElasticsearchServerError?.Error?.Type == "mapper_parsing_exception"` |
| Timeout | `response.OriginalException is TransportException` |

### Eksempel med try/catch og logging
```csharp
public async Task<IReadOnlyCollection<FilDokument>> SokAsync(string query)
{
    try
    {
        var response = await _client.SearchAsync<FilDokument>(s => s
            .Index("filsok")
            .Query(q => q
                .MultiMatch(mm => mm
                    .Query(query)
                    .Fields(new[] { "titles^3", "innhold" })
                )
            )
        );

        if (!response.IsValidResponse)
        {
            _logger.LogError("ES søk feilet: {Error}",
                response.ElasticsearchServerError?.Error?.Reason);
            return [];
        }

        return response.Documents;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Uventet feil mot Elasticsearch");
        return [];
    }
}
```

> 💡 I utvikling: sett `.EnableDebugMode()` på `ElasticsearchClientSettings` for å se full request/response-logging.
> I produksjon: bruk strukturert logging med `_logger`, ikke `DebugInformation`.

📎 [Docs: Handling errors](https://www.elastic.co/guide/en/elasticsearch/client/net-api/current/handling-responses.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
Feilhåndtering mot ES skjer i to lag: transportfeil (nettverket er nede, timeout) som kaster exceptions, og applikasjonsfeil (ES svarte men med en feilstatus) som reflekteres i `IsValidResponse`.

**Hvorfor bruker vi det?**  
I en produksjons-API er det kritisk å håndtere begge feilkategoriene eksplisitt. En ES-node kan midlertidig være utilgjengelig uten at det bør krasje hele ASP.NET Core-APIet — vi vil returnere en meningsfull feil til klienten og logge nok informasjon til at vi kan feilsøke.

**Hvordan fungerer det?**  
`try/catch` fanger opp transportfeil som `TransportException` der `OriginalException` inneholder den underliggende årsaken. `IsValidResponse` sjekker om ES faktisk returnerte et gyldig svar — her finner du detaljer i `ElasticsearchServerError?.Error?.Reason`. `DebugInformation` er nyttig under utvikling men bør aldri logges i produksjon da det kan inneholde sensitiv data; bruk strukturert logging med `_logger.LogError` og en kontrollert feilmelding i stedet.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 12. Kom i gang: steg-for-steg prioriteringsliste

> Mapping er ferdig. Dette er anbefalt rekkefølge for å få systemet til å fungere ende-til-ende.

**Steg 1 — Verifiser ES-tilkobling fra C#**
Installer `Elastic.Clients.Elasticsearch`, sett opp `ElasticsearchClientSettings` i `Program.cs` og ping indeksen med `GET /filsok/_mapping` for å bekrefte at mapping er synlig fra koden.

**Steg 2 — Duplikatsjekk (content_hash)**
Implementer sjekken som skjer *før* indeksering: beregn SHA-256 av filen, søk på `content_hash` (se seksjon 13). Hvis treff → oppdater `titles`-array i stedet for å indeksere på nytt.

**Steg 3 — Fil til S3, metadata til ES**
Last opp fil til S3, generer en stabil dokument-ID (f.eks. hash eller GUID), og indekser deretter dokumentet i ES med `PUT /filsok/_doc/{id}` (seksjon 1). Beslutning: bruk `content_hash` som ES-ID for enkel oppslag, eller en separat GUID?

**Steg 4 — Grunnleggende søk i API**
Implementer et enkelt `GET /api/search?q=...`-endepunkt i ASP.NET Core som kaller ES med `multi_match` mot `titles` og `innhold` med boosting (seksjon 2–3). Returner titler og score.

**Steg 5 — Paginering**
Legg til `from`/`size`-parametere i søkeendepunktet (seksjon 8). Test at sidebytting fungerer korrekt i Blazor WASM.

**Steg 6 — Highlighting**
Legg til `highlight`-blokk i søkekallet og returner utdrag til frontend (seksjon 6). Vis `<mark>`-tags i Blazor UI.

**Steg 7 — Partial update av titles**
Implementer `POST /api/files/{id}/titles`-endepunkt som legger til ny tittel i `titles`-array uten å overskrive dokumentet (seksjon 4). Brukes når samme fil lastes opp med nytt navn.

**Steg 8 — Sletting**
Implementer `DELETE /api/files/{id}` som sletter fra ES (og eventuelt S3) (seksjon 5).

**Steg 9 — Feilhåndtering og logging**
Wrap alle ES-kall i try/catch med `IsValidResponse`-sjekk og strukturert logging (seksjon 11). Legg til `EnableDebugMode()` i utviklingsmiljøet.

**Steg 10 (fase 2) — Fuzzy search**
Legg til `fuzziness: "AUTO"` i søkekallet for å tolerere skrivefeil (seksjon 9). Test grundig mot n-gram-indeksen.

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
En prioritert implementeringsliste som beskriver hvilken rekkefølge de ulike ES-funksjonene bør bygges ut i, fra tilkobling til ferdig søkende system.

**Hvorfor bruker vi det?**  
Å bygge i feil rekkefølge kan gi inkonsistente data som er vanskelige å rydde opp i — for eksempel hvis du indekserer dokumenter før duplikatsjekken er på plass. Listen er designet etter "fail fast, validate early"-prinsippet: verifiser grunnlaget før du bygger videre.

**Hvordan fungerer det?**  
Steg 2 og 3 (duplikatsjekk og indeksering) henger tett sammen og bør testes som én enhet, siden de til sammen utgjør hele opplastingsflyten. Fase 2-funksjoner som fuzzy search er bevisst skilt ut: n-gram-indeksering dekker allerede mange av de samme scenarioene, og det er lettere å vurdere behovet for fuzzy etter at du har sett faktiske søkemønstre fra brukerne.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 13. Sjekk om dokument eksisterer på content_hash

Duplikatsjekken i opplastingsflyten: søk på `content_hash` (keyword-felt, eksakt match) *før* du indekserer. Bruker `term`-query — ikke `match` — fordi `keyword`-felt ikke analyseres.

### Kibana Dev Tools
```json
GET /filsok/_search
{
  "query": {
    "term": {
      "content_hash": "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"
    }
  },
  "_source": ["titles", "content_hash"],
  "size": 1
}
```

**Svar — dokument finnes:**
```json
{
  "hits": {
    "total": { "value": 1 },
    "hits": [
      {
        "_id": "min-dokument-id",
        "_source": {
          "titles": ["årsrapport-2024.pdf"],
          "content_hash": "e3b0c44298fc1c14..."
        }
      }
    ]
  }
}
```

**Svar — dokument finnes ikke:** `"total": { "value": 0 }` og tom `hits`-array.

> 💡 `"size": 1` — vi trenger bare bekreftelse på om det finnes, ikke alle treff. `_source` begrenser feltene som returneres for å spare båndbredde.

### C# med .NET-klienten

```csharp
public async Task<DuplikatResultat?> SjekkDuplikatAsync(string contentHash)
{
    var response = await _client.SearchAsync<FilDokument>(s => s
        .Index("filsok")
        .Size(1)
        .Source(src => src.Includes(i => i.Fields(
            f => f.Titles,
            f => f.ContentHash
        )))
        .Query(q => q
            .Term(t => t
                .Field(f => f.ContentHash)
                .Value(contentHash)
            )
        )
    );

    if (!response.IsValidResponse)
    {
        _logger.LogError("Duplikatsjekk feilet: {Error}",
            response.ElasticsearchServerError?.Error?.Reason);
        throw new InvalidOperationException("Kunne ikke sjekke duplikat mot Elasticsearch.");
    }

    var treff = response.Hits.FirstOrDefault();
    if (treff is null) return null;

    return new DuplikatResultat(
        EsId: treff.Id!,
        Titles: treff.Source!.Titles
    );
}

// Returntype
public record DuplikatResultat(string EsId, string[] Titles);
```

### Bruk i opplastingsflyten

```csharp
var hash = BeregneHash(filBytes); // SHA-256

var duplikat = await SjekkDuplikatAsync(hash);

if (duplikat is not null)
{
    // Samme innhold finnes — legg til ny tittel i stedet
    await LeggTilTittelAsync(duplikat.EsId, nyttFilnavn);
    return OpplastingResultat.Duplikat(duplikat.EsId);
}

// Ikke duplikat — last opp til S3 og indekser
await LastOppTilS3Async(filBytes, nyttFilnavn);
await IndekserDokumentAsync(hash, nyttFilnavn, filInnhold);
return OpplastingResultat.Ny();
```

> ⚠️ Bruk alltid `term`-query (ikke `match`) mot `keyword`-felt. `match` ville forsøkt å analysere søkestrengen, men `keyword`-felt har ingen analyzer — da får du aldri treff.

📎 [Docs: Term query](https://www.elastic.co/guide/en/elasticsearch/reference/current/query-dsl-term-query.html)

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
`term`-query matcher på eksakt feltverdi uten noen analysering. Den brukes utelukkende mot `keyword`-felt og andre ikke-analyserte felt der du vil ha presis, bokstavelig likhet.

**Hvorfor bruker vi det?**  
`content_hash` er et `keyword`-felt som lagrer SHA-256-hashen uforandret. Duplikatsjekken vår er avhengig av eksakt match — et "nesten riktig" treff er meningsløst her. `term`-query er den eneste riktige mekanismen for dette.

**Hvordan fungerer det?**  
`keyword`-felt analyseres ikke ved indeksering — verdien lagres som én udelelig token akkurat slik den ble sendt inn. `match`-query ville forsøkt å analysere søkestrengen, men siden det ikke finnes analyserte tokens i `keyword`-feltet å matche mot, ville du alltid fått 0 treff. `_source`-filtrering (`_source: ["titles", "content_hash"]`) er god praksis generelt: ved å be om kun de feltene vi trenger unngår vi å overføre store `innhold`-tekster unødvendig, noe som gir raskere respons og lavere nettverksbelastning.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## 14. Chunking — håndtering av store filer

Store filer deles opp i mindre tekstbiter (chunks) før indeksering. Hvert chunk er et selvstendig ES-dokument, men alle chunks fra samme fil peker tilbake til originalfilen via `fil_id`.

### Dokumentstruktur for et chunk

```json
{
  "fil_id": "referanse-til-originalfil",
  "filnavn": "stor-bok.pdf",
  "chunk_index": 3,
  "innhold": "...innholdet i dette chunket...",
  "content_hash": "hash-av-dette-chunkets-innhold",
  "lastet_opp": "2026-03-12"
}
```

> 💡 `chunk_index` forteller hvilken rekkefølge chunkene hører til i den originale filen. `fil_id` er nøkkelen som binder alle chunks fra én fil sammen.

### Anbefalt chunk-størrelse og overlapp

En god tommelfingerregel for tekstfiler:

| Parameter | Anbefalt verdi | Begrunnelse |
|---|---|---|
| Chunk-størrelse | 500–1000 ord | Stort nok for kontekst, lite nok for presis scoring |
| Overlapp | 50–100 ord | Fanger setninger som krysser chunk-grenser |

```
Chunk 2: [...slutten av chunk 2...]
                        ↕ overlapp (50–100 ord)
Chunk 3: [...starten av chunk 3...]
```

### Søk mot chunk-indeks med highlighting

```json
GET /filsok/_search
{
  "query": {
    "multi_match": {
      "query": "årsrapport regnskap",
      "fields": ["filnavn^3", "innhold^1"],
      "type": "most_fields"
    }
  },
  "highlight": {
    "fields": {
      "innhold": {
        "fragment_size": 150,
        "number_of_fragments": 2,
        "pre_tags": ["<mark>"],
        "post_tags": ["</mark>"]
      }
    }
  },
  "_source": ["fil_id", "filnavn", "chunk_index"],
  "size": 20
}
```

### Deduplisering til unike filer i C#

Søket returnerer mange chunks fra samme fil. I C#/frontend dedupliserer vi til unike originalfiler basert på `fil_id`, og beholder det chunk-treffet med høyest score per fil:

```csharp
public record ChunkTreff(string FilId, string Filnavn, double? Score, string[] Highlights);

public IReadOnlyList<ChunkTreff> DedupliserTilUnike(IReadOnlyCollection<Hit<ChunkDokument>> hits)
{
    return hits
        .GroupBy(hit => hit.Source!.FilId)
        .Select(gruppe => gruppe
            .OrderByDescending(hit => hit.Score)
            .First())
        .Select(hit => new ChunkTreff(
            FilId:      hit.Source!.FilId,
            Filnavn:    hit.Source!.Filnavn,
            Score:      hit.Score,
            Highlights: hit.Highlight?.GetValueOrDefault("innhold")?.ToArray() ?? []
        ))
        .OrderByDescending(t => t.Score)
        .ToList();
}
```

> 💡 `GroupBy(fil_id)` + `OrderByDescending(score).First()` gir deg det mest relevante chunk-utdraget per fil. Denne listen brukes i høyre kolonne i UI-et; venstre kolonne kan vise alle chunk-treff ufiltrert for dypere kontekst.

### Modell for chunk-dokument

```csharp
public record ChunkDokument
{
    public string FilId { get; init; } = string.Empty;
    public string Filnavn { get; init; } = string.Empty;
    public int ChunkIndex { get; init; }
    public string Innhold { get; init; } = string.Empty;
    public string ContentHash { get; init; } = string.Empty;
    public DateOnly LastetOpp { get; init; }
}
```

<details>
<summary>📖 Teori og forklaring</summary>

**Hva er dette?**  
Chunking er strategien der store filer deles opp i mindre, overlappende tekstbiter som indekseres som separate ES-dokumenter. Hvert chunk er søkbart for seg selv, mens `fil_id` binder alle chunks fra samme fil sammen.

**Hvorfor bruker vi det?**  
To problemer oppstår ved indeksering av store filer som én enhet. For det første har ES en grense på 100 MB per dokument, men allerede langt under dette blir ytelsen dårlig. For det andre ødelegger store dokumenter TF/IDF-scoringen: et søkeord som forekommer én gang i en 500-siders bok drukner i feltlengde-normaliseringen og rangeres lavere enn det samme ordet i et kort dokument. Chunking gir hvert tekstsegment sin egen score, noe som gir langt bedre søkepresisjon.

**Hvordan fungerer det?**  
Overlapp mellom chunks er viktig fordi meningsfulle setninger ofte krysser chunk-grenser — uten overlapp kan en setning bli kappet på midten og gi dårlig highlighting. Dedupliseringen i C# skjer etter at ES har returnert chunk-treffene: `GroupBy(fil_id)` samler alle chunks fra samme fil, og `OrderByDescending(score).First()` plukker ut det mest relevante utdraget som vises i UI-et. Høyre kolonne viser unike filer (én rad per fil), mens venstre kolonne kan vise alle chunk-treff for å gi brukeren full kontekstoversikt.

</details>

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)

---

## Hurtigreferanse — viktigste HTTP-kall

| Operasjon | Metode | URL |
|---|---|---|
| Opprett/erstatt dokument | `PUT` | `/filsok/_doc/{id}` |
| Opprett med auto-ID | `POST` | `/filsok/_doc` |
| Hent dokument | `GET` | `/filsok/_doc/{id}` |
| Oppdater felt | `POST` | `/filsok/_update/{id}` |
| Slett dokument | `DELETE` | `/filsok/_doc/{id}` |
| Søk | `GET/POST` | `/filsok/_search` |
| Slett på query | `POST` | `/filsok/_delete_by_query` |
| Forklar score | `GET` | `/filsok/_explain/{id}` |
| Sjekk indeks-mapping | `GET` | `/filsok/_mapping` |
| Søk i chunks med highlighting | `GET/POST` | `/filsok/_search` (med `highlight` + `_source: fil_id`) |

[🏠 Til toppen](#elasticsearch-817--praktisk-oppslagsverk)
