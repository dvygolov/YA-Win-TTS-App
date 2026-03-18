using System.Diagnostics;
using System.Text;
using System.Text.Json;
using NAudio.Wave;
using YAWinTtsApp.Models;

namespace YAWinTtsApp.Services;

public sealed class PiperTtsEngine : ITtsEngine
{
    private readonly string piperExecutablePath;
    private readonly string voicesRoot;
    private readonly object syncRoot = new();
    private Process? synthesisProcess;
    private WaveOutEvent? waveOut;
    private BufferedWaveProvider? bufferedWaveProvider;
    private TaskCompletionSource? currentPlayback;
    private TtsPlaybackState playbackState = TtsPlaybackState.Idle;
    private bool disposed;

    public PiperTtsEngine(string piperExecutablePath, string voicesRoot)
    {
        this.piperExecutablePath = piperExecutablePath;
        this.voicesRoot = voicesRoot;
    }

    public event EventHandler<TtsStateChangedEventArgs>? StateChanged;

    public TtsPlaybackState PlaybackState
    {
        get
        {
            lock (syncRoot)
            {
                return playbackState;
            }
        }
    }

    public IReadOnlyList<TtsVoiceInfo> GetVoices()
    {
        ThrowIfDisposed();
        EnsureRuntimeExists();
        return PiperVoiceCatalog.DiscoverVoices(voicesRoot);
    }

    public async Task SpeakAsync(TtsRequest request)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new ArgumentException("Text must not be empty.", nameof(request));
        }

        var voice = ResolveVoice(request.VoiceId);
        var configPath = $"{voice.Id}.json";
        var sampleRate = ReadSampleRate(configPath);

        Task playbackTask;
        lock (syncRoot)
        {
            CancelCurrentWorkLocked();
            currentPlayback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            playbackState = TtsPlaybackState.Speaking;
            playbackTask = currentPlayback.Task;
        }

        RaiseStateChanged(TtsPlaybackState.Speaking, $"Generating Piper audio with {voice.DisplayName}...");

        try
        {
            StartPlayback(sampleRate, request.Volume, voice.DisplayName);
            _ = PumpAudioAsync(request.Text, voice.Id, configPath);
            await playbackTask;
        }
        catch
        {
            lock (syncRoot)
            {
                playbackState = TtsPlaybackState.Idle;
            }

            RaiseStateChanged(TtsPlaybackState.Idle, "Ready.");
            throw;
        }
    }

    public void Pause()
    {
        ThrowIfDisposed();

        lock (syncRoot)
        {
            if (waveOut?.PlaybackState != NAudio.Wave.PlaybackState.Playing)
            {
                return;
            }

            waveOut.Pause();
            playbackState = TtsPlaybackState.Paused;
        }

        RaiseStateChanged(TtsPlaybackState.Paused, "Playback paused.");
    }

    public void Resume()
    {
        ThrowIfDisposed();

        lock (syncRoot)
        {
            if (waveOut?.PlaybackState != NAudio.Wave.PlaybackState.Paused)
            {
                return;
            }

            waveOut.Play();
            playbackState = TtsPlaybackState.Speaking;
        }

        RaiseStateChanged(TtsPlaybackState.Speaking, "Reading with Piper.");
    }

    public void Stop()
    {
        ThrowIfDisposed();

        lock (syncRoot)
        {
            CancelCurrentWorkLocked();
        }

        RaiseStateChanged(TtsPlaybackState.Idle, "Playback stopped.");
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        lock (syncRoot)
        {
            CancelCurrentWorkLocked();
            disposed = true;
        }
    }

    private async Task PumpAudioAsync(string text, string modelPath, string configPath)
    {
        try
        {
            await SynthesizeToPlaybackBufferAsync(text, modelPath, configPath);
        }
        catch (Exception ex)
        {
            TaskCompletionSource? completion;

            lock (syncRoot)
            {
                completion = currentPlayback;
                currentPlayback = null;
                playbackState = TtsPlaybackState.Idle;
                DisposePlaybackObjectsLocked();
            }

            completion?.TrySetException(ex);
            RaiseStateChanged(TtsPlaybackState.Idle, $"Playback failed: {ex.Message}");
        }
    }

    private void StartPlayback(int sampleRate, int volume, string displayName)
    {
        lock (syncRoot)
        {
            bufferedWaveProvider = new BufferedWaveProvider(new WaveFormat(sampleRate, 16, 1))
            {
                BufferDuration = TimeSpan.FromSeconds(30),
                DiscardOnBufferOverflow = true
            };

            waveOut = new WaveOutEvent();
            waveOut.PlaybackStopped += OnPlaybackStopped;
            waveOut.Volume = Math.Clamp(volume / 100f, 0f, 1f);
            waveOut.Init(bufferedWaveProvider);
            playbackState = TtsPlaybackState.Speaking;
            waveOut.Play();
        }

        RaiseStateChanged(TtsPlaybackState.Speaking, $"Reading with Piper: {displayName}.");
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        TaskCompletionSource? completion;

        lock (syncRoot)
        {
            completion = currentPlayback;
            currentPlayback = null;
            DisposePlaybackObjectsLocked();
            playbackState = TtsPlaybackState.Idle;
        }

        if (completion is null)
        {
            RaiseStateChanged(TtsPlaybackState.Idle, "Ready.");
            return;
        }

        if (e.Exception is not null)
        {
            completion.TrySetException(e.Exception);
            RaiseStateChanged(TtsPlaybackState.Idle, $"Playback failed: {e.Exception.Message}");
            return;
        }

        completion.TrySetResult();
        RaiseStateChanged(TtsPlaybackState.Idle, "Playback finished.");
    }

    private TtsVoiceInfo ResolveVoice(string? voiceId)
    {
        var voices = GetVoices();
        var selectedVoice = voices.FirstOrDefault(voice => string.Equals(voice.Id, voiceId, StringComparison.OrdinalIgnoreCase))
                            ?? voices.FirstOrDefault();

        if (selectedVoice is null)
        {
            throw new InvalidOperationException("No Piper voices were found.");
        }

        return selectedVoice;
    }

    private void EnsureRuntimeExists()
    {
        if (!File.Exists(piperExecutablePath))
        {
            throw new FileNotFoundException("Piper executable was not found.", piperExecutablePath);
        }
    }

    private async Task SynthesizeToPlaybackBufferAsync(string text, string modelPath, string configPath)
    {
        if (!File.Exists(configPath))
        {
            throw new FileNotFoundException("Piper voice config was not found.", configPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = piperExecutablePath,
            Arguments = $"--model \"{modelPath}\" --config \"{configPath}\" --output_raw --sentence_silence 0.0 --quiet",
            WorkingDirectory = Path.GetDirectoryName(piperExecutablePath)!,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            StandardInputEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("Unable to start Piper.");
        }

        lock (syncRoot)
        {
            synthesisProcess = process;
        }

        await process.StandardInput.WriteAsync(text);
        process.StandardInput.Close();

        var stderrTask = process.StandardError.ReadToEndAsync();
        var outputStream = process.StandardOutput.BaseStream;
        var buffer = new byte[8192];

        while (true)
        {
            var read = await outputStream.ReadAsync(buffer.AsMemory(0, buffer.Length));
            if (read <= 0)
            {
                break;
            }

            lock (syncRoot)
            {
                bufferedWaveProvider?.AddSamples(buffer, 0, read);
            }
        }

        await process.WaitForExitAsync();
        var stderr = await stderrTask;

        lock (syncRoot)
        {
            if (ReferenceEquals(synthesisProcess, process))
            {
                synthesisProcess = null;
            }
        }

        if (process.ExitCode != 0)
        {
            var details = string.IsNullOrWhiteSpace(stderr) ? $"Exit code {process.ExitCode}." : stderr.Trim();
            throw new InvalidOperationException($"Piper synthesis failed. {details}");
        }

        while (true)
        {
            int bufferedBytes;
            lock (syncRoot)
            {
                bufferedBytes = bufferedWaveProvider?.BufferedBytes ?? 0;
            }

            if (bufferedBytes == 0)
            {
                break;
            }

            await Task.Delay(30);
        }

        lock (syncRoot)
        {
            waveOut?.Stop();
        }
    }

    private void CancelCurrentWorkLocked()
    {
        if (synthesisProcess is { HasExited: false })
        {
            synthesisProcess.Kill(entireProcessTree: true);
        }

        synthesisProcess = null;

        if (waveOut is not null)
        {
            waveOut.PlaybackStopped -= OnPlaybackStopped;
            waveOut.Stop();
        }

        DisposePlaybackObjectsLocked();

        if (currentPlayback is not null)
        {
            currentPlayback.TrySetCanceled();
            currentPlayback = null;
        }

        playbackState = TtsPlaybackState.Idle;
    }

    private void DisposePlaybackObjectsLocked()
    {
        waveOut?.Dispose();
        waveOut = null;

        bufferedWaveProvider = null;
    }

    private void RaiseStateChanged(TtsPlaybackState state, string message)
    {
        StateChanged?.Invoke(this, new TtsStateChangedEventArgs(state, message));
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    private static int ReadSampleRate(string configPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(configPath));
        if (document.RootElement.TryGetProperty("audio", out var audioElement) &&
            audioElement.TryGetProperty("sample_rate", out var sampleRateElement))
        {
            return sampleRateElement.GetInt32();
        }

        return 16000;
    }
}
