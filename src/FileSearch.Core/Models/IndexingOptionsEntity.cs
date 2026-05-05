using FileSearch.Core.Configuration;

namespace FileSearch.Core.Models;

public class IndexingOptionsEntity : IEntity
{
	public Guid Id { get; set; }
	public string RootDirectory { get; set; } = string.Empty;
	public bool IncludeSubDirectories { get; set; } = true;
	public int IndexInterval { get; set; } = 30;
	public string TargetExtensions { get; set; } = ".txt,.md,.pdf,.docx,.xlsx,.pptx,.odt";
	
	private IndexingOptionsEntity () { }

	private IndexingOptionsEntity(string rootDirectory,
		bool includeSubDirectories, int indexInterval, string targetExtensions)
	{
		Id = Guid.NewGuid();
		RootDirectory = rootDirectory;
		IncludeSubDirectories = includeSubDirectories;
		IndexInterval = indexInterval;
		TargetExtensions = targetExtensions;
	}

	public static IndexingOptionsEntity FromOptions(IndexingOptions options) =>
		new(
			options.RootDirectory,
			options.IncludeSubDirectories,
			options.IndexInterval,
			string.Join(',', options.TargetExtensions)
		);

	public void Update(IndexingOptions options)
	{
		RootDirectory = options.RootDirectory;
		IncludeSubDirectories = options.IncludeSubDirectories;
		IndexInterval = options.IndexInterval;
		TargetExtensions = string.Join(',', options.TargetExtensions);
	}
}
