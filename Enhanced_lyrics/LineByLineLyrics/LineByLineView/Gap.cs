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
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class LineByLineLyricsViewControl
    {
        private static readonly TimeSpan MinimubGap = TimeSpan.FromSeconds(3);
        private const float GapDotSize = 10f;
        private const float GapDotSpacing = 8f;
        private const double GapPulseMs = 3600;
        private const double GapLeadInMs = 200;
        private readonly Stopwatch _pulseClock = Stopwatch.StartNew();


        private void InsertGaps()
        {
            var result = new List<LineModel>(_lines.Count + 4);
            TimeSpan? gapStart = null;
            TimeSpan latestEnd = TimeSpan.Zero;
            int previousOrdinal = 0;
            TimeSpan lastStart = TimeSpan.Zero;


            foreach (LineModel line in _lines)
            {
                if (!line.IsBackground)
                {
                    TimeSpan? start = result.Count == 0 ? TimeSpan.Zero : gapStart;
                }
            }
        }


    }
}
