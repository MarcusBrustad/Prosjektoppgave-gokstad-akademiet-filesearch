using FileSearch.Api.DataBase;
using FileSearch.Api.Repository;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Models;

public record HashedContent : IEntity
{
    public Guid Id { get; init; }
    public string ContentHash { get; init; } =  string.Empty;
    public string BucketPath { get; init; } = string.Empty;
    
    public ICollection<Title> Titles { get; init; } = new HashSet<Title>();
}