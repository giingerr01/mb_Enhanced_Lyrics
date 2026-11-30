# MB Modern Lyrics

MB Modern Lyrics is a MusicBee plugin that displays synchronized lyrics from the currently playing track. The current release is **v2.1.5**; see the [changelog](CHANGELOG.md) for release history.

## Preview

![MB Modern Lyrics preview](Assets/Enhanced_lyrics_preview_fast.gif)

## Features

- Parses standard line-timed LRC and enhanced LRC with word-level timestamps, selecting the matching display automatically.
- Synchronizes lyric lines or individual words with MusicBee playback.
- Offers karaoke sweep and word-by-word animations.
- Supports lyric metadata and offsets, voice tags, and background vocals.
- Provides font family, size and style, active-line color, alignment, and verse-based zigzag alignment settings.
- Adapts the lyrics panel to MusicBee's skin colors.

## Requirements

- Windows and MusicBee
- .NET Framework 4.8
- Visual Studio or another compatible C# build environment

## Build

1. Open `MB_Modern_lyrics.sln` in Visual Studio.
2. Restore the NuGet packages listed in `packages.config`.
3. Build the solution in Debug or Release mode.

For local development, the project can copy the built plugin into MusicBee's plugin directory. Create `MusicBee.local.targets` with the directory set to your MusicBee installation:

```xml
<Project>
  <PropertyGroup>
    <MusicBeePluginDir>C:\Program Files\MusicBee\Plugins</MusicBeePluginDir>
  </PropertyGroup>
</Project>
```

## Use

Build the project, install the resulting plugin assembly in MusicBee's Plugins folder, and enable the plugin. The lyrics panel reads lyrics supplied for the currently playing track and displays line- or word-timed lyrics when timestamps are available.

## Project structure

- `Enhanced_lyrics/ModernLyricsPlugins.cs` — plugin entry point, MusicBee integration, and playback synchronization
- `Enhanced_lyrics/LineByLineLyrics/` — standard LRC parser, models, and line-by-line display
- `Enhanced_lyrics/SweepLyricsViewControl.cs` — line-by-line karaoke sweep display
- `Enhanced_lyrics/WordByWordLyrics/` — enhanced LRC parser, models, and word-by-word display
- `Enhanced_lyrics/LRCSettings.cs` — lyrics appearance and animation settings
- `MusicBeeInterface.cs` — MusicBee plugin API definitions
- `MB_Modern_lyrics.csproj` and `MB_Modern_lyrics.sln` — project and solution files

## License

This project is licensed under the Apache License, Version 2.0. See [LICENSE](LICENSE).
