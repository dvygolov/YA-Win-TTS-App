namespace YAWinTtsApp.Services;

public sealed class TtsStateChangedEventArgs : EventArgs
{
    public TtsStateChangedEventArgs(TtsPlaybackState state, string? message = null)
    {
        State = state;
        Message = message;
    }

    public TtsPlaybackState State { get; }

    public string? Message { get; }
}
