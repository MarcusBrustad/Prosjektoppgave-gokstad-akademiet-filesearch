namespace Filesearch.Domain.Models;

public record FileSearchResult
{
    public FileDocument Document { get; set; }
    public List<HighlightEntry> Highlights { get; set; }
    public double? Score { get; set; }

    private FileSearchResult(FileDocument document, List<HighlightEntry> highlights, double? score)
    {
        Document = document;
        Highlights = highlights;
        Score = score;
    }
    
    public static FileSearchResult Create(
        FileDocument document,  
        List<HighlightEntry> highlights, 
        double? score) 
            => new(document, highlights, score);
}