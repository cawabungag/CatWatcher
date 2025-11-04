using Microsoft.EntityFrameworkCore;
using CatWatcher.Server.Models;

namespace CatWatcher.Server.Data;

/// <summary>
/// Database context for CatWatcher server
/// </summary>
public class CatWatcherDbContext : DbContext
{
    public CatWatcherDbContext(DbContextOptions<CatWatcherDbContext> options)
        : base(options)
    {
    }

    public DbSet<Cat> Cats { get; set; } = null!;
    public DbSet<EventRecord> Events { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Cat entity
        modelBuilder.Entity<Cat>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.DetectionCount).IsRequired();
        });

        // Configure EventRecord entity
        modelBuilder.Entity<EventRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Timestamp).IsRequired();
            entity.Property(e => e.ImagePath).HasMaxLength(500);
            entity.Property(e => e.VideoPath).HasMaxLength(500);
            entity.Property(e => e.HasCat).IsRequired();

            // Foreign key relationship
            entity.HasOne(e => e.Cat)
                  .WithMany()
                  .HasForeignKey(e => e.CatId)
                  .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
