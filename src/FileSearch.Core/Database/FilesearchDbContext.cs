using FileSearch.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Database;

public class FilesearchDbContext(DbContextOptions<FilesearchDbContext> options) : DbContext(options)
{
    public DbSet<HashedContent> HashedContents { get; set; }
    public DbSet<IndexedPath> Titles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<HashedContent>()
            .ToTable("HashedContent")
            .HasMany(hc => hc.LinkedPaths)
            .WithOne(t => t.HashedContent)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<HashedContent>()
            .HasIndex(f => f.ContentHash)
            .IsUnique();
        
        modelBuilder.Entity<IndexedPath>()
            .ToTable("LinkedPaths");
    }
    
}