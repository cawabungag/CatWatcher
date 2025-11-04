using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CatWatcher.Device.Models;

namespace CatWatcher.Device.Services;

/// <summary>
/// Service for uploading event data to the CatWatcher server
/// </summary>
public class UploaderService
{
    private readonly ILogger<UploaderService> _logger;
    private readonly IOptions<DeviceConfig> _config;
    private readonly HttpClient _httpClient;

    public UploaderService(
        ILogger<UploaderService> logger,
        IOptions<DeviceConfig> config)
    {
        _logger = logger;
        _config = config;
        _httpClient = new HttpClient();
    }

    /// <summary>
    /// Uploads an event record to the server
    /// </summary>
    /// <param name="eventRecord">The event record to upload</param>
    public async Task UploadEventAsync(EventRecord eventRecord)
    {
        try
        {
            var serverUrl = _config.Value.ServerUrl;
            if (string.IsNullOrEmpty(serverUrl))
            {
                _logger.LogWarning("Server URL not configured. Skipping upload.");
                return;
            }

            using var content = CreateMultipartContent(eventRecord);
            var response = await _httpClient.PostAsync(serverUrl, content);

            if (response.IsSuccessStatusCode)
            {
                eventRecord.Uploaded = true;
                eventRecord.UploadedAt = DateTime.UtcNow;
                _logger.LogInformation("Event {Id} uploaded successfully", eventRecord.Id);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to upload event {Id}. Status: {Status}, Error: {Error}",
                    eventRecord.Id, response.StatusCode, errorContent);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading event {Id}", eventRecord.Id);
        }
    }

    private MultipartFormDataContent CreateMultipartContent(EventRecord eventRecord)
    {
        var content = new MultipartFormDataContent();

        // Add event metadata as JSON
        var eventData = new
        {
            eventRecord.Timestamp,
            eventRecord.HasCat,
            eventRecord.CatId,
            eventRecord.Confidence
        };

        var jsonContent = JsonSerializer.Serialize(eventData);
        content.Add(new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json"), "event");

        // Add image file if exists
        if (!string.IsNullOrEmpty(eventRecord.ImagePath) && File.Exists(eventRecord.ImagePath))
        {
            var imageStream = File.OpenRead(eventRecord.ImagePath);
            var imageContent = new StreamContent(imageStream);
            imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
            content.Add(imageContent, "image", Path.GetFileName(eventRecord.ImagePath));
        }

        // Add video file if exists
        if (!string.IsNullOrEmpty(eventRecord.VideoPath) && File.Exists(eventRecord.VideoPath))
        {
            var videoStream = File.OpenRead(eventRecord.VideoPath);
            var videoContent = new StreamContent(videoStream);
            videoContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("video/mp4");
            content.Add(videoContent, "video", Path.GetFileName(eventRecord.VideoPath));
        }

        return content;
    }
}
