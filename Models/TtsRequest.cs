namespace YAWinTtsApp.Models;

public sealed record TtsRequest(
    string Text,
    string? VoiceId,
    int Rate,
    int Volume);
