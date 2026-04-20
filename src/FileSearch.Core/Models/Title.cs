namespace FileSearch.Core.Models;

public record Title : IEntity
{
    public Guid  Id { get; init; }
    public string TitleName { get; init; }
    public DateOnly DateCreated { get; init; }
    
    
    public Guid HashedContentId { get; init; }
    public HashedContent? HashedContent { get; set; }
    
    private Title() { }

    private Title(string titleName, Guid hashedContentId)
    {
        Id = Guid.NewGuid();
        TitleName = titleName;
        DateCreated = DateOnly.FromDateTime(DateTime.Now);
        HashedContentId = hashedContentId;
    }

    public static Title Create(string titleName, Guid contentId) 
        => new(titleName, contentId); 
}