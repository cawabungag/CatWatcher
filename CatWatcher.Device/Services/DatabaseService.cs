using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using CatWatcher.Device.Models;

namespace CatWatcher.Device.Services;

/// <summary>
/// Service for local SQLite database operations
/// </summary>
public class DatabaseService
{
    private readonly ILogger<DatabaseService> _logger;
    private readonly string _dbPath = "Data/CatWatcherDevice.db";

    public DatabaseService(ILogger<DatabaseService> logger)
    {
        _logger = logger;
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        Directory.CreateDirectory("Data");

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();

        var createTablesCommand = connection.CreateCommand();
        createTablesCommand.CommandText = @"
            CREATE TABLE IF NOT EXISTS Cats (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                EmbeddingJson TEXT,
                CreatedAt TEXT NOT NULL,
                LastSeen TEXT,
                DetectionCount INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Events (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                ImagePath TEXT,
                VideoPath TEXT,
                HasCat INTEGER NOT NULL DEFAULT 0,
                CatId INTEGER,
                Confidence REAL,
                Uploaded INTEGER NOT NULL DEFAULT 0,
                UploadedAt TEXT,
                FOREIGN KEY (CatId) REFERENCES Cats(Id)
            );";

        createTablesCommand.ExecuteNonQuery();
        _logger.LogInformation("Database initialized at: {Path}", _dbPath);
    }

    /// <summary>
    /// Saves an event record to the local database
    /// </summary>
    public async Task SaveEventAsync(EventRecord eventRecord)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Events (Timestamp, ImagePath, VideoPath, HasCat, CatId, Confidence, Uploaded)
            VALUES ($timestamp, $imagePath, $videoPath, $hasCat, $catId, $confidence, $uploaded);
            SELECT last_insert_rowid();";

        command.Parameters.AddWithValue("$timestamp", eventRecord.Timestamp.ToString("O"));
        command.Parameters.AddWithValue("$imagePath", eventRecord.ImagePath ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$videoPath", eventRecord.VideoPath ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$hasCat", eventRecord.HasCat ? 1 : 0);
        command.Parameters.AddWithValue("$catId", eventRecord.CatId ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$confidence", eventRecord.Confidence ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$uploaded", eventRecord.Uploaded ? 1 : 0);

        eventRecord.Id = Convert.ToInt32(await command.ExecuteScalarAsync());
        _logger.LogInformation("Event saved with ID: {Id}", eventRecord.Id);
    }

    /// <summary>
    /// Updates an event record (e.g., after upload)
    /// </summary>
    public async Task UpdateEventAsync(EventRecord eventRecord)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = @"
            UPDATE Events
            SET Uploaded = $uploaded, UploadedAt = $uploadedAt
            WHERE Id = $id;";

        command.Parameters.AddWithValue("$id", eventRecord.Id);
        command.Parameters.AddWithValue("$uploaded", eventRecord.Uploaded ? 1 : 0);
        command.Parameters.AddWithValue("$uploadedAt",
            eventRecord.UploadedAt?.ToString("O") ?? (object)DBNull.Value);

        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Gets all cats from the database
    /// </summary>
    public async Task<List<Cat>> GetAllCatsAsync()
    {
        var cats = new List<Cat>();

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Cats ORDER BY Name;";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var cat = new Cat
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                CreatedAt = DateTime.Parse(reader.GetString(4)),
                LastSeen = reader.IsDBNull(5) ? null : DateTime.Parse(reader.GetString(5)),
                DetectionCount = reader.GetInt32(6)
            };

            // Deserialize embedding
            if (!reader.IsDBNull(3))
            {
                var embeddingJson = reader.GetString(3);
                cat.Embedding = JsonSerializer.Deserialize<float[]>(embeddingJson);
            }

            cats.Add(cat);
        }

        return cats;
    }

    /// <summary>
    /// Saves or updates a cat in the database
    /// </summary>
    public async Task SaveCatAsync(Cat cat)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var embeddingJson = cat.Embedding != null
            ? JsonSerializer.Serialize(cat.Embedding)
            : null;

        var command = connection.CreateCommand();

        if (cat.Id == 0)
        {
            // Insert new cat
            command.CommandText = @"
                INSERT INTO Cats (Name, Description, EmbeddingJson, CreatedAt, DetectionCount)
                VALUES ($name, $description, $embeddingJson, $createdAt, $detectionCount);
                SELECT last_insert_rowid();";

            command.Parameters.AddWithValue("$name", cat.Name);
            command.Parameters.AddWithValue("$description", cat.Description ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$embeddingJson", embeddingJson ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$createdAt", cat.CreatedAt.ToString("O"));
            command.Parameters.AddWithValue("$detectionCount", cat.DetectionCount);

            cat.Id = Convert.ToInt32(await command.ExecuteScalarAsync());
            _logger.LogInformation("Cat saved with ID: {Id}", cat.Id);
        }
        else
        {
            // Update existing cat
            command.CommandText = @"
                UPDATE Cats
                SET Name = $name, Description = $description, EmbeddingJson = $embeddingJson,
                    LastSeen = $lastSeen, DetectionCount = $detectionCount
                WHERE Id = $id;";

            command.Parameters.AddWithValue("$id", cat.Id);
            command.Parameters.AddWithValue("$name", cat.Name);
            command.Parameters.AddWithValue("$description", cat.Description ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$embeddingJson", embeddingJson ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$lastSeen", cat.LastSeen?.ToString("O") ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$detectionCount", cat.DetectionCount);

            await command.ExecuteNonQueryAsync();
            _logger.LogInformation("Cat updated with ID: {Id}", cat.Id);
        }
    }
}
