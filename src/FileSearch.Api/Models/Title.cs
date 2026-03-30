using System.ComponentModel.DataAnnotations.Schema;
using FileSearch.Api.DataBase;
using FileSearch.Api.Repository;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Models;

public record Title : IEntity
{
    public Guid  Id { get; init; }
    public string TitleName { get; init; } = string.Empty;
    public string Author  { get; init; } = string.Empty;
    public DateOnly DateCreated { get; init; }
    
    
    public Guid HashedContentId { get; init; }
    public HashedContent? HashedContent { get; set; } = null;
}