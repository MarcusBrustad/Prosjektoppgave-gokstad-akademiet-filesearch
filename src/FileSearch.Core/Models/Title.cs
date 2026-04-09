namespace FileSearch.Core.Models;

public record Title : IEntity
{
    public Guid  Id { get; init; }
    public string TitleName { get; init; } = string.Empty;
    public DateOnly DateCreated { get; init; }
    
    
    public Guid HashedContentId { get; init; }
    public HashedContent? HashedContent { get; set; }

    private Title(string titleName, Guid contentId)
    {
        Id = Guid.NewGuid();
        TitleName = titleName;
        DateCreated = DateOnly.FromDateTime(DateTime.Now);
        HashedContentId = contentId;
    }

    public static Title Create(string titleName, Guid contentId) 
        => new(titleName, contentId); 
}