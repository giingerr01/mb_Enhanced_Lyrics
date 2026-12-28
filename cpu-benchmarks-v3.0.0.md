# Lyrics Plugin CPU Benchmark

**Date:** 2026-12-12  
**Status:** Host-process sample completed; plugin-only attribution not available.

## Summary

MusicBee used a low amount of CPU during the observed sample: the combined 90.05 seconds of sampling averaged **0.074% of the four-logical-processor machine** (or **0.296% of one logical processor**). Its working set stayed between **88.5 and 88.6 MB**.

These are MusicBee process measurements, not measurements of the lyrics plugin alone. The computer-use UI did not expose the custom lyrics panel or confirm playback state, so this run cannot establish how much CPU the plugin uses while actively rendering lyrics.

## Environment and method

- Windows; 4 logical processors.
- Built and copied the current plugin with `dotnet build MB_Enhanced_Lyrics.csproj --no-restore`; build succeeded with 0 warnings and 0 errors.
- MusicBee process ID: `4460`; window title showed the track `get there`.
- Sampled MusicBee's cumulative `TotalProcessorTime` and working set over one 30-second interval and three consecutive 20-second intervals.
- Calculated single-core CPU as `CPU-time delta / wall-time * 100`; machine-normalized CPU is that value divided by 4.

## Measurements

| Sample | Wall time | CPU time used | Single-core CPU | Machine-normalized CPU | Working set |
|---|---:|---:|---:|---:|---:|
| 1 | 30.02 s | 0.094 s | 0.312% | 0.078% | 88.5 -> 88.5 MB |
| 2 | 20.02 s | 0.078 s | 0.390% | 0.098% | 88.5 -> 88.6 MB |
| 3 | 20.00 s | 0.016 s | 0.078% | 0.020% | 88.6 -> 88.6 MB |
| 4 | 20.01 s | 0.078 s | 0.390% | 0.098% | 88.6 -> 88.6 MB |
| **Combined** | **90.05 s** | **0.266 s** | **0.296%** | **0.074%** | **88.5-88.6 MB** |

The low CPU-time increments are quantized by process CPU accounting, so small differences between these short samples should not be over-interpreted. No per-frame latency or percentile measurement was collected.

## What the current code implies

- With no parsed lyrics, `UpdateTimerState()` stops the position timer. `LoadCurrentTrackLyrics()` now calls `UpdateTimerState()` after loading and syncing, so it can start once lyrics are available.
- The timer uses 33 ms for word-by-word lyrics (about 30 updates/second) and 100 ms for line-by-line sweep lyrics (10 updates/second). That is about **67% fewer timer updates** for the sweep view than at 33 ms.
- Each active timer tick calls `SyncPosition()`, which queries MusicBee's playback position and updates the active lyrics view.
- The backdrop is still rendered from `OnPaint`; `LyricsBackdrop.Draw` scales the image and applies its overlay on each paint. If the lyrics panel is visible and repainting frequently, this may be a more relevant cost than the timer callback itself.

These are code-path observations, not CPU measurements attributed to those functions.

## Limits and next benchmark

The MusicBee window title identified a track, but the UI accessibility tree did not expose whether it was playing or whether the lyrics panel was visible. Screenshot capture was unavailable. Consequently, this run is a **MusicBee host baseline under an unverified UI/playback state**, not an active-lyrics benchmark. It also has no plugin-disabled comparison, so the plugin's incremental CPU cost cannot be calculated from these figures.

For a defensible plugin comparison, hold the track, playback state, window layout, and duration constant, then collect repeated samples for:

1. MusicBee with the lyrics panel disabled.
2. The panel visible with synchronized line-by-line lyrics.
3. The panel visible with word-by-word lyrics.
4. A playing track with no lyrics.

Compare host-process CPU deltas across those conditions. Use a managed sampling profiler or ETW call stacks if exact attribution to plugin methods is required.
