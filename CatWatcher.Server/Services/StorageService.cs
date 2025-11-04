using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Threading.Tasks;
using CatWatcher.Server.Models;

namespace CatWatcher.Server.Services;

/// <summary>
/// Service for handling file storage operations
/// </summary>
public class StorageService
{
    private readonly ILogger<StorageService> _logger;
    private readonly string _mediaDirectory = "wwwroot/media";

    public StorageService(ILogger<StorageService> logger)
    {
        _logger = logger;
        EnsureMediaDirectoryExists();
    }

    /// <summary>
    /// Saves an uploaded image file and returns the relative path
    /// </summary>
    public async Task<string> SaveImageAsync(IFormFile imageFile)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
        var filename = $"image_{timestamp}_{Path.GetFileName(imageFile.FileName)}";
        var filepath = Path.Combine(_mediaDirectory, filename);

        Directory.CreateDirectory(_mediaDirectory);

        using (var stream = new FileStream(filepath, FileMode.Create))
        {
            await imageFile.CopyToAsync(stream);
        }

        var relativePath = $"/media/{filename}";
        _logger.LogInformation("Image saved: {Path}", relativePath);

        return relativePath;
    }

    /// <summary>
    /// Saves an uploaded video file and returns the relative path
    /// </summary>
    public async Task<string> SaveVideoAsync(IFormFile videoFile)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
        var filename = $"video_{timestamp}_{Path.GetFileName(videoFile.FileName)}";
        var filepath = Path.Combine(_mediaDirectory, filename);

        Directory.CreateDirectory(_mediaDirectory);

        using (var stream = new FileStream(filepath, FileMode.Create))
        {
            await videoFile.CopyToAsync(stream);
        }

        var relativePath = $"/media/{filename}";
        _logger.LogInformation("Video saved: {Path}", relativePath);

        return relativePath;
    }

    /// <summary>
    /// Deletes a media file
    /// </summary>
    public void DeleteMediaFile(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return;

        // Convert relative path to absolute path
        var filename = Path.GetFileName(relativePath);
        var filepath = Path.Combine(_mediaDirectory, filename);

        if (File.Exists(filepath))
        {
            File.Delete(filepath);
            _logger.LogInformation("Media file deleted: {Path}", filepath);
        }
    }

    /// <summary>
    /// Gets the full path for a media file
    /// </summary>
    public string GetFullPath(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return string.Empty;

        var filename = Path.GetFileName(relativePath);
        return Path.Combine(_mediaDirectory, filename);
    }

    /// <summary>
    /// Checks if a media file exists
    /// </summary>
    public bool MediaFileExists(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return false;

        var fullPath = GetFullPath(relativePath);
        return File.Exists(fullPath);
    }

    /// <summary>
    /// Gets all media files in the media directory
    /// </summary>
    public IEnumerable<string> GetAllMediaFiles()
    {
        if (!Directory.Exists(_mediaDirectory))
        {
            return Enumerable.Empty<string>();
        }

        return Directory.GetFiles(_mediaDirectory)
            .Select(path => $"/media/{Path.GetFileName(path)}");
    }

    /// <summary>
    /// Cleans up old media files (older than specified days)
    /// </summary>
    public void CleanupOldFiles(int daysToKeep = 30)
    {
        if (!Directory.Exists(_mediaDirectory)) return;

        var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
        var filesToDelete = Directory.GetFiles(_mediaDirectory)
            .Where(file => File.GetCreationTimeUtc(file) < cutoffDate)
            .ToList();

        foreach (var file in filesToDelete)
        {
            try
            {
                File.Delete(file);
                _logger.LogInformation("Cleaned up old media file: {File}", Path.GetFileName(file));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting old media file: {File}", Path.GetFileName(file));
            }
        }

        if (filesToDelete.Any())
        {
            _logger.LogInformation("Cleaned up {Count} old media files", filesToDelete.Count);
        }
    }

    private void EnsureMediaDirectoryExists()
    {
        Directory.CreateDirectory(_mediaDirectory);
    }
}
