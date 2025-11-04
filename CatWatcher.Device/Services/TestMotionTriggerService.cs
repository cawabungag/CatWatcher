using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatWatcher.Device.Services;

/// <summary>
/// Test service for manually triggering motion events on macOS/Windows
/// Allows testing the motion detection pipeline without hardware
/// </summary>
public class TestMotionTriggerService : BackgroundService
{
    private readonly ILogger<TestMotionTriggerService> _logger;
    private readonly MotionService _motionService;

    public TestMotionTriggerService(
        ILogger<TestMotionTriggerService> logger,
        MotionService motionService)
    {
        _logger = logger;
        _motionService = motionService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Check if console input is available
            if (!Console.IsInputRedirected && Environment.UserInteractive)
            {
                _logger.LogInformation("TestMotionTriggerService started. Press 'M' to simulate motion detection, 'Q' to quit.");
                await RunInteractiveModeAsync(stoppingToken);
            }
            else
            {
                _logger.LogInformation("TestMotionTriggerService started in non-interactive mode. Motion will be simulated randomly.");
                await RunSimulationModeAsync(stoppingToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TestMotionTriggerService failed");
            throw;
        }
    }

    private async Task RunInteractiveModeAsync(CancellationToken stoppingToken)
    {
        await Task.Run(async () =>
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true);

                        switch (key.Key)
                        {
                            case ConsoleKey.M:
                                _logger.LogInformation("Manual motion trigger activated!");
                                await TriggerMotionTestAsync();
                                break;

                            case ConsoleKey.Q:
                                _logger.LogInformation("Quit command received. Stopping application...");
                                break;

                            default:
                                _logger.LogInformation("Available commands: M (motion), Q (quit info)");
                                break;
                        }
                    }
                }
                catch (InvalidOperationException)
                {
                    // Console became unavailable, switch to simulation mode
                    _logger.LogWarning("Console became unavailable, switching to simulation mode");
                    await RunSimulationModeAsync(stoppingToken);
                    return;
                }

                await Task.Delay(100, stoppingToken);
            }
        }, stoppingToken);
    }

    private async Task RunSimulationModeAsync(CancellationToken stoppingToken)
    {
        var random = new Random();
        var simulationCount = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            // Simulate motion every 30-60 seconds on average
            if (random.Next(1800) < 2) // ~1 motion per minute
            {
                simulationCount++;
                _logger.LogInformation("Simulated motion event #{Count} triggered", simulationCount);
                await TriggerMotionTestAsync();
            }

            await Task.Delay(1000, stoppingToken); // Check every second
        }
    }

    private async Task TriggerMotionTestAsync()
    {
        _logger.LogInformation("Manually triggering motion detection test...");

        try
        {
            // Call the public test method on MotionService
            await _motionService.TriggerMotionTestAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in motion detection test");
        }
    }
}
