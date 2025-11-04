# CatWatcher - Distributed Cat Detection System

A distributed system for detecting and identifying cats using Orange Pi devices with cameras and motion sensors, built with .NET 8.

## Overview

CatWatcher consists of two main components:

- **CatWatcher.Device**: Runs on Orange Pi, handles hardware interaction, motion detection, camera capture, and ML inference
- **CatWatcher.Server**: ASP.NET Core Web API server that receives event data, stores media, and sends Telegram notifications

## Architecture

```
┌─────────────────┐    HTTP POST /api/events    ┌─────────────────┐
│   Orange Pi     │ ──────────────────────────► │   Web Server    │
│                 │   (multipart/form-data)     │                 │
│ • PIR Sensor    │                             │ • SQLite DB     │
│ • Camera        │                             │ • Media Storage │
│ • ML Inference  │                             │ • Telegram Bot  │
│ • Local SQLite  │                             │ • REST API      │
└─────────────────┘                             └─────────────────┘
```

## Features

### Device Component
- PIR motion sensor monitoring
- Camera image/video capture with OpenCV
- ML inference using ONNX Runtime for cat detection
- Local SQLite storage with event logging
- REST API communication with server
- Background service with systemd integration
- Comprehensive logging with Serilog

### Server Component
- REST API for event uploads (`POST /api/events`)
- Media file storage (images/videos)
- SQLite database with EF Core
- Telegram Bot notifications
- Swagger UI for API testing
- Cat management endpoints
- Event history and analytics

## Project Structure

```
CatWatcher/
├── CatWatcher.Device/           # Orange Pi Console App
│   ├── Program.cs               # Main entry point with DI
│   ├── appsettings.json         # Device configuration
│   ├── Models/                  # Data models
│   │   ├── Cat.cs
│   │   ├── EventRecord.cs
│   │   └── Config.cs
│   ├── Services/                # Core services
│   │   ├── MotionService.cs     # PIR sensor & main loop
│   │   ├── CameraService.cs     # OpenCV camera handling
│   │   ├── InferenceService.cs  # ML model inference
│   │   ├── UploaderService.cs   # HTTP upload to server
│   │   └── DatabaseService.cs   # Local SQLite storage
│   └── Data/                    # Local database
│       └── CatWatcherDevice.db
├── CatWatcher.Server/           # ASP.NET Core Web API
│   ├── Program.cs               # Web API setup
│   ├── appsettings.json         # Server configuration
│   ├── Controllers/             # API endpoints
│   │   ├── EventsController.cs  # Event upload/management
│   │   └── CatsController.cs    # Cat CRUD operations
│   ├── Models/                  # Data models
│   │   ├── Cat.cs
│   │   └── EventRecord.cs
│   ├── Services/                # Business logic
│   │   ├── TelegramService.cs   # Telegram notifications
│   │   └── StorageService.cs    # File storage
│   ├── Data/                    # Database context
│   │   ├── CatWatcherDbContext.cs
│   │   └── Migrations/          # EF migrations
│   └── wwwroot/media/           # Media file storage
└── CatWatcher.sln
```

## Prerequisites

### Device (Orange Pi)
- .NET 8 Runtime
- OpenCV libraries
- Camera device
- PIR motion sensor
- GPIO access

### Server
- .NET 8 SDK
- SQLite

### Development
- .NET 8 SDK
- Git

## Quick Start

### 1. Clone and Setup

```bash
# Create solution and projects
dotnet new sln -n CatWatcher
dotnet new console -n CatWatcher.Device -f net8.0
dotnet new webapi -n CatWatcher.Server -f net8.0
dotnet sln add CatWatcher.Device CatWatcher.Server
```

### 2. Add Dependencies

```bash
# Device dependencies
dotnet add CatWatcher.Device package System.Device.Gpio
dotnet add CatWatcher.Device package OpenCvSharp4
dotnet add CatWatcher.Device package Microsoft.ML.OnnxRuntime
dotnet add CatWatcher.Device package Microsoft.Data.Sqlite
dotnet add CatWatcher.Device package Serilog.Sinks.Console
dotnet add CatWatcher.Device package Serilog.Sinks.File
dotnet add CatWatcher.Device package Microsoft.Extensions.Configuration.Json
dotnet add CatWatcher.Device package Microsoft.Extensions.Hosting

# Server dependencies
dotnet add CatWatcher.Server package Microsoft.EntityFrameworkCore.Sqlite
dotnet add CatWatcher.Server package Serilog.AspNetCore
dotnet add CatWatcher.Server package Swashbuckle.AspNetCore
```

### 3. Configure Applications

#### Device Configuration (`CatWatcher.Device/appsettings.json`)
```json
{
  "Device": {
    "PirPin": 17,
    "CameraIndex": 0,
    "ServerUrl": "https://yourserver.com/api/events",
    "ModelPath": "/opt/models/cat_recognition.onnx"
  }
}
```

#### Server Configuration (`CatWatcher.Server/appsettings.json`)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=catwatcher.db"
  },
  "Telegram": {
    "BotToken": "YOUR_BOT_TOKEN",
    "ChatId": "YOUR_CHAT_ID"
  }
}
```

### 4. Run Database Migrations

```bash
cd CatWatcher.Server
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 5. Run Applications

```bash
# Terminal 1: Start the server
cd CatWatcher.Server
dotnet run

# Terminal 2: Start the device (on Orange Pi)
cd CatWatcher.Device
dotnet run
```

## API Endpoints

### Events
- `POST /api/events` - Upload event from device (multipart/form-data)
- `GET /api/events` - Get events with filtering/pagination
- `GET /api/events/{id}` - Get specific event
- `DELETE /api/events/{id}` - Delete event

### Cats
- `GET /api/cats` - Get all cats
- `GET /api/cats/{id}` - Get specific cat
- `POST /api/cats` - Create new cat
- `PUT /api/cats/{id}` - Update cat
- `DELETE /api/cats/{id}` - Delete cat
- `GET /api/cats/{id}/events` - Get cat's events
- `GET /api/cats/stats` - Get cat statistics

### Swagger UI
- Access at `http://localhost:5000` (or your server URL)

## Configuration Details

### Device Configuration Options

| Setting | Description | Default |
|---------|-------------|---------|
| `Device.PirPin` | GPIO pin number for PIR sensor | 17 |
| `Device.CameraIndex` | OpenCV camera device index | 0 |
| `Device.ServerUrl` | Server API endpoint URL | - |
| `Device.ModelPath` | Path to ONNX model file | - |

### Server Configuration Options

| Setting | Description | Default |
|---------|-------------|---------|
| `ConnectionStrings.DefaultConnection` | SQLite database path | Data Source=catwatcher.db |
| `Telegram.BotToken` | Telegram Bot API token | - |
| `Telegram.ChatId` | Telegram chat ID for notifications | - |

## Hardware Setup (Orange Pi)

1. **PIR Sensor**: Connect to GPIO pin 17 (configurable)
2. **Camera**: USB webcam or CSI camera (device index 0)
3. **Power**: Ensure stable power supply
4. **Network**: Ethernet or WiFi connection to server

## ML Model Requirements

The system expects an ONNX model for cat detection/recognition. The model should:
- Accept input shape: [1, 3, 224, 224] (batch, channels, height, width)
- Output detection scores (background vs cat classes)
- Be compatible with Microsoft.ML.OnnxRuntime

## Deployment

### Device Deployment
```bash
# Build for Linux ARM
dotnet publish -c Release -r linux-arm

# Copy to Orange Pi and run
scp -r bin/Release/net8.0/linux-arm/publish/* orangepi:/opt/catwatcher/
```

### Server Deployment
```bash
# Build and run
dotnet publish -c Release
dotnet CatWatcher.Server.dll
```

## Monitoring and Logs

- Device logs: `CatWatcher.Device/Logs/log-*.txt`
- Server logs: `CatWatcher.Server/Logs/server_log-*.txt`
- Telegram notifications for all events

## Troubleshooting

### Common Issues

1. **GPIO Access Denied**: Run with `sudo` or configure udev rules
2. **Camera Not Found**: Check device index and permissions
3. **Model Loading Failed**: Verify ONNX model path and format
4. **Telegram Notifications Not Working**: Check bot token and chat ID

### Debug Mode

Set logging level to `Debug` in `appsettings.json` for verbose output.

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make changes with tests
4. Submit pull request

## License

This project is open source. See LICENSE file for details.
