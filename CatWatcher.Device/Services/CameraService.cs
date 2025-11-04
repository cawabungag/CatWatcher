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
                return filepath;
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
}
