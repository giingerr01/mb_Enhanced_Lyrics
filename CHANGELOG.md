# Changelog

All notable changes to the mb_Enhanced_Lyrics plugin will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [3.0.1] - 2026-12-27

### Added
- Added SHA-256 checksums and signed GitHub Actions build provenance for release downloads.

## [3.0.0] - 2026-12-12

### Added
- Added a blurred, flipped album-art backdrop for lyrics, with skin-tinted coloring and a panel-color fallback.
- Logged and skipped artwork loading errors, including `PathTooLongException`, while trying the remaining artwork sources; this handling was introduced in [commit `7028cba`](https://github.com/giingerr01/mb_Enhanced_Lyrics/commit/7028cbaaa7c2345a9cfcabff6c09cc1da56fc117).
- Added configurable lyric alignment and verse-based zigzag alignment.

### Changed
- Refined lyric rendering, word layout, and visual effects, including edge fades.
- Improved rendering performance and playback-aware lyric update handling.

## [2.5.3] - 2026-12-03

### Added
- Added copying the current track's lyrics and seeking to a lyric position from the panel.

### Changed
- Refined lyric rendering and animation behavior, and improved MusicBee skin color handling.

### Fixed
- Improved handling and logging of errors when retrieving skin colors.

## [2.5.0] - 2026-12-03

### Changed
- Refined word-by-word sweep rendering, reveal behavior, and lyric line spacing.
- Ensured lyric loading and position updates are marshalled to the UI thread.
- Updated the project license information to GNU General Public License version 3 or later and added copyright information.
- Added the enhanced-lyrics preview GIF asset.

### Removed
- 

### Fixed
- Prevented concurrent lyric updates from modifying the word-line collection during painting.

## [2.1.5] - 2026-11-30

### Changed
- Updated the plugin version metadata and assembly revision to 2.1.5.

## [2.1.0] - 2026-11-30

### Changed
- Improved word-timestamp recognition and assignment of lyric word end times.
- Refined word-by-word sweep rendering and visible-width calculations.
- Clarified the plugin version and description.

## [2.0.0] - 2026-11-30

### Added
- Added automatic selection between line-by-line LRC and word-by-word ELRC parsing and display.
- Added word-level playback synchronization and an optional word-by-word animation.
- Added voice-tag and background-vocal support, including distinct background-vocal rendering.
- Added verse-based zigzag alignment for word-by-word lyrics.

### Changed
- Expanded lyric appearance settings for font family, size, style, highlight color, alignment, and animation.
- Improved text rendering, inactive-line dimming, and karaoke sweep behavior.
- Improved font selection and disposal, and ensured lyric colors update when the background changes.
- Improved mouse-wheel scrolling and focus behavior, and prevented the scroll position from going below zero.
- Improved panel and brush cleanup and corrected sweep rendering.
- Removed the obsolete `CSharpDll.sln`; `MB_Enhanced_Lyrics.sln` remains the project solution.

## [1.3.0] - 2026-11-19

### Added
- Added an optional pseudo-karaoke sweep animation for the active lyric line, with a setting to enable or disable it.
- Used word-level ELRC timestamps to synchronize sweep progress when available.

### Changed
- Improved inactive-line dimming and text rendering for clearer lyrics.
- Refined sweep drawing, animation handling, and settings layout, including the font preview.

### Fixed
- Prevented the lyrics scroll position from going below zero.
- Improved font selection and disposal, and ensured lyric colors update when the background changes.
- Corrected sweep rendering and inactive-line brush management.

## [1.2.0] - 2026-11-17

### Added
- Added a settings panel for font family, size, style, active-line color, and alignment.
- Added persistent storage for lyric appearance settings.
- Added line-by-line LRC display with active-line highlighting, scrolling, and alignment options.
- Added sidecar `.lrc` loading and parser support for metadata tags, offsets, repeated timestamps, and vocal-tag removal.

### Changed
- Improved playback synchronization, scroll positioning, and integration with MusicBee skin colors.
- Improved rendering quality and clarified the plugin and settings-panel labels.

### Fixed
- Corrected alignment selection behavior and settings validation and save handling.
- Improved panel creation and cleanup so the current track loads correctly.

## [1.1.1] - 2026-11-15

### Added
- Added a MusicBee dockable lyrics panel with line-by-line LRC display and playback synchronization.
- Added scrolling and handling for unsynchronized lyrics.

### Changed
- Improved LRC parsing, panel layout, and MusicBee plugin integration.

## [1.0.0] - 2026-11-14

### Added
- Added LRC parsing with lyric models, metadata and offset handling, and word-level timestamp support.
- Added the initial MusicBee plugin structure and build documentation.
