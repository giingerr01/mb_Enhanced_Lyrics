# mb_Enhanced_Lyrics

mb_Enhanced_Lyrics is a MusicBee plugin that displays synchronized lyrics from the currently playing track. The project version is **3.0.0**; see the [changelog](CHANGELOG.md) for release notes.

- **Author:** Aditya Sharma (giingerr01)
- **Project started:** 2026
<!-- - **GitHub:** https://github.com/giingerr01/mb_Enhanced_Lyrics -->

## Preview

<p align="center">
  <img src="Assets/PreviewShort1.gif" alt="Lyrics line animation" width="320">
  <img src="Assets/PreviewShort2.gif" alt="Word-by-word lyrics animation" width="320">
</p>

---

![Full Screen1](Assets/PreviewFullScreen1.gif)

---

![Full screen1](Assets/PreviewFullScreen2.gif)

## Features

- Parses standard line-timed LRC and enhanced LRC with word-level timestamps, selecting the matching display automatically.
- Synchronizes lyric lines or individual words with MusicBee playback.
- Offers karaoke sweep and word-by-word animations.
- Shows animated, aligned countdown dots for instrumental gaps identified from explicit lyric end times or blank LRC timestamps.
- Supports lyric metadata and offsets, voice tags, and background vocals, including distance-based dimming for past background lines.
- Provides font family, size and style, active-line color, alignment, and verse-based zigzag alignment settings.
- Uses a softly blurred, vertically flipped, skin-tinted album-art backdrop for lyrics, falling back to the MusicBee panel color when artwork is unavailable.
- Adapts the lyrics and settings panels to their corresponding MusicBee skin colors.

## Installation

### Requirements and compatibility

- MusicBee running on Windows.
- The plugin targets **.NET Framework 4.8**.
- The plugin reports MusicBee API interface version **43** and minimum API revision **57**. The API mapping in `MusicBeeInterface.cs` identifies revision 57 as MusicBee 3.5. This is the declared API floor, not a claim that every MusicBee release or Windows version has been tested. Use a current MusicBee version if possible.
- The project builds as **Any CPU** by default. An x86 configuration also exists, but is not needed for the default build.

The repository does not specify a minimum Windows version or provide an application-tested compatibility matrix. MusicBee and .NET Framework 4.8 must both run on the Windows installation.

### Method A: Install a precompiled release (recommended)

1. Open the project's [GitHub Releases page](https://github.com/giingerr01/mb_Enhanced_Lyrics/releases).
2. Download the asset named like `mb_Enhanced_Lyrics-v2.5.3-win-anycpu.zip`. Do **not** download GitHub's automatically generated `Source code (zip)` or `Source code (tar.gz)` archives; those contain source, not a ready-to-install plugin.
3. Extract the ZIP. Copy `mb_Enhanced_Lyrics.dll` into MusicBee's `Plugins` folder.
   - Find the MusicBee installation folder (the folder containing `MusicBee.exe`) and use its `Plugins` subfolder. The exact location varies by installation; the project's local example is `C:\Program Files\MusicBee\Plugins`.
   - The release DLL bundles the Newtonsoft.Json dependency. No separate dependency DLL is required.
4. Restart MusicBee. In MusicBee's plugin manager, confirm **ELRC Lyrics** is enabled. Add/show the **ELRC Lyrics** dockable panel using MusicBee's panel or layout controls.
5. Play a track with lyrics. The plugin reads lyrics supplied by MusicBee, the track's Lyrics tag, or an available sidecar LRC file.

**Release availability:** no published GitHub Release or downloadable binary was present when this README was updated. Until an asset is published, use Method B to build the DLL. The packaging script below creates the named ZIP for a maintainer to attach to a GitHub Release.

### Method B: Build from source

This method is intended for developers. On Windows, install Visual Studio (or Visual Studio Build Tools) with MSBuild and the **.NET desktop development** workload, the **.NET Framework 4.8 Developer Pack/targeting pack**, and the NuGet CLI. Alternatively, open the solution in Visual Studio and allow it to restore the `packages.config` dependencies.

From PowerShell:

```powershell
git clone https://github.com/giingerr01/mb_Enhanced_Lyrics.git
Set-Location .\mb_Enhanced_Lyrics
nuget restore .\MB_Enhanced_Lyrics.sln
dotnet msbuild .\MB_Enhanced_Lyrics.csproj /t:Build /p:Configuration=Release /p:Platform=AnyCPU /p:CopyPluginToMusicBee=false /verbosity:minimal
```

The verified Release output is:

```text
bin\Release\mb_Enhanced_Lyrics.dll
```

The `CopyPluginToMusicBee=false` property prevents the optional local deployment target from requiring a developer-specific MusicBee path. The assembly is the installable plugin; the Release build embeds Newtonsoft.Json using Costura. The generated `.pdb` and `.dll.config` files are not needed for a normal plugin installation.

To package the already-built Release assembly and the accompanying project documentation into a binary-only ZIP, run:

```powershell
.\scripts\Package-Release.ps1
```

The archive is written to `artifacts\mb_Enhanced_Lyrics-v2.5.3-win-anycpu.zip`. It contains the plugin DLL, this README, `LICENSE`, and `CHANGELOG.md`; it excludes source code, symbols, and build/development files. Review the changelog and artifact version before publishing a release.

For local development only, the project can copy a build into MusicBee's plugin directory. Create `MusicBee.local.targets` with your own installation path:

```xml
<Project>
  <PropertyGroup>
    <MusicBeePluginDir>C:\Program Files\MusicBee\Plugins</MusicBeePluginDir>
  </PropertyGroup>
</Project>
```

Do not commit this machine-specific file. The build commands above explicitly disable this copy step.

### Configure, confirm, and uninstall

- Configure the plugin through MusicBee's plugin configuration UI. By default, lyrics use a dark, artwork-backed palette with fully opaque white active text and uniformly 50%-opacity white inactive text. Enable **Use custom panel settings** to restore the skin-colored, artwork-free background and distance-based dimming; **Custom view settings...** opens the custom highlight-color and animation options. Font and alignment remain in the main panel. Settings are saved automatically.
- To confirm it loaded, check that **ELRC Lyrics** is listed and enabled in MusicBee's plugin manager, then show its dockable panel while a track is playing.
- To uninstall, close MusicBee and remove `mb_Enhanced_Lyrics.dll` from the MusicBee `Plugins` folder, then restart MusicBee. Plugin settings are stored under the path MusicBee provides for persistent plugin storage, in the `LrcSettings` subfolder; remove that folder only if you also want to reset the saved settings and log.

### Troubleshooting

- **Plugin is missing from MusicBee:** confirm the DLL is directly inside the correct `Plugins` folder (not nested in the extracted ZIP folder), check that the installed MusicBee meets the declared API requirement, and restart MusicBee after copying.
- **Plugin fails to load or reports an assembly error:** use the DLL from the packaged Release ZIP, not a Debug or stale build. The Release build embeds Newtonsoft.Json; do not download a separate copy from an unofficial source. Developers should restore NuGet packages and rebuild with the commands above.
- **Panel appears empty:** the plugin displays lyrics provided by MusicBee, lyrics in the track's Lyrics tag, or a sidecar LRC file; it does not fetch lyrics from an online service. Confirm the track has lyrics and that the panel is open.
- **Settings or runtime errors:** the plugin writes `LrcSettingsLog.log` inside `LrcSettings` under MusicBee's persistent plugin storage path. The exact parent path is supplied by MusicBee and can vary by installation.
- **Build reports missing package files:** run `nuget restore .\MB_Enhanced_Lyrics.sln` from the repository root, then retry the Release build.

## CI and publishing a release

The CI workflow runs on pushes to `main` and pull requests targeting `main`. It restores the solution's NuGet packages, rebuilds the Any CPU Release configuration, runs any additional tracked test projects, creates the release ZIP, and validates its contents and embedded dependencies. This repository currently has no tracked test project, so the test step reports that it is skipping tests. Successful CI runs make the ZIP available as a short-lived workflow artifact; they do not publish a GitHub Release.

To publish a release:

1. Update `AssemblyVersion` and `AssemblyFileVersion` in `Properties/AssemblyInfo.cs`, and keep the plugin version in `Enhanced_lyrics/Plugin/Plugin.Configuration.cs` consistent.
2. Add a matching `## [MAJOR.MINOR.PATCH] - YYYY-MM-DD` entry to `CHANGELOG.md`.
3. Merge the changes into `main`, then create and push a matching semantic-version tag. For example:

   ```powershell
   git tag v3.0.0
   git push origin v3.0.0
   ```

The release workflow runs only for `v*` tags. It checks that the tag matches the compiled assembly version and a changelog section, builds and validates the package, then creates a GitHub Release with the ZIP attached and release notes taken from that changelog section. The publishing job alone receives `contents: write`; no manually configured secret is required.

To check results, open the repository's **Actions** tab and select the CI or Release run. Inspect failed job logs for errors; successful CI ZIPs are available under that run's **Artifacts** section for seven days. A successful Release run links to the published GitHub Release and its downloadable asset. Pushing a version tag is the action that triggers publication, so review the tag and release notes before pushing it.

## Project structure

The tree below lists the tracked project files. Generated build output, restored packages, and local-only configuration are
don't get creeped out why this tree view is here it just for, someone want to contribute they can have a broad idea where everything is.

```text
.
├── .github/
│   └── workflows/
│       ├── ci.yml
│       └── release.yml
├── .vscode/
│   ├── extensions.json
│   ├── settings.json
│   └── tasks.json
├── Assets/
│   ├── Animation.gif
│   ├── Animation2.gif
│   ├── Preview.png
│   └── Preview1.png
├── Enhanced_lyrics/
│   ├── AdvanceSettings.Designer.cs
│   ├── AdvanceSettings.cs
│   ├── AdvanceSettings.resx
│   ├── LineByLineLyrics/
│   │   ├── LineByLineView/
│   │   │   ├── Animation.cs
│   │   │   ├── Control.cs
│   │   │   ├── Gap.cs
│   │   │   ├── Interaction.cs
│   │   │   ├── Layout.cs
│   │   │   ├── Model.cs
│   │   │   └── Rendering.cs
│   │   ├── Models/
│   │   │   └── LineByLineLyricsModels.cs
│   │   └── LineByLineLyricsParser.cs
│   ├── LRCSettings.Designer.cs
│   ├── LRCSettings.cs
│   ├── LRCSettings.resx
│   ├── Logger.cs
│   ├── LyricsBackdrop.cs
│   ├── Plugin/
│   │   ├── Plugin.Configuration.cs
│   │   ├── Plugin.ContextMenu.cs
│   │   ├── Plugin.Panel.cs
│   │   └── Plugin.Playback.cs
│   ├── SweepView/
│   │   ├── Control.cs
│   │   ├── Interaction.cs
│   │   ├── Layout.cs
│   │   └── Rendering.cs
│   └── WordByWordLyrics/
│       ├── Models/
│       │   └── WordByWordLyricsModels.cs
│       ├── WordByWordView/
│       │   ├── Animation.cs
│       │   ├── Control.cs
│       │   ├── Gap.cs
│       │   ├── Layout.cs
│       │   ├── Model.cs
│       │   └── Rendering.cs
│       └── WordByWordLyricsParser.cs
├── Properties/
│   └── AssemblyInfo.cs
├── scripts/
│   ├── Package-Release.ps1
│   └── Validate-ReleasePackage.ps1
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
