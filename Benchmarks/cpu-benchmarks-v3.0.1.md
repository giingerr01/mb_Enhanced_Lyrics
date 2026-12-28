# Lyrics Plugin CPU Benchmark

**Date:** 2026-12-28
**Status:** Steps 1-4 recorded.

## Step 1: MusicBee idle, plugin disabled

MusicBee was in its out-of-box state: no song was playing and the lyrics plugin was not (my panel) enabled. MusicBee's process CPU time and all of them are in four state sampled for 30 seconds.

1. this the state of the musicbee out box only minmal state fo the musicbee

| Sample | Wall time | CPU time used | Single-core CPU | Machine-normalized CPU | Working set |
|---|---:|---:|---:|---:|---:|
| 1 | 30.01 s | 0.297 s | 0.989% | 0.247% | 83.0 -> 83.0 MB |

## Step 2: Song playing, built-in lyrics panel enabled

In this state i set MusicBee to play a song with its built-in lyrics panel enabled. Again my plugin wasn't enabled.

| Sample | Wall time | CPU time used | Single-core CPU | Machine-normalized CPU | Working set |
|---|---:|---:|---:|---:|---:|
| 1 | 30.02 s | 3.094 s | 10.307% | 2.577% | 94.8 -> 94.8 MB |

## Step 3: MusicBee idle, plugin enabled, window not minimized

In this state no song was playing, the lyrics plugin (my lyrics panel) was enabled, and MusicBee was not minimized. Lyrics-panel was visible.

| Sample | Wall time | CPU time used | Single-core CPU | Machine-normalized CPU | Working set |
|---|---:|---:|---:|---:|---:|
| 1 | 30.01 s | 8.078 s | 26.920% | 6.730% | 96.4 -> 96.1 MB |

## Step 4: Song playing, all panels enabled

this is the final state of musicbee lyrics panel enabled and panel was working at its normal state

| Sample | Wall time | CPU time used | Single-core CPU | Machine-normalized CPU | Working set |
|---|---:|---:|---:|---:|---:|
| 1 | 30.02 s | 4.047 s | 13.482% | 3.371% | 96.1 -> 96.2 MB |

## Environment and method

- Windows; 4 logical processors.
- CPU: i3-4150 dual core, 8GB RAM
- MusicBee process ID: `9796`.
- CPU time and working set were sampled from the MusicBee host process.
- Single-core CPU is `CPU-time delta / wall-time * 100`; machine-normalized CPU is that value divided by 4.


it was a heck of a process to record all these so its not certain to 100% i can gurantee 95% accuracy.
