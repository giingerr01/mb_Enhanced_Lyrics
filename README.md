# mb_Enhanced_Lyrics
[![CI](https://github.com/giingerr01/mb_Enhanced_Lyrics/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/giingerr01/mb_Enhanced_Lyrics/actions/workflows/ci.yml) [![Release](https://github.com/giingerr01/mb_Enhanced_Lyrics/actions/workflows/release.yml/badge.svg)](https://github.com/giingerr01/mb_Enhanced_Lyrics/actions/workflows/release.yml) [![Latest Release](https://img.shields.io/github/v/release/giingerr01/mb_Enhanced_Lyrics)](https://github.com/giingerr01/mb_Enhanced_Lyrics/releases)

mb_Enhanced_Lyrics is a MusicBee plugin that displays synchronized lyrics from the currently playing track. The project version is **3.0.1**; see the [changelog](CHANGELOG.md) for release notes.

- **Author:** Aditya Sharma (giingerr01)

`LyricsScraper` is a standalone .NET Framework 4.8 class library. Building it produces its own `LyricsScraper.dll` under `LyricsScraper/bin`.

## Repository Structure

<details>
<summary>Full source tree</summary>

```text
.
├── .editorconfig
├── .github
│   └── workflows
│       ├── ci.yml
│       └── release.yml
├── .gitignore
├── .vscode
│   ├── extensions.json
│   ├── settings.json
│   └── tasks.json
├── Assets
│   ├── PreviewFullScreen1.gif
│   ├── PreviewFullScreen2.gif
│   ├── PreviewShort.gif
│   ├── PreviewShort1.gif
│   └── PreviewShort2.gif
├── CHANGELOG.md
├── Enhanced_lyrics
│   ├── LRCSettings.Designer.cs
│   ├── LRCSettings.cs
│   ├── LRCSettings.resx
│   ├── LineByLineLyrics
│   │   ├── LineByLineLyricsParser.cs
│   │   ├── LineByLineView
│   │   │   ├── Animation.cs
│   │   │   ├── Control.cs
│   │   │   ├── EdgeFade.cs
│   │   │   ├── Gap.cs
│   │   │   ├── Interaction.cs
│   │   │   ├── Layout.cs
│   │   │   └── Rendering.cs
│   │   └── Models
│   │       └── LineByLineLyricsModels.cs
│   ├── Logger.cs
│   ├── LyricsBackdrop.cs
│   ├── Plugin
│   │   ├── Plugin.Configuration.cs
│   │   ├── Plugin.ContextMenu.cs
│   │   ├── Plugin.Panel.cs
│   │   └── Plugin.Playback.cs
│   ├── Shared
│   │   └── LyricsViewStyle.cs
│   └── WordByWordLyrics
│       ├── Models
│       │   └── WordByWordLyricsModels.cs
│       ├── WordByWordLyricsParser.cs
│       └── WordByWordView
│           ├── Animation.cs
│           ├── Control.cs
│           ├── EdgeFade.cs
│           ├── Gap.cs
│           ├── Layout.cs
│           ├── Model.cs
│           └── Rendering.cs
├── FodyWeavers.xml
├── FodyWeavers.xsd
├── LICENSE
├── LyricsScraper
│   ├── LyricsScraper.cs
│   ├── LyricsScraper.csproj
│   └── Properties
│       └── AssemblyInfo.cs
├── MB_Enhanced_Lyrics.csproj
├── MB_Enhanced_Lyrics.sln
├── MusicBeeInterface.cs
├── Properties
│   └── AssemblyInfo.cs
├── README.md
├── app.config
├── packages.config
└── scripts
    ├── Package-Release.ps1
    └── Validate-ReleasePackage.ps1
```

</details>

## Preview

<p align="center">
  <img src="Assets/ArtworkBackdropShort.gif" alt="Line-by-line lyrics" width="320">
  <img src="Assets/SettingsPreview.gif" alt="Line-by-line lyrics" width="320">
  <img src="Assets/SkinBackgroundShort.gif" alt="Word-by-word lyrics animation" width="320">
</p>

---

![Full-screen lyrics preview 1](Assets/ArtworkBackDropDemoFullScreen.gif)

---

![Full-screen lyrics preview 2](Assets/SkinColorDemoFullScreen.gif)

## Features

- Parses standard line-timed LRC and enhanced LRC with word-level timestamps, selecting the matching display automatically.
- Synchronizes lyric lines or individual words with MusicBee playback.
- Smoothly scrolls the active line in standard LRC and animates word timing in enhanced LRC.
- Shows rounded countdown dots for line-timed LRC intervals longer than four seconds and instrumental gaps identified from explicit lyric end times or blank LRC timestamps in enhanced lyrics.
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

1. Download [`mb_Enhanced_Lyrics-v3.0.1-win-anycpu.zip`](https://github.com/giingerr01/mb_Enhanced_Lyrics/releases/download/v3.0.1/mb_Enhanced_Lyrics-v3.0.1-win-anycpu.zip) from the [v3.0.1 GitHub release](https://github.com/giingerr01/mb_Enhanced_Lyrics/releases/tag/v3.0.1). Do **not** download GitHub's automatically generated source-code archives; those are not ready-to-install plugins.
2. Extract the ZIP. Copy `mb_Enhanced_Lyrics.dll` into MusicBee's `Plugins` folder.
   - Find the MusicBee installation folder (the folder containing `MusicBee.exe`) and use its `Plugins` subfolder. The exact location varies by installation; the project's local example is `C:\Program Files\MusicBee\Plugins`.
   - The release DLL bundles the Newtonsoft.Json dependency. No separate dependency DLL is required.
3. Restart MusicBee. In MusicBee's plugin manager, confirm **ELRC Lyrics** is enabled. Add/show the **ELRC Lyrics** dockable panel using MusicBee's panel or layout controls.
4. Play a track with lyrics. The plugin reads lyrics supplied by MusicBee, the track's Lyrics tag, or an available sidecar LRC file.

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

The archive is written to `artifacts\mb_Enhanced_Lyrics-v3.0.1-win-anycpu.zip`. It contains the plugin DLL, a `SHA256SUMS.txt` checksum for the DLL, this README, `LICENSE`, and `CHANGELOG.md`; it excludes source code, symbols, and build/development files. The GitHub release also provides a `.sha256` checksum for the ZIP, and GitHub Actions publishes a signed build-provenance attestation for both the ZIP and DLL.

#### Verify a GitHub release

Download the ZIP and its matching `.sha256` asset from the GitHub release. Check the ZIP checksum in PowerShell:

```powershell
$expectedZipHash = ((Get-Content .\mb_Enhanced_Lyrics-v3.0.1-win-anycpu.zip.sha256 -Raw).Trim() -split '\s+')[0]
$actualZipHash = (Get-FileHash .\mb_Enhanced_Lyrics-v3.0.1-win-anycpu.zip -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualZipHash -ne $expectedZipHash) { throw 'The ZIP checksum does not match.' }
```

Then verify that the ZIP was built by this repository's GitHub Actions workflow. Install or update the [GitHub CLI](https://cli.github.com/) and run:

```powershell
gh attestation verify .\mb_Enhanced_Lyrics-v3.0.1-win-anycpu.zip --repo giingerr01/mb_Enhanced_Lyrics --signer-workflow giingerr01/mb_Enhanced_Lyrics/.github/workflows/release.yml
```

After extracting the ZIP, verify the DLL hash against `SHA256SUMS.txt`:

```powershell
$expectedDllHash = ((Get-Content .\SHA256SUMS.txt -Raw).Trim() -split '\s+')[0]
$actualDllHash = (Get-FileHash .\mb_Enhanced_Lyrics.dll -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualDllHash -ne $expectedDllHash) { throw 'The DLL checksum does not match.' }
```

An attestation verifies the artifact's integrity and records which repository workflow produced it; it does not prove that the software is free of bugs or malicious behavior. The checksum detects accidental or unauthorized changes only when compared with a trusted checksum or verified attestation.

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

## License

This project is licensed under the GNU General Public License, version 3 or later. See [LICENSE](LICENSE).
