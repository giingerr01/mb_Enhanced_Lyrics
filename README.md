# mb_Enhanced_Lyrics

mb_Enhanced_Lyrics is a MusicBee plugin that displays synchronized lyrics from the currently playing track. The current assembly release is **v2.5.3**; see the [changelog](CHANGELOG.md) for release history.

- **Author:** Aditya Sharma (giingerr01)
- **Project started:** 2026
- **GitHub:** https://github.com/giingerr01/mb_Enhanced_Lyrics

## Preview

![mb_Enhanced_Lyrics preview](Assets/Enhanced_lyrics_preview_fast.gif)

## Features

- Parses standard line-timed LRC and enhanced LRC with word-level timestamps, selecting the matching display automatically.
- Synchronizes lyric lines or individual words with MusicBee playback.
- Offers karaoke sweep and word-by-word animations.
- Shows animated, aligned countdown dots for instrumental gaps identified from explicit lyric end times or blank LRC timestamps.
- Supports lyric metadata and offsets, voice tags, and background vocals, including distance-based dimming for past background lines.
- Provides font family, size and style, active-line color, alignment, and verse-based zigzag alignment settings.
- Adapts the lyrics and settings panels to their corresponding MusicBee skin colors.

## Requirements

- Windows and MusicBee
- .NET Framework 4.8
- Visual Studio or another compatible C# build environment

## Build

1. Open `MB_Enhanced_Lyrics.sln` in Visual Studio.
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

The tree below lists the tracked project files. Generated build output, restored packages, and local-only configuration are omitted.

```text
.
├── .vscode/
│   ├── extensions.json
│   ├── settings.json
│   └── tasks.json
├── Assets/
│   └── Enhanced_lyrics_preview_fast.gif
├── Enhanced_lyrics/
│   ├── LineByLineLyrics/
│   │   ├── Models/
│   │   │   └── LineByLineLyricsModels.cs
│   │   ├── LineByLineView/
│   │   │   ├── Animation.cs
│   │   │   ├── Control.cs
│   │   │   ├── Interaction.cs
│   │   │   ├── Layout.cs
│   │   │   ├── Model.cs
│   │   │   └── Rendering.cs
│   │   └── LineByLineLyricsParser.cs
│   ├── WordByWordLyrics/
│   │   ├── Models/
│   │   │   └── WordByWordLyricsModels.cs
│   │   ├── WordByWordView/
│   │   │   ├── Animation.cs
│   │   │   ├── Control.cs
│   │   │   ├── Gap.cs
│   │   │   ├── Layout.cs
│   │   │   ├── Model.cs
│   │   │   └── Rendering.cs
│   │   └── WordByWordLyricsParser.cs
│   ├── LRCSettings.Designer.cs
│   ├── LRCSettings.cs
│   ├── LRCSettings.resx
│   ├── Logger.cs
│   ├── ModernLyricsPlugins.cs
│   └── SweepLyricsViewControl.cs
├── Properties/
│   └── AssemblyInfo.cs
├── .editorconfig
├── .gitignore
├── app.config
├── CHANGELOG.md
├── FodyWeavers.xml
├── FodyWeavers.xsd
├── LICENSE
├── MB_Enhanced_Lyrics.csproj
├── MB_Enhanced_Lyrics.sln
├── MusicBeeInterface.cs
├── packages.config
└── README.md
```

## License

This project is licensed under the GNU General Public License, version 3 or later. See [LICENSE](LICENSE).
