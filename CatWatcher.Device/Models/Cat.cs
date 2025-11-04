namespace CatWatcher.Device.Models;

/// <summary>
/// Represents a recognized cat with its identification data
/// </summary>
public class Cat
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public float[]? Embedding { get; set; } // Face embedding for recognition
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeen { get; set; }
    public int DetectionCount { get; set; } = 0;
}
