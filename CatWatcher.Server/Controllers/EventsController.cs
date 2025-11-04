using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using CatWatcher.Server.Data;
using CatWatcher.Server.Models;
using CatWatcher.Server.Services;

namespace CatWatcher.Server.Controllers;

/// <summary>
/// Controller for handling event uploads and management
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly CatWatcherDbContext _context;
    private readonly TelegramService _telegramService;
    private readonly StorageService _storageService;
    private readonly ILogger<EventsController> _logger;

    public EventsController(
        CatWatcherDbContext context,
        TelegramService telegramService,
        StorageService storageService,
        ILogger<EventsController> logger)
    {
        _context = context;
        _telegramService = telegramService;
        _storageService = storageService;
        _logger = logger;
    }

    /// <summary>
    /// Uploads an event from a CatWatcher device
    /// </summary>
    /// <returns>Success response</returns>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadEvent()
    {
        try
        {
            var form = await Request.ReadFormAsync();

            // Parse event data from form
            var eventDataJson = form["event"].FirstOrDefault();
            if (string.IsNullOrEmpty(eventDataJson))
            {
                return BadRequest("Event data is required");
            }

            var eventData = JsonSerializer.Deserialize<EventUploadData>(eventDataJson);
            if (eventData == null)
            {
                return BadRequest("Invalid event data format");
            }

            // Create event record
            var eventRecord = new EventRecord
            {
                Timestamp = eventData.Timestamp,
                HasCat = eventData.HasCat,
                CatId = eventData.CatId,
                Confidence = eventData.Confidence
            };

            // Handle image upload
            var imageFile = form.Files.GetFile("image");
            if (imageFile != null)
            {
                eventRecord.ImagePath = await _storageService.SaveImageAsync(imageFile);
            }

            // Handle video upload
            var videoFile = form.Files.GetFile("video");
            if (videoFile != null)
            {
                eventRecord.VideoPath = await _storageService.SaveVideoAsync(videoFile);
            }

            // Load associated cat if specified
            if (eventRecord.CatId.HasValue)
            {
                eventRecord.Cat = await _context.Cats.FindAsync(eventRecord.CatId.Value);
                if (eventRecord.Cat != null)
                {
                    // Update cat statistics
                    eventRecord.Cat.LastSeen = eventRecord.Timestamp;
                    eventRecord.Cat.DetectionCount++;
                }
            }

            // Save to database
            _context.Events.Add(eventRecord);
            await _context.SaveChangesAsync();

            // Send Telegram notification
            var imageUrl = eventRecord.ImagePath != null
                ? $"{Request.Scheme}://{Request.Host}{eventRecord.ImagePath}"
                : null;

            if (eventRecord.HasCat)
            {
                await _telegramService.SendCatDetectedNotificationAsync(eventRecord, imageUrl);
            }
            else
            {
                await _telegramService.SendMotionDetectedNotificationAsync(eventRecord, imageUrl);
            }

            _logger.LogInformation("Event uploaded successfully. ID: {Id}, HasCat: {HasCat}",
                eventRecord.Id, eventRecord.HasCat);

            return Ok(new
            {
                eventId = eventRecord.Id,
                message = "Event uploaded successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading event");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Gets all events with optional filtering
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetEvents(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] bool? hasCat,
        [FromQuery] int? catId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.Events
            .Include(e => e.Cat)
            .AsQueryable();

        // Apply filters
        if (from.HasValue)
            query = query.Where(e => e.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(e => e.Timestamp <= to.Value);

        if (hasCat.HasValue)
            query = query.Where(e => e.HasCat == hasCat.Value);

        if (catId.HasValue)
            query = query.Where(e => e.CatId == catId.Value);

        // Get total count
        var totalCount = await query.CountAsync();

        // Apply pagination
        var events = await query
            .OrderByDescending(e => e.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new
        {
            events,
            pagination = new
            {
                page,
                pageSize,
                totalCount,
                totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            }
        });
    }

    /// <summary>
    /// Gets a specific event by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetEvent(int id)
    {
        var eventRecord = await _context.Events
            .Include(e => e.Cat)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (eventRecord == null)
        {
            return NotFound();
        }

        return Ok(eventRecord);
    }

    /// <summary>
    /// Deletes an event and its associated media files
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var eventRecord = await _context.Events.FindAsync(id);
        if (eventRecord == null)
        {
            return NotFound();
        }

        // Delete associated media files
        if (!string.IsNullOrEmpty(eventRecord.ImagePath))
        {
            _storageService.DeleteMediaFile(eventRecord.ImagePath);
        }

        if (!string.IsNullOrEmpty(eventRecord.VideoPath))
        {
            _storageService.DeleteMediaFile(eventRecord.VideoPath);
        }

        // Remove from database
        _context.Events.Remove(eventRecord);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Event deleted: {Id}", id);
        return NoContent();
    }
}

/// <summary>
/// Data structure for event uploads from devices
/// </summary>
public class EventUploadData
{
    public DateTime Timestamp { get; set; }
    public bool HasCat { get; set; }
    public int? CatId { get; set; }
    public float? Confidence { get; set; }
}
