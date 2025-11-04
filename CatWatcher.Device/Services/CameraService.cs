using OpenCvSharp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CatWatcher.Device.Models;

namespace CatWatcher.Device.Services;

/// <summary>
/// Service for capturing images and videos using OpenCV
/// </summary>
public class CameraService
{
    private readonly ILogger<CameraService> _logger;
    private readonly IOptions<DeviceConfig> _config;
    private VideoCapture? _videoCapture;

    public CameraService(ILogger<CameraService> logger, IOptions<DeviceConfig> config)
    {
        _logger = logger;
        _config = config;
    }

    /// <summary>
    /// Captures an image from the camera and saves it to disk
    /// </summary>
    /// <returns>Path to the captured image</returns>
    public async Task<string> CaptureImageAsync()
    {
        try
        {
            if (!OperatingSystem.IsLinux())
            {
                // Mock camera capture for testing on macOS/Windows
                return await MockImageCaptureAsync();
            }

            var capture = GetVideoCapture();
            var frame = new Mat();

            if (capture.Read(frame) && !frame.Empty())
            {
                var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
                var filename = $"capture_{timestamp}.jpg";
                var filepath = Path.Combine("Images", filename);

                Directory.CreateDirectory("Images");
                Cv2.ImWrite(filepath, frame);

                _logger.LogInformation("Image captured: {Path}", filepath);
                return await Task.FromResult(filepath);
            }
            else
            {
                throw new Exception("Failed to capture image from camera");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error capturing image");
            throw;
        }
    }

    /// <summary>
    /// Records a short video clip
    /// </summary>
    /// <param name="durationSeconds">Duration of the video in seconds</param>
    /// <returns>Path to the recorded video</returns>
    public async Task<string> RecordVideoAsync(int durationSeconds = 5)
    {
        try
        {
            if (!OperatingSystem.IsLinux())
            {
                // Mock video recording for testing on macOS/Windows
                return await MockVideoRecordingAsync(durationSeconds);
            }

            var capture = GetVideoCapture();
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var filename = $"video_{timestamp}.mp4";
            var filepath = Path.Combine("Videos", filename);

            Directory.CreateDirectory("Videos");

            var fourcc = FourCC.H264;
            var fps = 20.0;
            var frameSize = new Size(640, 480);

            using var writer = new VideoWriter(filepath, fourcc, fps, frameSize);

            var startTime = DateTime.UtcNow;
            var frame = new Mat();

            while ((DateTime.UtcNow - startTime).TotalSeconds < durationSeconds)
            {
                if (capture.Read(frame) && !frame.Empty())
                {
                    Cv2.Resize(frame, frame, frameSize);
                    writer.Write(frame);
                }
                await Task.Delay(50); // ~20 FPS
            }

            _logger.LogInformation("Video recorded: {Path}", filepath);
            return filepath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording video");
            throw;
        }
    }

    private VideoCapture GetVideoCapture()
    {
        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("Camera capture is only supported on Linux platforms");
        }

        if (_videoCapture == null || !_videoCapture.IsOpened())
        {
            _videoCapture = new VideoCapture(_config.Value.CameraIndex);
            if (!_videoCapture.IsOpened())
            {
                throw new Exception($"Failed to open camera at index {_config.Value.CameraIndex}");
            }

            // Set camera properties
            _videoCapture.Set(VideoCaptureProperties.FrameWidth, 640);
            _videoCapture.Set(VideoCaptureProperties.FrameHeight, 480);
        }

        return _videoCapture;
    }

    private async Task<string> MockImageCaptureAsync()
    {
        // Create a mock image for testing purposes
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
        var filename = $"mock_capture_{timestamp}.jpg";
        var filepath = Path.Combine("Images", filename);

        Directory.CreateDirectory("Images");

        // Create a simple mock image (just a colored rectangle for testing)
        await CreateMockImageAsync(filepath);

        _logger.LogInformation("Mock image captured: {Path}", filepath);
        return filepath;
    }

    private async Task CreateMockImageAsync(string filepath)
    {
        // Create a simple mock image without using OpenCV
        // This is just for testing - in a real implementation you might want to
        // use a different imaging library or create a more sophisticated mock

        await Task.Run(() =>
        {
            // For now, just create an empty file with a .jpg extension
            // In a real scenario, you might use System.Drawing or another library
            // to create an actual image file
            using var fileStream = new FileStream(filepath, FileMode.Create, FileAccess.Write);
            // Write minimal JPEG header (this won't be a valid image, just for testing)
            byte[] mockJpegData = {
                0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01,
                0x01, 0x01, 0x00, 0x48, 0x00, 0x48, 0x00, 0x00, 0xFF, 0xD9
            };
            fileStream.Write(mockJpegData, 0, mockJpegData.Length);
        });
    }

    private async Task<string> MockVideoRecordingAsync(int durationSeconds)
    {
        // Create a mock video file for testing purposes
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var filename = $"mock_video_{timestamp}.mp4";
        var filepath = Path.Combine("Videos", filename);

        Directory.CreateDirectory("Videos");

        // Simulate video recording time
        await Task.Delay(durationSeconds * 1000);

        // Create a mock video file (just an empty file for testing)
        await Task.Run(() =>
        {
            using var fileStream = new FileStream(filepath, FileMode.Create, FileAccess.Write);
            // Write minimal MP4 header (this won't be a valid video, just for testing)
            byte[] mockMp4Data = {
                0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70, 0x69, 0x73, 0x6F, 0x6D,
                0x00, 0x00, 0x00, 0x01, 0x69, 0x73, 0x6F, 0x6D, 0x61, 0x76, 0x63, 0x31,
                0x69, 0x73, 0x6F, 0x32, 0x61, 0x76, 0x63, 0x31, 0x6D, 0x70, 0x34, 0x31
            };
            fileStream.Write(mockMp4Data, 0, mockMp4Data.Length);
        });

        _logger.LogInformation("Mock video recorded: {Path}", filepath);
        return filepath;
    }
}
