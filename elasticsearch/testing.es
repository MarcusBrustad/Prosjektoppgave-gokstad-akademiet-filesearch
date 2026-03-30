# Welcome to the Dev Tools Console!
#
# You can use Console to explore the Elasticsearch API. See the Elasticsearch API reference to learn more:
# https://www.elastic.co/guide/en/elasticsearch/reference/current/rest-apis.html
#
# Here are a few examples to get you started.


# Create an index
PUT /my-index


# Add a document to my-index
POST /my-index/_doc
{
    "id": "park_rocky-mountain",
    "title": "Rocky Mountain",
    "description": "Bisected north to south by the Continental Divide, this portion of the Rockies has ecosystems varying from over 150 riparian lakes to montane and subalpine forests to treeless alpine tundra."
}


# Perform a search in my-index
GET /my-index/_search?q="rocky mountain"

GET _cluster/health

GET _cat/indices?v

GET filer/_search

GET filer/_search
{
  "query": {
    "match": {
      "innhold": "Docker"
    }
  }
}


GET filer/_search
{
    "query": {
        "match": {
            "innhold": "installasjon"
        }
    }
}

GET filer/_analyze
{
  "field": "innhold",
  "text": "Installasjonsinstruksjoner for applikasjonen"
}

GET filer/_mapping

GET filsok/_mapping

POST _analyze
{
  "tokenizer": {
    "type": "ngram",
    "min_gram": 2,
    "max_gram": 4
  },
  "text": "installasjon"
}



PUT filsok
{
  "settings": {
    "analysis": {
        "analyzer": {
            "ngram_analyzer": {
                "type": "custom",
                "tokenizer": "content_tokenizer",
                "filter": ["lowercase"]
            },
            "tittel_analyzer": {
                "type": "custom",
                "tokenizer": "tittel_tokenizer",
                "filter": ["lowercase"]
            }
        },
        "tokenizer" : {
            "content_tokenizer": {
                "type": "ngram",
                "min_gram": 3,
                "max_gram": 3
            },
            "tittel_tokenizer": {
                "type": "ngram",
                "min_gram": 3,
                "max_gram": 4
            }
        }
    }
},
"mappings": {
    "properties": {
        "titles": { 
            "type": "text",
            "analyzer": "tittel_analyzer"
        },
        "innhold": {
            "type": "text",
            "analyzer": "ngram_analyzer"
        },
        "content_hash": { "type": "keyword"},
        "lastet_opp": { "type": "date"}
    }
}
}

GET filsok/_analyze
{
  "analyzer": "ngram_analyzer",
  "text": "installasjonsinstruksjoner"
}
GET filsok/_analyze
{
  "analyzer": "tittel_analyzer",
  "text": "Installasjonsinstruksjoner"
}