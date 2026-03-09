# Kravsspesifikasjon

**Prosjekt:**  Filsøk med Elastic search - Prosjekt oppgave
**Versjon:**  Prerelease 1.1
**Dato:**  09.03.2026
**Forfattere:**  Benjamin Myhre Søiland og Marcus Hidle Brustad

---

## 1. Innledning

### 1.1 Formål
<!-- Beskriv hva dette dokumentet dekker og hvem det er ment for -->
Dette er prosjektkrav for vårt system "FileSearch med ElasticSearch". Dette er laget for vår "arbeidsgiver", dette er i dette tilfelle vår sensor/faglærer Yngve Magnussen. 

Her vil vi forklare hva som er forventet av vårt produkt når det er ferdig. 
Vi vil her fortelle:
* Hva produktet skal gjøre når det fungerer
* Hva ønsket optimale løsning er
* Hva som er ønsket opplevelse av produktet er.
* Hva som må være fungerende for at det skal være godkjent som oppgave.

Vi ønsker her å formidle hva som kan forventes når vi er ferdig og hvordan vi tenker at dette skal se ut underveis og til slutt når vi er ferdig. 


### 1.2 Prosjektbeskrivelse
<!-- Kort beskrivelse av systemet som skal utvikles -->

Vi skal utvikle en platform hvor man kan enkelt søke på "søkeord" 1+. Eller legge inn søkequeries (da setninger). Og basert på dette skal man få svar tilbake på relevant informasjon hentet fra filer. Vi ønsker også at man skal kunne gå inn på den spesifikke filen og finne hvor i filen denne informasjonen er funnet. 

Ønsket er at det skal værøe intuitivt og enkelt å bruke. Samt at det er en rask søk på informasjon fra filer. Da enten titler, eller innhold i filene. 


### 1.3 Definisjoner og forkortelser
<!-- F.eks: ES = Elasticsearch, WASM = WebAssembly -->

| Begrep | Forklaring                   |
| ------ | ---------------------------- |
| ES     | Elastic Search               |
| WASM   | WebAssembly                  |
| DB     | Database                     |
| S3     | Bucket (filplassering i aws) |


---

## 2. Overordnede mål

### 2.1 Forretningsmål
<!-- Hva skal systemet oppnå på et høyt nivå? -->

Systemet skal gjøre det enkelt for brukere å raskt finne relevant innhold på tvers av mange indekserte dokumenter, uten å måtte manuelt lete gjennom filer.

### 2.2 Suksesskriterier
<!-- Hva må være oppfylt for at prosjektet anses som vellykket? -->


### 2.3 Ønsket sluttprodukt
<!-- Alle features dere ønsker i en ideell verden – drømmeversjonen av systemet -->

### 2.4 MVP (Minimum Viable Product)
<!-- Det absolutte minimum som må være på plass for at systemet anses som "ferdig" og fungerende -->

---

## 3. Funksjonelle krav

> Funksjonelle krav beskriver **hva systemet skal gjøre**.

### 3.1 Søkefunksjonalitet

| ID   | Krav | Prioritet (Høy/Medium/Lav) | Status |
| ---- | ---- | -------------------------- | ------ |
| F-01 |      |                            |        |
| F-02 |      |                            |        |
| F-03 |      |                            |        |

### 3.2 Dokumenthåndtering

| ID   | Krav | Prioritet | Status |
| ---- | ---- | --------- | ------ |
| F-10 |      |           |        |
| F-11 |      |           |        |

### 3.3 Brukergrensesnitt

| ID   | Krav | Prioritet | Status |
| ---- | ---- | --------- | ------ |
| F-20 |      |           |        |
| F-21 |      |           |        |

### 3.4 Andre funksjonelle krav

| ID   | Krav | Prioritet | Status |
| ---- | ---- | --------- | ------ |
| F-30 |      |           |        |

---

## 4. Ikke-funksjonelle krav

> Ikke-funksjonelle krav beskriver **hvordan systemet skal oppføre seg**.

### 4.1 Ytelse

| ID    | Krav              | Måleverdi | Prioritet |
| ----- | ----------------- | --------- | --------- |
| NF-01 | Responstid på søk | < ___ ms  |           |
| NF-02 |                   |           |           |

### 4.2 Sikkerhet

| ID    | Krav | Prioritet |
| ----- | ---- | --------- |
| NF-10 |      |           |
| NF-11 |      |           |

### 4.3 Skalerbarhet

| ID    | Krav                                          | Prioritet |
| ----- | --------------------------------------------- | --------- |
| NF-20 | Maks antall dokumenter systemet skal håndtere |           |
| NF-21 |                                               |           |

### 4.4 Tilgjengelighet og driftstid

| ID    | Krav | Prioritet |
| ----- | ---- | --------- |
| NF-30 |      |           |

### 4.5 Brukervennlighet

| ID    | Krav | Prioritet |
| ----- | ---- | --------- |
| NF-40 |      |           |

---

## 5. Systemgrenser og avgrensninger

### 5.1 Hva systemet skal gjøre
<!-- List opp det som er innenfor scope -->
- 

### 5.2 Hva systemet IKKE skal gjøre
<!-- List opp det som er utenfor scope (ut-av-scope) -->
- 

---

## 6. Brukerhistorier

> Format: *Som en [brukertype] vil jeg [handling] slik at [verdi/mål]*

| ID   | Brukerhistorie | Akseptansekriterier |
| ---- | -------------- | ------------------- |
| U-01 |                |                     |
| U-02 |                |                     |
| U-03 |                |                     |

---

## 7. Tekniske krav og rammebetingelser

### 7.1 Teknologistack
<!-- Fyll inn det som er bestemt -->

| Komponent | Teknologi | Begrunnelse |
| --------- | --------- | ----------- |
| Frontend  |           |             |
| Backend   |           |             |
| Søkemotor |           |             |
| Storage   |           |             |
| Hosting   |           |             |

### 7.2 Integrasjoner
<!-- Hvilke systemer skal snakke med hverandre? -->
- 

### 7.3 Støttede filtyper

**Fase 1:**
- [ ] .txt
- [ ] .md

**Fase 2 (fremtidig):**
- [ ] .pdf
- [ ] .docx
- [ ] Andre: ___

---

## 8. Testbehov

### 8.1 Testtyper

| Testtype            | Ansvarlig | Verktøy/Metode |
| ------------------- | --------- | -------------- |
| Enhetstesting       |           |                |
| Integrasjonstesting |           |                |
| Ytelsestesting      |           |                |
| Brukertesting       |           |                |

### 8.2 Akseptansekriterier for søk
<!-- Konkrete målbare kriterier som må bestås -->
- 

---

## 9. Åpne spørsmål og avklaringspunkter

> Ting som ennå ikke er besluttet eller trenger videre diskusjon.

| ID   | Spørsmål | Ansvarlig | Frist | Status |
| ---- | -------- | --------- | ----- | ------ |
| Q-01 |          |           |       | Åpen   |
| Q-02 |          |           |       | Åpen   |

---

## 10. Endringslogg

| Versjon | Dato | Endring       | Forfatter |
| ------- | ---- | ------------- | --------- |
| 0.1     |      | Første utkast |           |
|         |      |               |           |