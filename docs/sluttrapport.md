# Filsøk med Elasticsearch

## Sammendrag

### Oppsummering

Prosjektet handler om å bruke Elasticsearch til å kjapt kunne gjøre full-text search gjennom filer i en valgt mappe.  
Systemet indekserer filene sånn at den kan hente ut tekstinnholdet til søk — både rene tekstfiler (.txt, .md) og binærformater som PDF, Word og Excel via Elasticsearch sitt ingest-attachment-plugin. Filene indekseres i en bakgrunnsprosess hvor den ser på om mappeinnholdet endrer seg, og indekserer innhold som ikke allerede er indeksert.  
Den er tilkoblet en nettklient via Blazor Webassembly hvor brukeren kan konfigurere indeksing (velge hvilken mappe, hvor ofte den skal sjekke, osv.) og søke på allerede indekserte filer.

### Problemstilling/målsetning

Målet til prosjektet har vært å lage en effektiv måte for brukere å søke gjennom innholdet i lokale filer for å kjapt finne det de er ute etter.

### Brukte teknologier og verktøy

- Rider (IDE)
- Visual Studio Code
- Docker (containerisering av Elasticsearch og applikasjon)
- .NET 10 / ASP.NET Core (backend API og worker)
- Blazor WebAssembly (frontend)
- Elasticsearch 8.17 (søkemotor)
- MySQL med Entity Framework Core / Pomelo (database for tilstandshåndtering)
- GitHub / GitHub Projects (versjonskontroll og oppgavestyring)

### Hovedutfordringer og hvordan de ble løst

#### Elasticsearch dokumentasjon

Den største utfordringen vi møtte på var Elasticsearch sin offisielle dokumentasjon. Ikke bare er den enorm, men er håpløst dårlig vedlikeholdt og leder deg som oftest **helt** på villspor.

Det er veldig vrient å finne det man trenger. Man skulle tro det var lettere siden vi bare skulle ha det aller mest basic av funksjoner fra dem, men de har gjort det helt latterlig vrient, delvis med vilje for å få folk til å betale for deres server-løsninger og lignende.

Siden den oppdateres ettersom de utvikler den videre, så legges det til mer dokumentasjon om nye måter å gjøre samme ting, men de forklarer ikke grunnprinsippene i den oppdaterte dokumentasjonen så du må lese deg opp på ting som ikke fungerer lenger for å skjønne hvordan det nye fungerer, og noen ganger så ligger ikke svare der i det hele tatt, men i et eller annet GitHub repository.

Til slutt måtte vi få AI til å hjelpe oss å sette opp en fokusert dokumentasjon med det som faktisk er relevant for vårt prosjekt som var kjapp og grei å referere til, sånn at vi i hovedsak kunne ignorere Elasticsearch sin egentlige dokumentasjon.

I tillegg, for å kunne kjøre det opp uten å ta med en prøveversjon av funksjoner vi ikke kom til å bruke uansett, måtte vi også spørre AI. Det finnes ikke noenting om det i noe av dokumentasjonen deres, bare det å finne den MED prøveversjon var en utfordring, siden det var en lenke på en spesifikk side av dokumentasjonen som sendte deg til en GitHub som bare forteller deg hvordan du kan kjøre det opp med deres prøveversjon med på kjøpet.  
Det var fullt mulig uten, men det var informasjon som AI hadde blitt trent med, det fantes ikke i dokumentasjonen, og den fant det ikke ved å søke gjennom nettet heller. Det var bare ren flaks at vi fant ut av det.

Etter det, så spurte vi AI først og måtte bare sørge for å være kritisk til informasjonen. Var det spesifikke ting vi var ute etter, var det mulig å søke på nøkkelord i dokumentasjonen deres, og hvis du var heldig fant du det du lette etter. Rent sjansespill, men fungerte iblant.

Selv om det var en del utfordringer, så fant vi til slutt informasjonen vi trengte for å løse problemene.

#### Andre utfordringer

Siden vi jobbet sammen på Gokstadakademiets lokale, falt dette med ukentlige oppdateringer så og si helt vekk, som var noe av grunnen til at vi tidligere skeiet ut fra den originale planen og begynte å ved et uhell legge over fokus på å bygge et filsystem med S3 bucket.

Hadde vi hatt ukentlige møter hvor vi går over status, hva som trengs å gjøres for å nå målet og så videre, kunne vi unngått å miste masse tid.

### Sluttresultat og forbedringer

Systemet ble levert som et fungerende MVP som kan indeksere og søke gjennom lokale filer. Bakgrunnsworkeren overvåker kontinuerlig en valgt mappe, oppdager endringer via `LastWriteTime` og SHA-256-hashing, og holder Elasticsearch-indeksen synkronisert. Frontenden gir en enkel opplevelse for både konfigurering av indeksering og søk med uthevede treff.

Mulige forbedringer fremover inkluderer brukerkontoer med prioritering av utvalgte mapper eller filtyper i søkeresultater, samt en mer avansert søkeopplevelse med fuzzy search og paginering.

## Innledning

### Hva prosjektet handler om

Prosjektet er en lokal filsøkemotor som bruker Elasticsearch til å gjøre hurtig full-text search gjennom filer i en valgt mappe på disk. Systemet indekserer filinnholdet automatisk i bakgrunnen og gjør det søkbart via en Blazor WebAssembly-klient.

### Hvilke behov/problemer prosjektet adresserer

Det er tidkrevende å manuelt lete gjennom mange filer for å finne et spesifikt stykke informasjon. Systemet løser dette ved å samle og indeksere innholdet i filene slik at brukeren raskt kan søke på tvers av alle dokumenter fra ett sentralt sted.

### Målsetningen med utviklingen

Målet var å lage en effektiv og brukervennlig søkemotor for lokale filer, der brukeren kan konfigurere hvilken mappe som skal indekseres, hvilke filtyper som inkluderes, og hvor ofte systemet skal sjekke etter endringer. Søket skal gi raske og relevante resultater med utdrag fra filinnholdet.

### Hvem som er målgruppen for løsningen

Alle som jobber med mange filer lokalt og trenger å søke raskt gjennom innholdet — uten teknisk bakgrunn eller behov for skylagring. Systemet er designet for å kunne brukes uten forhåndskunnskap om databaser eller søkemotorer.

## Arbeidsmetodikk og verktøy

### Bruk av utviklingsmetodikker som Agile eller Scrum

Vi brukte en lettversjon av Agile med ukentlige mandagsmøter for å ta opp status, hva som gjenstår, og om vi trengte å justere kurs. Det var det som var planen, men i praksis, siden vi alltid kommuniserte underveis mens vi jobbet på Gokstadakademiet, så følte vi ikke et behov for mandagsmøter, noe som gjorde at vi mistet fokus på hva planen var. GitHub Projects ble brukt som Kanban-board for å holde oversikt over oppgaver, hvem som jobber med hva, og hva som er ferdig. Siden vi jobbet på Gokstadakademiets lokale, var det også lett å ta uformell oppfølging fortløpende med veileder.

#### Hva vi ville gjort annerledes

I fremtiden ville vi nok hatt statusmøter selv om vi satt ved siden av hverandre og jobbet sammen mer eller mindre hver dag. Dette ville hjulpet oss tidligere å se at vi var litt på vei vekk fra hva som var den originale planen for prosjektet. Siden vi ikke hadde dette, ble det til at vi fyrte oppunder hverandre og fortsatte sammen ned feil vei på prosjektet.

### Versjonskontroll med Git (f.eks. GitHub, GitLab, eller Bitbucket)

Vi brukte GitHub med en feature-branch-strategi: alle endringer ble gjort på egne brancher og slått sammen via pull requests. GitHub Projects ga oss en tett kobling mellom issues, oppgaver og kode.

### Evt. Continuous Integration/Continuous Deployment (CI/CD) verktøy

Vi hadde ikke satt opp formell CI/CD i dette prosjektet. Bygg og testing ble gjort lokalt underveis.

### Testing og kodekvalitetssikring (f.eks. enhetstester, integrasjonstester)

Vi skrev enhetstester for alle kjerneklasser i `FileSearch.Tests`-prosjektet. Testene dekker alle services og repositories i `FileSearch.Core`: `FilesearchService`, `FileProcessingService`, `IndexingWorkerService`, `DeletionWorkerService`, `ReconciliationWorkerService`, og tilhørende repositories. Vi brukte xUnit som testrammeverk og Moq for mocking av avhengigheter.

Totalt ble det skrevet 79 tester fordelt slik:

| Klasse                        | Antall tester |
| ----------------------------- | ------------- |
| `FileProcessingService`       | 10            |
| `ReconciliationWorkerService` | 10            |
| `IndexingWorkerService`       | 8             |
| `DeleteFileService`           | 7             |
| `DeletionWorkerService`       | 5             |
| `FilesearchService`           | 5             |
| `IndexedPathRepository`       | 12            |
| `HashedContentRepository`     | 8             |
| `NotIndexedPathRepository`    | 8             |
| `IndexingOptionsRepository`   | 6             |

Testene dekker blant annet: nye filer, duplikater, endrede filer, re-indeksering med rollback, filslettelogikk, og reconciliation mellom database og Elasticsearch. Repositories ble testet med `Microsoft.EntityFrameworkCore.InMemory` for å simulere databaseoperasjoner uten en live MySQL-instans.
For integrasjonstesting valgte vi å prioritere manuell end-to-end testing fremfor automatiserte integrasjonstester.
Vi testet systemet ved å kjøre hele stacken lokalt, velge reelle mapper med forskjellige filtyper, og verifisere at indeksering, søk og slettedeteksjon fungerte som forventet. Vi vurderte at tiden det ville ta å sette opp automatiserte integrasjonstester mot en live Elasticsearch-instans ikke stod i forhold til verdien det ville gitt innenfor prosjektets tidsramme — særlig siden systemet lot seg verifisere raskt og konkret gjennom manuell testing.

Vi hadde en egen branch, `ChangesWhileTesting`, som ble brukt til å implementere endringer som ble gjort under testing slik at vi hadde en dedikert branch til hva vi fant ut gjennom testing at vi trengte å endre for at det skulle fungere som forventet.

Vi har ikke dokumentert resultatene fra testene underveis, som vi burde ha gjort, men har vært flinke på å bruke ChangesWhileTesting branchen for å implementere endringer basert på resultatene fra testene som nødvendig.

### Samarbeidsverktøy og kommunikasjonsplattformer brukt i prosjektet

- **Microsoft Teams** — korte meldinger og prosjektrelatert kommunikasjon i en privat kanal
- **GitHub Projects** — Kanban-board og issuesporing
- **Muntlig kommunikasjon** på Gokstadakademiets lokale for daglig oppfølging og veiledning

## Teknologistakk og implementasjon

### Programmeringsspråk og backend-rammeverk (f.eks. C#/.NET, Node.js, Python/Flask, Django, eller Java/Spring Boot)

Systemet er bygget i C# på .NET 10 og er delt opp i fire prosjekter:

- **`FileSearch.Api`** — ASP.NET Core REST API med to controllere: `ElasticSearchController` (søk) og `IndexingController` (konfigurasjon). Inkluderer `RequestLoggingMiddleware`og `GlobalExceptionHandler`.
- **`FileSearch.Core`** — Kjernebibliotek med alle services, repositories, modeller, database-kontekst og DI-oppsett.
- **`FileSearch.Worker`** — .NET Background Services: `IndexingWorker` (kjører indeksering på intervall), `DeletionWorker` (lytter på filsletteeventer via `FileSystemWatcher`), og `ReconciliationWorker` (holder databasen og Elasticsearch-indeksen i sync).
- **`FileSearch.Web`** — Blazor WebAssembly-frontend med to sider: søkeside og indekseringskonfigurasjonsside.

`FileProcessingService` implementerer en pipeline-basert flyt som håndterer nye filer, duplikater, endrede filer og re-indeksering med rollback ved feil.

`IndexingWorkerService` bruker en stack-basert traversering av mappestrukturen (ikke rekursjon) for å unngå stack overflow og håndtere `UnauthorizedAccessException` per mappe.

### Databasevalg og oppsett (SQL, NoSQL, ORM-bruk, migreringer)

Vi bruker **MySQL** som database for tilstandshåndtering, med **Entity Framework Core** og Pomelo-provideren som ORM. Databasen lagrer:

- `HashedContent` — SHA-256-hash av indeksert filinnhold, med kobling til tilhørende stier
- `IndexedPath` — fullstendig filsti, `LastWriteTime`, og koblings-ID til `HashedContent`
- `NotIndexedPath` — filer som feilet under indeksering, med årsak
- `IndexingOptionsEntity` — konfigurasjon (rotmappe, filtyper, intervall, rekursiv)

EF Core-migresjoner brukes for å sette opp databaseskjemaet.

### API-design og kommunikasjon (REST, GraphQL, WebSockets, gRPC)

API-et følger REST-prinsipper med to endepunkter:

| Metode | Path                  | Beskrivelse                     |
| ------ | --------------------- | ------------------------------- |
| `GET`  | `/api/file?query={q}` | Full-text søk via Elasticsearch |
| `POST` | `/api/indexing`       | Konfigurer og start indeksering |

Blazor WASM-frontenden kommuniserer med API-et via HTTP/JSON. Result-patternset brukes konsekvent for å håndtere forventede forretningsfeil (f.eks. ugyldig søk, duplikatfil) uten å kaste exceptions.

### Autentisering og autorisasjon (OAuth, JWT, API keys, rollebasert tilgang)

Vi endte opp med å ikke bruke noe autentisering, fordi vi så langt ikke har noe bruk for det enn så lenge. Vi har hatt en plan om å ha med brukere med innlogging, men så langt har vi ikk utviklet systemet rundt det, så det har ikke vært nødvendig med noe sånt. For å kunne lagre indeksingoppsettet sitt kunne det vært fint med en innlogging, men inntil videre har vi utviklet kjernen av systemet uten behov for sånt, og har egentlig tenkt at siden vi bygger et kjernesystem som det er mulig å ta i mer generell bruk, så blir det opp til hva enn man kobler dette søkesystemet til å ha egen autentisering.

### Infrastruktur og distribusjon (Docker, Kubernetes, serverless, cloud-plattformer som AWS, Azure, eller GCP)

Hele systemet kjøres lokalt i **Docker** via Docker Compose. Elasticsearch 8.17 kjøres i en egen container uten trial-lisens (ren open source-konfigurasjon). API-et, worker og frontenden kjøres som separate containere. Opprinnelig var AWS S3 planlagt som fillagringsløsning, men dette ble fjernet da prosjektet ble refaktorert til å være en lokal søkemotor fremfor et fillagringssystem.

## Resultater og evaluering

### Funksjonalitet og ytelse

Systemet leverer MVP-kravene:

- Automatisk og korrekt indeksering av `.txt`, `.md`, `.pdf`, `.docx`, `.xlsx`, `.pptx` og `.odt`-filer — binærformater håndteres via Elasticsearch sitt `ingest-attachment`-plugin (Apache Tika)
- Søk på enkeltord og fritekst med relevansrangering via Elasticsearch
- Uthevede utdrag fra filinnholdet i søkeresultatene (highlighting)
- Konfigurerbar indekseringsintervall, rotkatalog, støtte for undermapper og filtype-filtrering
- Deteksjon av filendringer via `LastWriteTime` (first-pass) og SHA-256-hashing (second-pass) for å unngå unødvendig re-indeksering
- Slettedeteksjon via `FileSystemWatcher` som umiddelbart fjerner slettede filer fra indeksen
- Reconciliation-service som synkroniserer databasen og Elasticsearch ved avvik

Søkeresponstid er rask takket være Elasticsearch sin innebygde indekseringsarkitektur. Indeksering av store mappehierarkier skjer asynkront i bakgrunnen og påvirker ikke søkeopplevelsen.

### Integrasjonstester og eventuelle feilrettinger

Vi fokuserte på **enhetstester** for alle services og repositories. Testene avdekket og hjalp oss å fikse flere feil underveis, blant annet:

- Feil i duplikatsjekk-logikken som kunne føre til at samme fil ble indeksert flere ganger
- Rollback-mekanismen som ikke alltid ble kalt korrekt ved ES-feil
- Logikk for re-indeksering der en fil deles mellom flere stier
- En feil i filtyping der extensjonen ble lagt til med dobbelt punktum (f.eks. `..txt`)

For integrasjonstesting valgte vi manuell end-to-end testing fremfor automatiserte integrasjonstester. Vi testet systemet ved å kjøre hele stacken lokalt, velge reelle mapper med forskjellige filtyper, og verifisere at indeksering, søk og slettedeteksjon fungerte som forventet. Vi så ikke verdien av å bruke tid på å sette opp automatiserte integrasjonstester når vi like gjerne kunne starte hele systemet og teste det direkte — det tok kortere tid og ga oss bedre oversikt over hvordan alt fungerte sammen i praksis.

Under manuell testing oppdaget vi at en PDF-fil lå i ES uten å være registrert i databasen. Vi er ikke helt sikre på hva som gikk galt — audit-loggen viste at filen ble indeksert og siden slettet, men dokumentet ble liggende i ES. Det kan ha skjedd fordi rollback-mekanismen feilet stille under indeksering, eller fordi noe i sletteprosessen ikke fungerte som forventet. Vi sjekket ikke tilstanden i ES før vi slettet filen, så vi kan ikke si sikkert hvor feilen oppsto.

Det vi vet er at `DeleteFileAsync` fant ingen rad i `IndexedPaths` å jobbe med, loopet over en tom liste, og returnerte `Result.Success()` — som om alt gikk bra. Filen ble logget som slettet, men lå fortsatt i ES. Dette er en liten bug som er enkel å fikse — `DeleteFileAsync` burde returnere tidlig uten å logge suksess når den ikke finner noen rader å slette.

`ReconciliationWorkerService` er ment å håndtere inkonsistenser som dette: den sammenligner alle dokumenter i ES mot `HashedContent` i databasen, og sletter dokumenter som finnes i ES men ikke i DB ved neste kjøring. Systemet retter altså seg selv over tid.

### Evaluering av backend-arkitekturen (f.eks. monolitt vs mikrotjenester)

Vi valgte en **modulær monolitt** delt i fire prosjekter: `Api`, `Core`, `Worker` og `Web`. `Core` inneholder all forretningslogikk og er uavhengig av de andre prosjektene, noe som gjør det lett å teste isolert og potensielt bytte ut implementasjoner.

`Worker`-prosjektet kjører som en bakgrunnsprosess adskilt fra API-et, noe som gjør at tung indeksering ikke blokkerer søkeforespørsler. Denne splittingen fungerte bra i praksis.

En svakhet er at databasen (MySQL) og Elasticsearch deles mellom `Api` og `Worker` uten noe meldingssystem imellom — en hendelsesdrevet arkitektur (f.eks. med MassTransit eller en channel) ville gitt bedre løskobling. `DeletionWorkerService` bruker allerede en `Channel<string>` internt som et steg i riktig retning.

### Erfaringer fra utviklingsprosessen og eventuelle forbedringsforslag

Den største lærdommen var viktigheten av å definere systemets kjernefunksjon tidlig. Vi brukte tid på å bygge S3-integrasjon og fillagringslogikk som vi siden måtte refaktorere bort da vi innså at prosjektet skulle være en søkemotor, ikke et fillagringssystem. Denne kursendringen krevde en større refaktorering midtveis (se `refaktorering-notater.md`), men gjorde arkitekturen vesentlig enklere og mer fokusert.

Forbedringsforslag:

- Integrasjonstester mot Elasticsearch for å verifisere queries og mapping
- Brukerkontoer med per-bruker indekskonfigurasjoner og boosting av egne filer
- Paginering av søkeresultater i frontend
- Fuzzy search for toleranse mot skrivefeil
- Refaktorisere til desktop applikasjon
- Legge til mulighet for konfigurering av typer søk
- Kunne søke på filer av en spesifikk filtype

## Konklusjon og videre arbeid

### En oppsummering av prosjektets suksesser og utfordringer

Prosjektet lyktes med å levere et fungerende filsøksystem som oppfyller alle MVP-kravene: automatisk indeksering, full-text søk med relevansrangering, uthevede søkeresultater, og en enkel konfigurerbar brukerflate. Den modulære arkitekturen med separate prosjekter for API, worker, frontend og kjernelogikk gir en ryddig kodebase som er enkel å utvide.

Den største utfordringen var Elasticsearch sin dokumentasjon — dårlig vedlikeholdt, villedende og fragmentert på tvers av versjoner. Det tok betydelig tid å sette opp ES korrekt uten trial-lisens, og vi måtte i stor grad støtte oss på AI-generert, fokusert dokumentasjon for de delene vi faktisk brukte.

En annen utfordring var at prosjektets omfang endret seg underveis: vi startet med en S3-basert filopplastningsarkitektur og måtte refaktorere til en lokal filsøkemotor. Dette kostet tid, men resulterte i et enklere og mer fokusert produkt.

### Anbefalinger for videre utvikling og forbedringer

- **Integrasjonstester mot Elasticsearch** — viktig for å verifisere at mapping, analyzers og queries gir forventede resultater
- **Paginering** — implementer `from`/`size`-paginering i søkeendepunktet og frontend
- **Fuzzy search** — legg til `fuzziness: "AUTO"` i søkekallet for toleranse mot skrivefeil (fase 2)
- **Brukerkontoer** — per-bruker indekskonfigurasjoner, favoritter og boosting av egne filer
- **Hendelsesdrevet sletting** — bruk en felles `Channel` eller meldingskø mellom API og worker for å lette på direktekoblingen mot databasen
- **Desktop applikasjon** — refaktorisere sånn at det blir mulig å få direkte tilgang til filsystemet, lett med Blazor MAUI
- **Search Options** — ha mulighet til å velge mellom nøyaktig og raskt søk, fuzzy search, ngram config
- **Extension søk** — mulighet til å søke blant filer av en spesifikk file extension

### Lærdommer og erfaringer som kan brukes i fremtidige backend-prosjekter

- **Definer systemets kjernefunksjon tidlig** og hold deg til den. Å bygge funksjoner utenfor kjernen (som S3-lagring) fører til unødvendig kompleksitet og refaktorering.
- **Lag fokusert intern dokumentasjon** for tredjepartsverktøy med dårlig ekstern dokumentasjon. Vi brukte AI til å generere et tilpasset oppslagsverk for Elasticsearch som vi faktisk kunne referere til, noe som sparte mye tid.
- **Result-pattern fremfor exceptions for forretningsfeil** gir renere feilhåndtering og tvinger deg til å tenke gjennom alle feilscenarier i service-laget.
- **Stack-basert traversering fremfor rekursjon** for mappegjennomgang er tryggere og mer robust — ingen risiko for stack overflow og enkel håndtering av `UnauthorizedAccessException` per mappe.
- **To-stegs endringsdeteksjon** (`LastWriteTime` → hash) er et effektivt mønster for å minimere unødvendig fillesing i bakgrunnsprosesser.
- **Rollback-mekanismer er nødvendige** når du skriver til to datakilder (database + Elasticsearch) uten transaksjonsstøtte. Uten rollback kan du ende opp med inkonsistent tilstand som er vanskelig å rette opp.
