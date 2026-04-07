using Microsoft.OpenApi;

namespace FileSearch.Api.Models;

public record HighlightEntry
{
    public string FieldName { get; set; } 
    public List<string> Parts { get; set; }

    public static HighlightEntry Create(string fieldName, List<string> parts) =>
        new()
        {
            FieldName = fieldName,
            Parts = parts
        };
}