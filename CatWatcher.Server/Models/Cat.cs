using System.ComponentModel.DataAnnotations;

namespace CatWatcher.Server.Models;

/// <summary>
/// Represents a recognized cat with its identification data
/// </summary>
public class Cat
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    // Note: Embeddings are stored as JSON in the database
    public string? EmbeddingJson { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeen { get; set; }
    public int DetectionCount { get; set; } = 0;
}
