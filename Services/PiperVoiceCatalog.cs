using System.Text.Json;
using YAWinTtsApp.Models;

namespace YAWinTtsApp.Services;

public static class PiperVoiceCatalog
{
    public static IReadOnlyList<TtsVoiceInfo> DiscoverVoices(string voicesRoot)
    {
        if (!Directory.Exists(voicesRoot))
        {
            return [];
        }

        return Directory
            .EnumerateFiles(voicesRoot, "*.onnx", SearchOption.AllDirectories)
            .Where(modelPath => modelPath.Contains($"{Path.DirectorySeparatorChar}low{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Select(CreateVoiceInfo)
            .OrderBy(voice => voice.Culture, StringComparer.OrdinalIgnoreCase)
            .ThenBy(voice => voice.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static TtsVoiceInfo CreateVoiceInfo(string modelPath)
    {
        var fileName = Path.GetFileNameWithoutExtension(modelPath);
        var parts = fileName.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var culture = parts.Length > 0 ? parts[0] : "unknown";
        var name = parts.Length > 1 ? parts[1] : fileName;
        var quality = parts.Length > 2 ? parts[2] : "custom";
        var displayName = $"{name} ({quality})";
        var configPath = $"{modelPath}.json";
        var gender = ReadGender(configPath) ?? "Unknown";

        return new TtsVoiceInfo(
            modelPath,
            displayName,
            culture,
            gender,
            false,
            "Piper");
    }

    private static string? ReadGender(string configPath)
    {
        if (!File.Exists(configPath))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(configPath));
            if (document.RootElement.TryGetProperty("speaker_id_map", out _))
            {
                return "Multi-speaker";
            }
        }
        catch (Exception)
        {
        }

        return null;
    }
}
