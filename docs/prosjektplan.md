# Prosjektplan

## Mål

Utvikle et prosjekt som bruker elasticsearch til å søke på indekserte dokumenter i et system.

Det skal kunne kjapt presentere mest relevante resultat basert på hva som blir søkt, også vise path til valgte resultat (dvs. hvis den ligger i subfolder til subfolder, skal navnene på disse kunne sjekkes).

## Målinger

Hvor effektivt søk fungerer skal kunne måles basert på hvor kjapt resultatet dukker opp, i tillegg til at den finner riktig/mest relevante resultat.

Dette tenkes å måle enten gjennom tester eller gjennom spørreundersøkelser fra brukere i løpet av spesifikke milepæler.

## Prosjektomfang

Systemet er tenkt som en Blazor WebAssembly applikasjon som frontendløsning, som knyttes opp mot elasticsearch som søkemotor via Docker-container, med AWS S3 som storage-løsning for dokumenter som skal indekseres.

Ingen mobilapplikasjon vil bli utviklet for dette prosjektet.

Siden det er knapt med tid så blir det fokus på å få et fungerende system som enkelt kan søke på tekstdokumenter, men med tid til overs er det planlagt og inkludere forskjellige filtyper, som PDF o.l.

## Tidsplan

**Oppstart:** 6/3/2026

Fordi vi kom igang litt sent og er litt usikre på kravspesifikasjoner og hvordan vi skal sette opp dem så har vi ikke en ferdigsatt tidsplan ennå, og ser an den enn så lenge og prøver å få begynt på den fasen så fort som mulig.

## Arbeidsoppgaver

**Prosjektleder + dokumentasjonsanvarlig:** Benjamin  
**Integrasjonsansvarlig + teknisk ansvarlig:** Marcus

**Benjamins oppgaver**
- Organisere møter, koordinere oppgaver, oversikt på tidsfrist
- Oversikt og gjennomføring av testplaner
- Dokumentasjon av kravspesifikasjon, systemdesign og testresultater

**Marcus oppgaver**
- Håndtere versjonskontroll
- Deployment 
- Sørge for at systemdesign og arkitektur følges

Vi skal stort sett jobbe på Gokstadakademiets lokale og holde god og åpen kommunikasjon gjennom løpet. 

Vi samkjører ved å bruke Github Projects, siden vi da har prosjektet tilgjengelig og kan sette opp både en tidsplan og kanban-board for hvem som skal ta for seg hvilke oppgaver, hva som må gjøres, hva som er gjort, osv. 

Vi kommuniserer ellers over Teams, privat for korte meldinger og mindre viktige beskjeder, og via privat teamskanal for prosjektrelatert informasjon, spesielt det som trengs å kunne refereres for veileder.

Siden veileder også er på Gokstads lokale, så tar vi oppfølging muntlig fortløpende, derfor har vi ikke en fastslått person til å ta opp ting med veileder, og tar heller å kommuniserer åpent der og.

## Ressurser

### Menneskelige Ressurser

- **Benjamin Myhre Søiland** - prosjektleder, dokumentasjonsanvarlig
- **Marcus Hidle Brustad** - integrasjonsansvarlig, teknisk ansvarlig

### Tekniske ressurser

- Rider
- Visual Studio Code 
- AWS
- Docker
- GitHub 

### Materielle ressurser

- Internett tilgang
- AWS free tier

### Budsjett og kostnadsestimering

Vi forholder oss til det vi har tilgjengelig gratis, og forventer ikke å møte på noen kostnader underveis.

Skulle det oppstå et problem med for eksempel AWS underveis, noe som er ussannsynlig siden de tilbyr et ganske kraftig antall kreditter å bruke innenfor free tier, så er det noe vi har mulighet til å dekke, noe vi setter av 500kr til, skulle det kunne skje.

## Endringshåndtering

Vi har mandagsmøter hvor vi tar opp hvordan vi ligger an, og hvis vi finner ut at vi trenger å endre noe for at det skal fungere, så har vi bestemt oss for at da tar vi ett steg tilbake for å refaktorisere og se hva vi trenger å endre for å få alt til å fungere.
