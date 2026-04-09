namespace FileSearch.Core.Models;

public record FileSearchResult
{
    public FileDocument Document { get; set; }
    public List<HighlightEntry> Highlights { get; set; }
    public double? Score { get; set; }
    
    public static FileSearchResult Create(
        FileDocument document,  
        List<HighlightEntry> highlights, 
        double? score) => 
    new()
    {
        Document = document,
        Highlights = highlights,
        Score = score
    };
}