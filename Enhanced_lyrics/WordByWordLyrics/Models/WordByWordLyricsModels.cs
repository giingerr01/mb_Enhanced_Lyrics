// SPDX-License-Identifier: Apache-2.0
// Copyright (C) 2026 Aditya Sharma (giingerr01)
using System;
using System.Collections.Generic;

namespace MusicBeePlugin
{
    public class LyricWord
    {
        public TimeSpan StartTime { get; set; }
        public bool IsBackground { get; set; }
        public TimeSpan? EndTime { get; set; }
        public bool HasExplicitEnd { get; set; }
        public string Text { get; set; } = string.Empty;
        public int LineIndex { get; set; }
        public string Voice { get; set; } = string.Empty;

    }

    public class WordByWordParsedLyrics
    {
        public Dictionary<string, string> Metadata { get; set; } = new
        Dictionary<string, string>();
        public List<LyricWord> Words { get; set; } = new List<LyricWord>();
        public List<TimeSpan> BlankStamps { get; set; } = new List<TimeSpan>();
        public TimeSpan Offset { get; set; } = TimeSpan.Zero;
        public bool IsSynchronized { get; set; } = true;
    }
}