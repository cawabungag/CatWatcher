using System.Device.Gpio;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CatWatcher.Device.Models;

namespace CatWatcher.Device.Services;

/// <summary>
/// Background service that monitors PIR motion sensor and triggers camera capture
/// </summary>
public class MotionService : BackgroundService
{
    private readonly ILogger<MotionService> _logger;
    private readonly IOptions<DeviceConfig> _config;
    private readonly CameraService _cameraService;
    private readonly InferenceService _inferenceService;
    private readonly UploaderService _uploaderService;
    private readonly DatabaseService _databaseService;

    private GpioController? _gpioController;
    private int _pirPin;

    public MotionService(
        ILogger<MotionService> logger,
        IOptions<DeviceConfig> config,
        CameraService cameraService,
        InferenceService inferenceService,
        UploaderService uploaderService,
        DatabaseService databaseService)
    {
        _logger = logger;
        _config = config;
        _cameraService = cameraService;
        _inferenceService = inferenceService;
        _uploaderService = uploaderService;
        _databaseService = databaseService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting MotionService...");

        try
        {
            InitializeGpio();

            _logger.LogInformation("Motion detection started. Waiting for motion...");

            // Simple polling approach - in production, consider using interrupts
            while (!stoppingToken.IsCancellationRequested)
            {
                if (DetectMotion())
                {
                    await HandleMotionDetectedAsync(stoppingToken);
                }

                await Task.Delay(1000, stoppingToken); // Check every second
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MotionService execution");
        }
        finally
        {
            CleanupGpio();
        }
    }

    private void InitializeGpio()
    {
        _pirPin = _config.Value.PirPin;

        if (OperatingSystem.IsLinux())
        {
            // Real GPIO on Linux (Orange Pi/Raspberry Pi)
            _gpioController = new GpioController();
            _gpioController.OpenPin(_pirPin, PinMode.Input);
            _logger.LogInformation("GPIO initialized. PIR sensor on pin {Pin}", _pirPin);
        }
        else
        {
            // Mock GPIO for testing on macOS/Windows
            _gpioController = null;
            _logger.LogInformation("Mock GPIO initialized for testing. PIR sensor simulation on pin {Pin}", _pirPin);
        }
    }

    private bool DetectMotion()
    {
        if (_gpioController == null)
        {
            // Simulate motion detection for testing on macOS/Windows
            // Generate random motion every 30-60 seconds
            var random = new Random();
            return random.Next(1800) < 2; // ~2/1800 chance every second = ~1 motion per minute
        }

        var pinValue = _gpioController.Read(_pirPin);
        return pinValue == PinValue.High;
    }

    /// <summary>
    /// Public method for testing motion detection (used by TestMotionTriggerService)
    /// </summary>
    public async Task TriggerMotionTestAsync()
    {
        await HandleMotionDetectedAsync(CancellationToken.None);
    }

    private async Task HandleMotionDetectedAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Motion detected! Capturing image...");

        try
        {
            // Capture image
            var imagePath = await _cameraService.CaptureImageAsync();

            // Run inference
            var (hasCat, catId, confidence) = await _inferenceService.DetectCatAsync(imagePath);

            // Save event to database
            var eventRecord = new EventRecord
            {
                Timestamp = DateTime.UtcNow,
                ImagePath = imagePath,
                HasCat = hasCat,
                CatId = catId,
                Confidence = confidence
            };

            await _databaseService.SaveEventAsync(eventRecord);

            // Upload to server
            await _uploaderService.UploadEventAsync(eventRecord);

            _logger.LogInformation("Motion event processed. Cat detected: {HasCat}", hasCat);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing motion event");
        }
    }

    private void CleanupGpio()
    {
        if (_gpioController != null)
        {
            _gpioController.ClosePin(_pirPin);
            _gpioController.Dispose();
            _logger.LogInformation("GPIO cleanup completed");
        }
        else
        {
            _logger.LogInformation("Mock GPIO cleanup completed");
        }
    }
}
