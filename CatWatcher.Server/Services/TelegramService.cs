using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using CatWatcher.Server.Models;

namespace CatWatcher.Server.Services;

/// <summary>
/// Service for sending notifications via Telegram Bot API
/// </summary>
public class TelegramService
{
    private readonly ILogger<TelegramService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    private string? _botToken;
    private string? _chatId;

    public TelegramService(
        ILogger<TelegramService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = new HttpClient();

        _botToken = _configuration["Telegram:BotToken"];
        _chatId = _configuration["Telegram:ChatId"];
    }

    /// <summary>
    /// Sends a notification when a cat is detected
    /// </summary>
    public async Task SendCatDetectedNotificationAsync(EventRecord eventRecord, string? imageUrl = null)
    {
        if (string.IsNullOrEmpty(_botToken) || string.IsNullOrEmpty(_chatId))
        {
            _logger.LogWarning("Telegram Bot Token or Chat ID not configured. Skipping notification.");
            return;
        }

        try
        {
            var message = BuildCatDetectionMessage(eventRecord);

            // Send text message
            await SendMessageAsync(message);

            // Send photo if available
            if (!string.IsNullOrEmpty(imageUrl))
            {
                await SendPhotoAsync(imageUrl, "Cat detected!");
            }

            _logger.LogInformation("Telegram notification sent for event {Id}", eventRecord.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending Telegram notification for event {Id}", eventRecord.Id);
        }
    }

    /// <summary>
    /// Sends a notification for any motion event
    /// </summary>
    public async Task SendMotionDetectedNotificationAsync(EventRecord eventRecord, string? imageUrl = null)
    {
        if (string.IsNullOrEmpty(_botToken) || string.IsNullOrEmpty(_chatId))
        {
            _logger.LogWarning("Telegram Bot Token or Chat ID not configured. Skipping notification.");
            return;
        }

        try
        {
            var message = BuildMotionDetectionMessage(eventRecord);
            await SendMessageAsync(message);

            // Send photo if available
            if (!string.IsNullOrEmpty(imageUrl))
            {
                await SendPhotoAsync(imageUrl, "Motion detected!");
            }

            _logger.LogInformation("Telegram notification sent for motion event {Id}", eventRecord.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending Telegram notification for motion event {Id}", eventRecord.Id);
        }
    }

    private async Task SendMessageAsync(string message)
    {
        var url = $"https://api.telegram.org/bot{_botToken}/sendMessage";

        var payload = new
        {
            chat_id = _chatId,
            text = message,
            parse_mode = "Markdown"
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, content);
        response.EnsureSuccessStatusCode();
    }

    private async Task SendPhotoAsync(string photoUrl, string caption)
    {
        var url = $"https://api.telegram.org/bot{_botToken}/sendPhoto";

        var payload = new
        {
            chat_id = _chatId,
            photo = photoUrl,
            caption = caption
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, content);
        response.EnsureSuccessStatusCode();
    }

    private string BuildCatDetectionMessage(EventRecord eventRecord)
    {
        var sb = new StringBuilder();
        sb.AppendLine("🐱 *Cat Detected!*");
        sb.AppendLine();
        sb.AppendLine($"📅 Time: {eventRecord.Timestamp:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"🎯 Confidence: {eventRecord.Confidence:P1}");

        if (eventRecord.Cat != null)
        {
            sb.AppendLine($"😺 Recognized: {eventRecord.Cat.Name}");
            sb.AppendLine($"📊 Detection Count: {eventRecord.Cat.DetectionCount + 1}");
        }
        else
        {
            sb.AppendLine("😺 Unknown cat detected");
        }

        if (!string.IsNullOrEmpty(eventRecord.ImagePath))
        {
            sb.AppendLine("📸 Image captured");
        }

        return sb.ToString();
    }

    private string BuildMotionDetectionMessage(EventRecord eventRecord)
    {
        var sb = new StringBuilder();
        sb.AppendLine("📹 *Motion Detected!*");
        sb.AppendLine();
        sb.AppendLine($"📅 Time: {eventRecord.Timestamp:yyyy-MM-dd HH:mm:ss}");

        if (eventRecord.HasCat)
        {
            sb.AppendLine("🐱 Cat presence detected");
            if (eventRecord.Cat != null)
            {
                sb.AppendLine($"😺 Recognized: {eventRecord.Cat.Name}");
            }
        }
        else
        {
            sb.AppendLine("❓ Unknown motion (no cat detected)");
        }

        if (!string.IsNullOrEmpty(eventRecord.ImagePath))
        {
            sb.AppendLine("📸 Image captured");
        }

        return sb.ToString();
    }
}
