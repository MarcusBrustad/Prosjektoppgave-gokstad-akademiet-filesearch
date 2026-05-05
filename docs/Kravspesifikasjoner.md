# Kravsspesifikasjon

**Prosjekt:**  Filsøk med Elastic search - Prosjekt oppgave
**Versjon:**  Prerelease 1.1
**Dato:**  09.03.2026
**Forfattere:**  *Benjamin Myhre Søiland* og *Marcus Hidle Brustad*

---

## 1. Innledning

### 1.1 Formål
<!-- Hva er hensikten med systemet? -->

Systemet skal gjøre det enkelt for brukere å enkelt kunne finne informasjon på tvers av flere dokumenter.
Det skal kun bruke selvvalgte filer / indexeringen til å besvare queries.

### 1.2 Avgrensninger
<!-- Hva er IKKE en del av systemet? -->

Systemet skal ikke være en AI agent. Den skal ikke bruke internett for å finne informasjon basert på spørringer.  
Den skal heller ikke være et fillagringssystem.

### 1.3 Definisjoner og forkortelser

| Begrep | Forklaring                   |
| ------ | ---------------------------- |
| ES     | Elastic Search               |
| WASM   | WebAssembly                  |
| DB     | Database                     |
| UI     | User Interface               |

---

## 2. Overordnede mål

### 2.1 Forretningsmål
<!-- Hvorfor bygger vi dette? Én til tre setninger. -->

Vi bygger dette for å skape et produkt som gir brukere en mulighet til å samle data de har på en ryddig måte, som også gir de muligheten til å enkelt søke gjennom informasjonen deres og finne ønsket info raskt, enkelt og effektivt.

### 2.2 Suksesskriterier
<!-- Når vet vi at systemet er vellykket? -->

Sukksess er når systemet indexerer på en god måte, og gir resultater som treffer riktig basert på søk og på en raskt måte.  

Indexeringen skal være riktig satt opp, og automatisk når man legger til en fil for indexering. Og det skal da automatisk bli inkludert i det "globale søket" som søkemotoren gjør.

### 2.3 Ønsket sluttprodukt
<!-- Alle features dere ønsker i en ideell verden -->

**Ønsket features på sluttprodukt:**

* Enkell indeksering av utvalgte mapper med filer.
* Støtte for stort sett alle filer som:
  * .txt
  * .md
  * .pdf
  * .docx
  * osv.
* Enkelt kunne søke via:
  * Enkelt søkeord
  * Flere søkeord
  * Hele søke queries
* Et intuitivt UI som gjør det enkelt å bruke
* At søket går fort og er effektivt.
* At hvem som helst skal kunne bruke det uten mye tidligere data-kunnskap
  
### 2.4 MVP
<!-- Absolutt minimum for at systemet er "ferdig" -->
* Riktig og automatisk indexering av .txt og .md filer.
* Kunne søke via:
  * Enkelt søkeord
  * Flere søkeord
* Et intuitivt UI som er enkelt å bruke
* Raskt og effektivt søk
* Enkelt å bruke av de fleste selv med lite forliggende kunnskap om data.

---

## 3. Funksjonelle krav

> Hva systemet skal gjøre.

|  ID   | Krav                                   | Prioritet (Høy/Medium/Lav) |
| :---: | :------------------------------------- | :------------------------: |
| F-01  | Indexere txt og md filer               |            Høy             |
| F-02  | Søke på tvers av filer via indexprofil |            Høy             |
| F-03  |                                        |                            |

---

## 4. Ikke-funksjonelle krav

> Hvordan systemet skal oppføre seg.

|  ID   | Krav                                                                  | Prioritet |
| :---: | :-------------------------------------------------------------------- | :-------: |
| NF-01 | Systemet skal gi søkeresultater uten merkbar forsinkelse for brukeren |    Høy    |
| NF-02 | UI skal være intuitivt og kunne brukes uten opplæring                 |    Høy    |
| NF-03 | Systemet skal håndtere filer med spesialtegn som (ÆØÅ)                |  Middels  |
| NF-04 | Feilmeldinger skal være forståelige for brukere uten teknisk bakgrunn |    Lav    |

---

## 5. Teknologistack

| Komponent | Teknologi                        |
| --------- | -------------------------------- |
| Frontend  | Blazor Web Assembly              |
| Søkemotor | Elastic search via API           |
| Hosting   | AWS, og bruke brustad.me domene? |

### Støttede filtyper

**Fase 1:**

* [x] .txt
* [x] .md
* [x] .pdf
* [x] .docx
* [x] .xlsx
* [x] .pptx
* [x] .odt

**Fase 2 (fremtidig):**

* [ ] .xaml

---

## 6. Åpne spørsmål

|  ID   | Spørsmål                                                         | Status |
| :---: | :--------------------------------------------------------------- | :----: |
| Q-01  | Skal søket matche på alt innhold eller bare metadata?            |  Åpen  |
| Q-02  | Skal brukeren kunne laste opp filer direkte på UI?               |  Åpen  |
| Q-03  | Hva skjer hvis en fil slettes? Blir den slettet fra Indexering?  |  Åpen  |
| Q-04  | Skal man kunne spisse ned søket til mapper eller globalt alltid? |  Åpen  |

---

## 7. Endringslogg

| Versjon | Dato       | Endring       | Forfatter   |
| ------- | ---------- | ------------- | ----------- |
| 0.1     | 09.03.2026 | Første utkast | Marcus      |
| 0.2     | 05.05.2026 | Andre utkast  | Benjamin    |
