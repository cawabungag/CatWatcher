using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CatWatcher.Device.Models;

namespace CatWatcher.Device.Services;

/// <summary>
/// Service for running ML inference to detect and recognize cats
/// </summary>
public class InferenceService
{
    private readonly ILogger<InferenceService> _logger;
    private readonly IOptions<DeviceConfig> _config;
    private readonly DatabaseService _databaseService;
    private InferenceSession? _session;

    public InferenceService(
        ILogger<InferenceService> logger,
        IOptions<DeviceConfig> config,
        DatabaseService databaseService)
    {
        _logger = logger;
        _config = config;
        _databaseService = databaseService;
    }

    /// <summary>
    /// Detects if an image contains a cat and identifies which cat it is
    /// </summary>
    /// <param name="imagePath">Path to the image file</param>
    /// <returns>Tuple of (hasCat, catId, confidence)</returns>
    public async Task<(bool hasCat, int? catId, float? confidence)> DetectCatAsync(string imagePath)
    {
        try
        {
            if (!OperatingSystem.IsLinux())
            {
                // Mock inference for testing on macOS/Windows
                return await MockInferenceAsync();
            }

            var session = GetInferenceSession();

            // Load and preprocess image
            var inputTensor = PreprocessImage(imagePath);

            // Run inference
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input", inputTensor)
            };

            using var results = session.Run(inputs);

            // Process results (simplified - actual implementation depends on model output)
            var output = results.First().AsTensor<float>();
            var scores = output.ToArray();

            // Assume model outputs: [background_score, cat_score, ...]
            var catScore = scores.Length > 1 ? scores[1] : 0f;
            var hasCat = catScore > 0.5f; // Threshold

            if (hasCat)
            {
                // Try to recognize which cat it is
                var (catId, confidence) = await RecognizeCatAsync(inputTensor);
                return (true, catId, confidence);
            }

            return (false, null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during inference for image: {Path}", imagePath);
            return (false, null, null);
        }
    }

    private InferenceSession GetInferenceSession()
    {
        if (_session == null)
        {
            var modelPath = _config.Value.ModelPath;
            if (!File.Exists(modelPath))
            {
                throw new FileNotFoundException($"Model file not found: {modelPath}");
            }

            _session = new InferenceSession(modelPath);
            _logger.LogInformation("ONNX model loaded from: {Path}", modelPath);
        }

        return _session;
    }

    private Tensor<float> PreprocessImage(string imagePath)
    {
        var image = Cv2.ImRead(imagePath);
        if (image.Empty())
        {
            throw new Exception($"Failed to load image: {imagePath}");
        }

        // Resize to model input size (adjust based on your model)
        Cv2.Resize(image, image, new Size(224, 224));

        // Convert to RGB if needed
        if (image.Channels() == 3)
        {
            Cv2.CvtColor(image, image, ColorConversionCodes.BGR2RGB);
        }

        // Normalize to [0,1] and convert to tensor
        image.ConvertTo(image, MatType.CV_32FC3, 1.0 / 255.0);

        // Convert to tensor format: [batch, channels, height, width]
        var tensor = new DenseTensor<float>(new[] { 1, 3, 224, 224 });

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                var pixel = image.At<Vec3f>(y, x);
                tensor[0, 0, y, x] = pixel[0]; // R
                tensor[0, 1, y, x] = pixel[1]; // G
                tensor[0, 2, y, x] = pixel[2]; // B
            }
        }

        return tensor;
    }

    private async Task<(int? catId, float? confidence)> RecognizeCatAsync(Tensor<float> embedding)
    {
        if (!OperatingSystem.IsLinux())
        {
            // Mock cat recognition for testing
            var mockCats = await _databaseService.GetAllCatsAsync();
            if (mockCats.Any())
            {
                // Return the first cat found with random confidence
                var random = new Random();
                var cat = mockCats.First();
                return (cat.Id, (float)(0.8 + random.NextDouble() * 0.2)); // 0.8-1.0 confidence
            }
            return (null, null);
        }

        // This is a simplified implementation
        // In practice, you would:
        // 1. Extract face embedding from the image
        // 2. Compare with known cat embeddings in the database
        // 3. Return the best match

        var cats = await _databaseService.GetAllCatsAsync();

        float bestSimilarity = 0f;
        Cat? bestMatch = null;

        foreach (var cat in cats)
        {
            if (cat.Embedding != null)
            {
                var similarity = CosineSimilarity(embedding.ToArray(), cat.Embedding);
                if (similarity > bestSimilarity && similarity > 0.8f) // Threshold
                {
                    bestSimilarity = similarity;
                    bestMatch = cat;
                }
            }
        }

        return bestMatch != null ? (bestMatch.Id, bestSimilarity) : (null, null);
    }

    private async Task<(bool hasCat, int? catId, float? confidence)> MockInferenceAsync()
    {
        // Mock inference results for testing on macOS/Windows
        var random = new Random();

        // Randomly simulate detecting a cat (70% chance)
        var hasCat = random.Next(100) < 70;

        if (hasCat)
        {
            // Try to get a cat from the database
            var cats = await _databaseService.GetAllCatsAsync();
            if (cats.Any())
            {
                var cat = cats[random.Next(cats.Count)];
                var confidence = (float)(0.6 + random.NextDouble() * 0.4); // 0.6-1.0 confidence
                return (true, cat.Id, confidence);
            }
        }

        return (false, null, null);
    }

    private float CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length) return 0f;

        float dotProduct = 0f, normA = 0f, normB = 0f;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        return dotProduct / (MathF.Sqrt(normA) * MathF.Sqrt(normB));
    }
}
