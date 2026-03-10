# Prosjekt

## Hva vi skal lage

> En filsøker med elastic search, start fokus på txt og .md filer (rene tekst filer.) Dette letter kravene.

## Ønsket funksjonalitet

* Skulle kunne enkelt åpne en side med et søkefelt for å søke; ord, tekst, lignende?
* Få resultat fra tekstfilen.
* Vise filen -> Kunne åpne filen?
  
### Hva trengs for txt search?

Vi trenger å indexere.
Vi trenger å sette opp mapping riktig så vi lettere kan søke
Sette opp queries riktig.

### Hosting

AWS
Domene? Jeg har brustad.me, kanskje man kunne brukt det med /FileSearch?

Eller bruke ip fra AWS på s3?

Fillagring med bucket.
Sette opp kobling for begge å jobbe med.

## Linker for dette temaet

[Mapping](https://www.elastic.co/docs/manage-data/data-store/mapping) -Mapping av og forstå feltene
[Full text queries](https://www.elastic.co/docs/reference/query-languages/query-dsl/full-text-queries) - queries med multi_match, match og query_strings
[Indexing](https://www.elastic.co/docs/manage-data/data-store/index-basics) - Indexing og hvordan strukturere

**Senere - se på `ingest-attachment`** [Ingest Attachment](https://www.elastic.co/docs/reference/enrich-processor/attachment)
