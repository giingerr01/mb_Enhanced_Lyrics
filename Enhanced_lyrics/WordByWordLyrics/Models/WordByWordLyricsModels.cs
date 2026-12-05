/*
    Copyright (C) 2026 Aditya Sharma (giingerr01)

    This file is part of mb_Enhanced_Lyrics.

    mb_Enhanced_Lyrics is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    mb_Enhanced_Lyrics is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with mb_Enhanced_Lyrics. If not, see <http://www.gnu.org/licenses/>.

*/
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