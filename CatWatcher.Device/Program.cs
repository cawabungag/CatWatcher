using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Serilog;
using CatWatcher.Device.Services;
using CatWatcher.Device.Models;

IHost host = Host.CreateDefaultBuilder(args)
    .UseSystemd()
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
    })
    .UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration))
    .ConfigureServices((ctx, services) =>
    {
        // Configuration
        services.Configure<DeviceConfig>(ctx.Configuration.GetSection("Device"));

        // Services
        services.AddSingleton<MotionService>();
        services.AddSingleton<CameraService>();
        services.AddSingleton<InferenceService>();
        services.AddSingleton<UploaderService>();
        services.AddSingleton<DatabaseService>();

        // Register MotionService as a hosted service
        services.AddHostedService<MotionService>();

        // Add test service for manual motion triggering on macOS
        if (!OperatingSystem.IsLinux())
        {
            services.AddHostedService<TestMotionTriggerService>();
        }
    })
    .Build();

await host.RunAsync();
