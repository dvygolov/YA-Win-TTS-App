namespace YAWinTtsApp.Models;

public sealed record TtsVoiceInfo(
    string Id,
    string DisplayName,
    string Culture,
    string Gender,
    bool IsDefault,
    string? Provider = null);
