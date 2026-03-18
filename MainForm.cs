using System.Globalization;
using System.Text.Json;
using YAWinTtsApp.Models;
using YAWinTtsApp.Services;

namespace YAWinTtsApp;

public partial class MainForm : Form
{
    private static readonly string AppDataRootPath = Path.Combine(AppContext.BaseDirectory, "Piper");
    private static readonly string SettingsFilePath = Path.Combine(AppDataRootPath, "settings.json");
    private static readonly PiperBootstrapper.PiperInstallLayout InstallLayout = PiperBootstrapper.CreateDefaultLayout(AppDataRootPath);
    private readonly BindingSource voiceBindingSource = new();
    private ITtsEngine? ttsEngine;
    private bool isInitializing;

    public MainForm()
    {
        InitializeUi();
    }

    internal MainForm(ITtsEngine ttsEngine)
    {
        this.ttsEngine = ttsEngine;
        InitializeUi();
        ttsEngine.StateChanged += TtsEngine_StateChanged;
    }

    private void InitializeUi()
    {
        InitializeComponent();
        voiceComboBox.DataSource = voiceBindingSource;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        if (ttsEngine is not null || isInitializing)
        {
            return;
        }

        isInitializing = true;
        DisableForInitialization("Checking Piper runtime...");

        try
        {
            var progress = new Progress<string>(message => UpdateUiState(TtsPlaybackState.Idle, message));
            await PiperBootstrapper.EnsureInstalledAsync(InstallLayout, progress);

            ttsEngine = CreatePiperEngine();
            ttsEngine.StateChanged += TtsEngine_StateChanged;
            LoadVoices();
            textInputTextBox.Focus();
            UpdateUiState(ttsEngine.PlaybackState, statusLabel.Text);
        }
        catch (Exception ex)
        {
            voiceBindingSource.DataSource = Array.Empty<VoiceListItem>();
            UpdateUiState(TtsPlaybackState.Idle, ex.Message);
        }
        finally
        {
            isInitializing = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (ttsEngine is not null)
            {
                ttsEngine.StateChanged -= TtsEngine_StateChanged;
                ttsEngine.Dispose();
            }

            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void LoadVoices()
    {
        try
        {
            var voices = GetEngine().GetVoices()
                .Select(voice => new VoiceListItem(voice.Id, FormatVoiceLabel(voice)))
                .OrderBy(voice => voice.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            voiceBindingSource.DataSource = voices;
            voiceComboBox.DisplayMember = nameof(VoiceListItem.DisplayName);
            voiceComboBox.ValueMember = nameof(VoiceListItem.Id);
            voiceComboBox.SelectedIndex = ResolveInitialVoiceIndex(voices);
            statusLabel.Text = voices.Length > 0 ? $"{voices.Length} voices available." : "No Piper voices were found.";
        }
        catch (Exception ex)
        {
            voiceBindingSource.DataSource = Array.Empty<VoiceListItem>();
            statusLabel.Text = ex.Message;
        }
    }

    private async void playButton_Click(object sender, EventArgs e)
    {
        var engine = GetEngine();

        if (string.IsNullOrWhiteSpace(textInputTextBox.Text))
        {
            UpdateUiState(engine.PlaybackState, "Enter some text to read.");
            return;
        }

        if (voiceComboBox.SelectedItem is not VoiceListItem voice)
        {
            UpdateUiState(engine.PlaybackState, "Select a voice.");
            return;
        }

        try
        {
            await engine.SpeakAsync(new TtsRequest(textInputTextBox.Text, voice.Id, 0, 100));
        }
        catch (TaskCanceledException)
        {
        }
        catch (Exception ex)
        {
            UpdateUiState(engine.PlaybackState, $"Playback failed: {ex.Message}");
        }
    }

    private void pauseButton_Click(object sender, EventArgs e)
    {
        var engine = GetEngine();
        engine.Pause();
        UpdateUiState(engine.PlaybackState, "Playback paused.");
    }

    private void resumeButton_Click(object sender, EventArgs e)
    {
        var engine = GetEngine();
        engine.Resume();
        UpdateUiState(engine.PlaybackState, "Playback resumed.");
    }

    private void stopButton_Click(object sender, EventArgs e)
    {
        var engine = GetEngine();
        engine.Stop();
        UpdateUiState(engine.PlaybackState, "Playback stopped.");
    }

    private void textInputTextBox_TextChanged(object sender, EventArgs e)
    {
        var state = ttsEngine?.PlaybackState ?? TtsPlaybackState.Idle;
        UpdateUiState(state, statusLabel.Text);
    }

    private void voiceComboBox_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (voiceComboBox.SelectedItem is VoiceListItem voice)
        {
            SaveSelectedVoice(voice.Id);
        }
    }

    private void TtsEngine_StateChanged(object? sender, TtsStateChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => UpdateUiState(e.State, e.Message ?? statusLabel.Text));
            return;
        }

        UpdateUiState(e.State, e.Message ?? statusLabel.Text);
    }

    private void UpdateUiState(TtsPlaybackState state, string statusMessage)
    {
        if (isInitializing)
        {
            playButton.Enabled = false;
            pauseButton.Enabled = false;
            resumeButton.Enabled = false;
            stopButton.Enabled = false;
            voiceComboBox.Enabled = false;
            textInputTextBox.Enabled = false;
            statusLabel.Text = statusMessage;
            return;
        }

        var hasVoices = voiceBindingSource.Count > 0;
        var hasText = !string.IsNullOrWhiteSpace(textInputTextBox.Text);

        playButton.Enabled = hasVoices && hasText && state != TtsPlaybackState.Paused;
        pauseButton.Enabled = state == TtsPlaybackState.Speaking;
        resumeButton.Enabled = state == TtsPlaybackState.Paused;
        stopButton.Enabled = state != TtsPlaybackState.Idle;
        voiceComboBox.Enabled = hasVoices && state == TtsPlaybackState.Idle;
        textInputTextBox.Enabled = hasVoices;
        statusLabel.Text = statusMessage;
    }

    private static string FormatVoiceLabel(TtsVoiceInfo voice)
    {
        var region = voice.Culture.EndsWith("GB", StringComparison.OrdinalIgnoreCase) ? "GB" :
            voice.Culture.EndsWith("US", StringComparison.OrdinalIgnoreCase) ? "US" :
            voice.Culture;

        var name = voice.DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        var prettyName = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.Replace('_', ' '));
        return $"{prettyName} ({region})";
    }

    private static int ResolveInitialVoiceIndex(IReadOnlyList<VoiceListItem> voices)
    {
        if (voices.Count == 0)
        {
            return -1;
        }

        var savedVoiceId = LoadSelectedVoice();
        if (string.IsNullOrWhiteSpace(savedVoiceId))
        {
            return 0;
        }

        for (var index = 0; index < voices.Count; index++)
        {
            if (string.Equals(voices[index].Id, savedVoiceId, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return 0;
    }

    private static string? LoadSelectedVoice()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                return null;
            }

            var json = File.ReadAllText(SettingsFilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json);
            return settings?.SelectedVoiceId;
        }
        catch
        {
            return null;
        }
    }

    private static void SaveSelectedVoice(string voiceId)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath)!);
            var json = JsonSerializer.Serialize(new AppSettings(voiceId));
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
        }
    }

    private static ITtsEngine CreatePiperEngine()
    {
        return new PiperTtsEngine(InstallLayout.PiperExecutablePath, InstallLayout.VoicesRootPath);
    }

    private sealed record VoiceListItem(string Id, string DisplayName);

    private sealed record AppSettings(string SelectedVoiceId);

    private void DisableForInitialization(string message)
    {
        voiceBindingSource.DataSource = Array.Empty<VoiceListItem>();
        UpdateUiState(TtsPlaybackState.Idle, message);
    }

    private ITtsEngine GetEngine()
    {
        return ttsEngine ?? throw new InvalidOperationException("Piper is still initializing.");
    }
}
