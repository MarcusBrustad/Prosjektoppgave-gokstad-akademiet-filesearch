using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FileSearch.Core.Database;

public class FilesearchDbContextFactory : IDesignTimeDbContextFactory<FilesearchDbContext>
{
    public FilesearchDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("FILESEARCH_CONNECTION_STRING")
            ?? "Server=localhost;Port=3306;Database=filesearch_db;User=root;Password=YOUR_PASSWORD;";

        var optionsBuilder = new DbContextOptionsBuilder<FilesearchDbContext>();
        optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
        return new FilesearchDbContext(optionsBuilder.Options);
    }
}