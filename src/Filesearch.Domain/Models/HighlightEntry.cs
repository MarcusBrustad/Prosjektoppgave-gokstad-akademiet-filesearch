namespace Filesearch.Domain.Models;

public record HighlightEntry
{
    public string FieldName { get; set; } 
    public List<string> Parts { get; set; }

    private HighlightEntry(string fieldName, List<string> parts)
    {
        FieldName = fieldName;
        Parts = parts;
    }

    public static HighlightEntry Create(string fieldName, List<string> parts) 
        => new(fieldName, parts);
}