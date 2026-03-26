using System.ComponentModel.DataAnnotations.Schema;

namespace FileSearch.Api.Models;

public record Title
{
    public Guid  Id { get; init; }
    public string TitleName { get; init; } = string.Empty;
    public string Author  { get; init; } = string.Empty;
    public DateOnly DateCreated { get; init; }
    
    
    public Guid HashedContentId { get; init; }
    public HashedContent? HashedContent { get; set; } = null;
}