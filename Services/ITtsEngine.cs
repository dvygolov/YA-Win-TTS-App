using YAWinTtsApp.Models;

namespace YAWinTtsApp.Services;

public interface ITtsEngine : IDisposable
{
    event EventHandler<TtsStateChangedEventArgs>? StateChanged;

    IReadOnlyList<TtsVoiceInfo> GetVoices();

    Task SpeakAsync(TtsRequest request);

    void Pause();

    void Resume();

    void Stop();

    TtsPlaybackState PlaybackState { get; }
}
