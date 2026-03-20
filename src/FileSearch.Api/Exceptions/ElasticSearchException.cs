namespace FileSearch.Api.Exceptions;

public sealed class ElasticSearchException(string message) : Exception(message);