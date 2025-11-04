using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using CatWatcher.Server.Data;
using CatWatcher.Server.Models;

namespace CatWatcher.Server.Controllers;

/// <summary>
/// Controller for managing cat information and recognition
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CatsController : ControllerBase
{
    private readonly CatWatcherDbContext _context;
    private readonly ILogger<CatsController> _logger;

    public CatsController(CatWatcherDbContext context, ILogger<CatsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Gets all cats
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetCats()
    {
        var cats = await _context.Cats
            .OrderBy(c => c.Name)
            .ToListAsync();

        // Convert embedding JSON back to arrays for API response
        var catsWithEmbeddings = cats.Select(c => new CatDto
        {
            Id = c.Id,
            Name = c.Name,
            Description = c.Description,
            CreatedAt = c.CreatedAt,
            LastSeen = c.LastSeen,
            DetectionCount = c.DetectionCount,
            Embedding = string.IsNullOrEmpty(c.EmbeddingJson)
                ? null
                : JsonSerializer.Deserialize<float[]>(c.EmbeddingJson)
        });

        return Ok(catsWithEmbeddings);
    }

    /// <summary>
    /// Gets a specific cat by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetCat(int id)
    {
        var cat = await _context.Cats.FindAsync(id);
        if (cat == null)
        {
            return NotFound();
        }

        var catDto = new CatDto
        {
            Id = cat.Id,
            Name = cat.Name,
            Description = cat.Description,
            CreatedAt = cat.CreatedAt,
            LastSeen = cat.LastSeen,
            DetectionCount = cat.DetectionCount,
            Embedding = string.IsNullOrEmpty(cat.EmbeddingJson)
                ? null
                : JsonSerializer.Deserialize<float[]>(cat.EmbeddingJson)
        };

        return Ok(catDto);
    }

    /// <summary>
    /// Creates a new cat
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateCat([FromBody] CatCreateDto catDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var cat = new Cat
        {
            Name = catDto.Name,
            Description = catDto.Description,
            EmbeddingJson = catDto.Embedding != null
                ? JsonSerializer.Serialize(catDto.Embedding)
                : null,
            CreatedAt = DateTime.UtcNow,
            DetectionCount = 0
        };

        _context.Cats.Add(cat);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Cat created: {Name} (ID: {Id})", cat.Name, cat.Id);

        return CreatedAtAction(nameof(GetCat), new { id = cat.Id }, cat);
    }

    /// <summary>
    /// Updates an existing cat
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCat(int id, [FromBody] CatUpdateDto catDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var cat = await _context.Cats.FindAsync(id);
        if (cat == null)
        {
            return NotFound();
        }

        cat.Name = catDto.Name ?? cat.Name;
        cat.Description = catDto.Description ?? cat.Description;

        if (catDto.Embedding != null)
        {
            cat.EmbeddingJson = JsonSerializer.Serialize(catDto.Embedding);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Cat updated: {Name} (ID: {Id})", cat.Name, cat.Id);

        return NoContent();
    }

    /// <summary>
    /// Deletes a cat
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCat(int id)
    {
        var cat = await _context.Cats.FindAsync(id);
        if (cat == null)
        {
            return NotFound();
        }

        // Check if cat has associated events
        var eventCount = await _context.Events.CountAsync(e => e.CatId == id);
        if (eventCount > 0)
        {
            return BadRequest("Cannot delete cat that has associated events. Consider setting events to null cat instead.");
        }

        _context.Cats.Remove(cat);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Cat deleted: {Name} (ID: {Id})", cat.Name, cat.Id);

        return NoContent();
    }

    /// <summary>
    /// Gets events for a specific cat
    /// </summary>
    [HttpGet("{id}/events")]
    public async Task<IActionResult> GetCatEvents(
        int id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var cat = await _context.Cats.FindAsync(id);
        if (cat == null)
        {
            return NotFound();
        }

        var query = _context.Events
            .Where(e => e.CatId == id)
            .OrderByDescending(e => e.Timestamp);

        var totalCount = await query.CountAsync();
        var events = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new
        {
            cat = new CatDto
            {
                Id = cat.Id,
                Name = cat.Name,
                Description = cat.Description,
                CreatedAt = cat.CreatedAt,
                LastSeen = cat.LastSeen,
                DetectionCount = cat.DetectionCount
            },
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
    /// Gets cat statistics
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetCatStats()
    {
        var totalCats = await _context.Cats.CountAsync();
        var totalEvents = await _context.Events.CountAsync();
        var catEvents = await _context.Events.CountAsync(e => e.HasCat);
        var uniqueCatsDetected = await _context.Events
            .Where(e => e.CatId.HasValue)
            .Select(e => e.CatId.Value)
            .Distinct()
            .CountAsync();

        var mostActiveCats = await _context.Cats
            .OrderByDescending(c => c.DetectionCount)
            .Take(5)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.DetectionCount,
                c.LastSeen
            })
            .ToListAsync();

        return Ok(new
        {
            totalCats,
            totalEvents,
            catEvents,
            uniqueCatsDetected,
            detectionRate = totalEvents > 0 ? (double)catEvents / totalEvents : 0,
            mostActiveCats
        });
    }
}

/// <summary>
/// DTO for cat data with deserialized embedding
/// </summary>
public class CatDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public float[]? Embedding { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSeen { get; set; }
    public int DetectionCount { get; set; }
}

/// <summary>
/// DTO for creating a new cat
/// </summary>
public class CatCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public float[]? Embedding { get; set; }
}

/// <summary>
/// DTO for updating a cat
/// </summary>
public class CatUpdateDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public float[]? Embedding { get; set; }
}
