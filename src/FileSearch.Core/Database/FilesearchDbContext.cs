using FileSearch.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Database;

public class FilesearchDbContext(DbContextOptions<FilesearchDbContext> options) : DbContext(options)
{
    public DbSet<HashedContent> HashedContents { get; set; }
    public DbSet<IndexedPath> IndexedPaths { get; set; }
    public DbSet<NotIndexedPath> NotIndexedPaths { get; set; }
    public DbSet<IndexingOptionsEntity> IndexingOptions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // -- IndexingOptions --
        modelBuilder.Entity<IndexingOptionsEntity>()
            .ToTable("IndexingOptions");
        
        // -- HashedContent --
        modelBuilder.Entity<HashedContent>()
            .ToTable("HashedContent")
            .HasMany(hc => hc.LinkedPaths)
            .WithOne(t => t.HashedContent)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<HashedContent>()
            .HasIndex(f => f.ContentHash)
            .IsUnique();
        
        // -- IndexedPaths --
        modelBuilder.Entity<IndexedPath>()
            .ToTable("IndexedPaths");
        modelBuilder.Entity<IndexedPath>()
            .HasIndex(f => f.FilePath)
            .IsUnique();
        
        // -- NotIndexedPaths -- 
        modelBuilder.Entity<NotIndexedPath>()
            .ToTable("NotIndexedPaths");
        modelBuilder.Entity<NotIndexedPath>()
            .HasIndex(f => f.FilePath)
            .IsUnique();
        
    }
    
}