# Tanker om valg

En tanke fra Benjamin. Den er fin for utvidelse, men kan kanskje flyte litt for nå. Kanskje egentlig kunne velge i starten om man vil at nye filer med samme innhold men forskjellige titler er duplikat eller om det blir en egen indeks.

Hva skjer hvis man laster opp en fil med samme innhold men forskjellige filnavn?
Mine første tanker er umiddelbart at det er ikke vits å lagre innholdet en gang til. Men tenkte kanskje at man kan komme forbi dette ved at databasen kanskje har en tabell som er

```mermaid
erDiagram
    HashedContent {
        int ID PK
        string Content
    }

    Title {
        int ID PK
        string Title
        int HashedContentID FK
    }

    HashedContent ||--o{ Title : "has"
```

Si programmet brukes av flere og noen vet de lastet opp en fil med filnavn "X". Så burde de kunne søke på det, men det er ikke vits å lagre hele delen i en ny index, så jeg tenkte kanskje at vi kunne lage som over en form for 1 to many lagring i databasen. Også kan kanskje mappingen være noe som:

```json
"mappings": {
  "properties": {
    "title": { "type": list}  // her kunnet den kanskje hetet titles
  }
}
```

Vet ikke hvordan dette ville funket. Men kanskje gjort en form for dette ville gjort at man kan fortsatt søke hvis man vet filnavnet, men man lagrer ikke content igjen.
Syntes det så ut som at man da kanskje kunne oppdatert i databasen men også i listen på title / titles hva som er med i søk på den indexen?
