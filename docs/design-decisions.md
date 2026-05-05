# Design Decisions

- Splitt IndexService og SearchSerice i to, formålene er annerledes pluss sånn blir det mer clean
- Bruker S3 fra start, trengs som en del av MVP, og vet ikke om vi får tid til å refaktorere
- Kjører indexing og mapping setup i kode istedenfor json setup (hvordan ES mottar det)
- Når en ny fil blir lastet opp, går flyten sånn:
    - den først kjøres opp mot databasen
    - sjekkes om hashverdi eksisterer.
        - hvis ja: skal ikke laste opp til S3, men sjekkes opp mot metadata som tittel, hvis tittel skal tittel lagres i index
        - hvis nei: laste opp til S3 og hashen indexeres
- Refaktorisere ES-REPO service til å ikke bruke result pattern, heller håndtere det i service-laget
- Sett opp brukere hvor man kan se egne filer, favoritter, organisere mapper/grupperinger
- Sette opp boosting på egne filer, kanskje en checkbox for om man vil prioritere egne filer eller ikke
- Lage en "worker" dll som skal gjøre arbeidet og være hjernen bak maskinen, der legges
- Refaktorisere hele systemet til å ha fokus på å være en søkemotor igjen, ikke et fillagringsystem.
    - Fjerne S3-logikk
    - Legge til FilePath istedenfor tittel, endre logikk til å matche
    - Re-indekserings-logikk
    - Two-step sjekk før hashing for å unngå å lese mer enn nødvendig
- Under søk, hvis hele ordet finnes i et dokument, marker dette ordet der det dukker opp i highlighten

## Nice to haves

- Legge S3, database og annet som ikke er direkte med på selve kjernen som .dll sånn at de lett kan byttes ut i konfigurasjon
- Refaktorisere til en desktop applikasjon gjennom Blazor MAUI
- Kunne søke på spesifikk filtype, eller sette preferanse for filtype sånn at den prioriteres