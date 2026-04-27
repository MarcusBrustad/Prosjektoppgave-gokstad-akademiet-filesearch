using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FileSearch.Core.Database;

public class FilesearchDbContextFactory :IDesignTimeDbContextFactory<FilesearchDbContext>
{
    //TODO: Remove before hand in
    public FilesearchDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FilesearchDbContext>();
        var connectionString =
            "Server=localhost;Port=3306;Database=filesearch_db;User=BennyErPappa;Password=%bennyboi%;";
        
        optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
        return new FilesearchDbContext(optionsBuilder.Options);
    }
}