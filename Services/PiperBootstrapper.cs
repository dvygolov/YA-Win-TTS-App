using System.IO.Compression;
using System.Net.Http;

namespace YAWinTtsApp.Services;

public static class PiperBootstrapper
{
    private const string PiperRuntimeUrl = "https://github.com/rhasspy/piper/releases/download/2023.11.14-2/piper_windows_amd64.zip";
    private static readonly HttpClient HttpClient = new();
    private static readonly PiperVoiceDownload[] RequiredVoices =
    [
        new("en_GB", "alan", "low"),
        new("en_GB", "southern_english_female", "low"),
        new("en_US", "amy", "low"),
        new("en_US", "danny", "low"),
        new("en_US", "kathleen", "low"),
        new("en_US", "lessac", "low"),
        new("en_US", "ryan", "low")
    ];

    public static PiperInstallLayout CreateDefaultLayout(string rootPath)
    {
        var runtimeRootPath = Path.Combine(rootPath, "runtime");
        var runtimePiperPath = Path.Combine(runtimeRootPath, "piper");
        return new PiperInstallLayout(
            rootPath,
            runtimeRootPath,
            runtimePiperPath,
            Path.Combine(runtimePiperPath, "piper.exe"),
            Path.Combine(rootPath, "voices"));
    }

    public static async Task EnsureInstalledAsync(PiperInstallLayout layout, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(layout.RootPath);

        if (!File.Exists(layout.PiperExecutablePath))
        {
            progress?.Report("Downloading Piper runtime...");
            await InstallRuntimeAsync(layout, progress, cancellationToken);
        }

        var missingVoices = RequiredVoices.Where(voice => !voice.Exists(layout.VoicesRootPath)).ToArray();
        if (missingVoices.Length == 0)
        {
            progress?.Report("Piper is ready.");
            return;
        }

        Directory.CreateDirectory(layout.VoicesRootPath);
        for (var index = 0; index < missingVoices.Length; index++)
        {
            var voice = missingVoices[index];
            progress?.Report($"Downloading voices ({index + 1}/{missingVoices.Length}): {voice.DisplayLabel}...");
            await DownloadVoiceAsync(layout.VoicesRootPath, voice, cancellationToken);
        }

        progress?.Report("Piper is ready.");
    }

    private static async Task InstallRuntimeAsync(PiperInstallLayout layout, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "ya-win-tts-app", Guid.NewGuid().ToString("N"));
        var zipPath = Path.Combine(tempRoot, "piper_windows_amd64.zip");
        var extractPath = Path.Combine(tempRoot, "extract");

        Directory.CreateDirectory(tempRoot);

        try
        {
            await DownloadFileAsync(PiperRuntimeUrl, zipPath, cancellationToken);
            progress?.Report("Installing Piper runtime...");

            ZipFile.ExtractToDirectory(zipPath, extractPath, overwriteFiles: true);
            var extractedExecutable = Directory
                .EnumerateFiles(extractPath, "piper.exe", SearchOption.AllDirectories)
                .FirstOrDefault()
                ?? throw new InvalidOperationException("Piper runtime archive did not contain piper.exe.");

            var extractedRuntimePath = Path.GetDirectoryName(extractedExecutable)
                ?? throw new InvalidOperationException("Unable to locate extracted Piper runtime.");

            if (Directory.Exists(layout.RuntimePiperPath))
            {
                Directory.Delete(layout.RuntimePiperPath, recursive: true);
            }

            Directory.CreateDirectory(layout.RuntimeRootPath);
            CopyDirectory(extractedRuntimePath, layout.RuntimePiperPath);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static async Task DownloadVoiceAsync(string voicesRootPath, PiperVoiceDownload voice, CancellationToken cancellationToken)
    {
        var voiceFolder = Path.Combine(voicesRootPath, voice.Culture, voice.Name, voice.Quality);
        Directory.CreateDirectory(voiceFolder);

        await DownloadFileAsync(voice.ModelUrl, Path.Combine(voiceFolder, voice.ModelFileName), cancellationToken);
        await DownloadFileAsync(voice.ConfigUrl, Path.Combine(voiceFolder, voice.ConfigFileName), cancellationToken);
    }

    private static async Task DownloadFileAsync(string url, string destinationPath, CancellationToken cancellationToken)
    {
        if (File.Exists(destinationPath) && new FileInfo(destinationPath).Length > 0)
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

        using var response = await HttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var output = File.Create(destinationPath);
        await input.CopyToAsync(output, cancellationToken);
    }

    private static void CopyDirectory(string sourceDirectory, string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);

        foreach (var directory in Directory.EnumerateDirectories(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(sourceDirectory, directory);
            Directory.CreateDirectory(Path.Combine(destinationDirectory, relativePath));
        }

        foreach (var file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(sourceDirectory, file);
            File.Copy(file, Path.Combine(destinationDirectory, relativePath), overwrite: true);
        }
    }

    public sealed record PiperInstallLayout(
        string RootPath,
        string RuntimeRootPath,
        string RuntimePiperPath,
        string PiperExecutablePath,
        string VoicesRootPath);

    private sealed record PiperVoiceDownload(string Culture, string Name, string Quality)
    {
        public string ModelFileName => $"{Culture}-{Name}-{Quality}.onnx";

        public string ConfigFileName => $"{ModelFileName}.json";

        public string ModelUrl => $"https://huggingface.co/rhasspy/piper-voices/resolve/main/{Culture[..2]}/{Culture}/{Name}/{Quality}/{ModelFileName}";

        public string ConfigUrl => $"https://huggingface.co/rhasspy/piper-voices/resolve/main/{Culture[..2]}/{Culture}/{Name}/{Quality}/{ConfigFileName}";

        public string DisplayLabel => $"{ToTitleCase(Name)} ({Region})";

        private string Region => Culture.EndsWith("GB", StringComparison.OrdinalIgnoreCase) ? "GB" : "US";

        public bool Exists(string voicesRootPath)
        {
            var voiceFolder = Path.Combine(voicesRootPath, Culture, Name, Quality);
            return File.Exists(Path.Combine(voiceFolder, ModelFileName)) && File.Exists(Path.Combine(voiceFolder, ConfigFileName));
        }

        private static string ToTitleCase(string value)
        {
            return string.Join(' ', value.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(part =>
                char.ToUpperInvariant(part[0]) + part[1..]));
        }
    }
}
