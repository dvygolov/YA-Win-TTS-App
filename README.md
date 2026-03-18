# YA-Win-TTS-App

A Windows WinForms text-to-speech app built on Piper.

## Features

- Local Piper playback with streaming audio
- Automatic first-run download of Piper runtime and low English voices
- Voice selection with last-used voice persistence
- Simple WinForms UI for paste-and-play text playback

## Build

```powershell
dotnet build .\YA-Win-TTS-App.csproj -c Release
```

## Run

```powershell
dotnet run --project .\YA-Win-TTS-App.csproj -c Release
```

On first launch the app downloads the Piper Windows runtime and these low English voices into the `Piper` folder next to the executable:

- Alan (GB)
- Southern English Female (GB)
- Amy (US)
- Danny (US)
- Kathleen (US)
- Lessac (US)
- Ryan (US)
