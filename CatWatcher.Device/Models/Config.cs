namespace CatWatcher.Device.Models;

/// <summary>
/// Configuration settings for the CatWatcher Device
/// </summary>
public class DeviceConfig
{
    public int PirPin { get; set; } = 17;
    public int CameraIndex { get; set; } = 0;
    public string ServerUrl { get; set; } = "https://yourserver.com/api/events";
    public string ModelPath { get; set; } = "/opt/models/cat_recognition.onnx";
}
