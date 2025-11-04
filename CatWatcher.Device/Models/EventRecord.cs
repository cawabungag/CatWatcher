namespace CatWatcher.Device.Models;

/// <summary>
/// Represents a motion detection event with captured media
/// </summary>
public class EventRecord
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? ImagePath { get; set; }
    public string? VideoPath { get; set; }
    public bool HasCat { get; set; } = false;
    public int? CatId { get; set; }
    public float? Confidence { get; set; }
    public bool Uploaded { get; set; } = false;
    public DateTime? UploadedAt { get; set; }
}
