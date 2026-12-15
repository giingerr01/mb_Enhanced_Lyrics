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
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class WordByWordLyricsViewControl
    {
        private static readonly TimeSpan MinimumGap = TimeSpan.FromSeconds(3);
        private const float GapDotSize = 10f;
        private const float GapDotSpacing = 8f;
        private const double GapPulseMs = 3600;
        private const double GapLeadInMs = 200;

        private readonly Stopwatch _pulseClock = Stopwatch.StartNew();

        // Inserts a countdown row before any lead line that starts 3s+ after
        // everything before it has ended (also covers a long intro).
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
                    if (!start.HasValue && result.Count > 0)
                    {
                        start = FirstBlankBetween(lastStart, line.Start);
                    }

                    if (start.HasValue && start.Value < latestEnd)
                    {
                        start = latestEnd;
                    }

                    if (start.HasValue && line.Start - start.Value >= MinimumGap)
                    {
                        result.Add(new LineModel
                        {
                            IsGap = true,
                            Start = start.Value,
                            End = line.Start,
                            Ordinal = previousOrdinal,
                            Reveal = 0f,
                            RevealTarget = 0f
                        });
                    }

                    previousOrdinal = line.Ordinal;
                }

                result.Add(line);
                gapStart = line.ExplicitEnd;
                if (line.ExplicitEnd.HasValue && line.ExplicitEnd.Value > latestEnd)
                {
                    latestEnd = line.ExplicitEnd.Value;
                }

                lastStart = line.Start;
            }

            _lines.Clear();
            _lines.AddRange(result);
        }

        private TimeSpan? FirstBlankBetween(TimeSpan after, TimeSpan before)
        {
            foreach (TimeSpan timestamp in _lyrics.BlankStamps)
            {
                if (timestamp > after && timestamp < before)
                {
                    return timestamp;
                }
            }

            return null;
        }

        private void DrawGapLine(Graphics graphics, LineModel line, float top)
        {
            float reveal = line.Reveal;

            double totalMs = (line.End - line.Start).TotalMilliseconds;
            double elapsedMs = (_currentPosition - line.Start).TotalMilliseconds;
            float progress = totalMs <= 0
                ? 0f
                : (float)Math.Max(0, Math.Min(1, elapsedMs / totalMs));

            bool playing = line.IsActive &&
                _currentPosition >= line.Start &&
                _currentPosition < line.End;

            float scale = 1f;
            if (playing && _animationEnabled)
            {
                double phase = (_pulseClock.Elapsed.TotalMilliseconds % GapPulseMs) / GapPulseMs;
                double breath = Math.Sin(Math.PI * phase);
                scale = 1f + 0.24f * (float)(breath * breath);
            }

            float totalWidth = GapDotSize * 3 + GapDotSpacing * 2;
            float available = ClientSize.Width - HorizontalPadding * 2;
            StringAlignment alignment = GetRowAlignment(line);
            float x = alignment == StringAlignment.Center
                ? HorizontalPadding + (available - totalWidth) / 2f
                : alignment == StringAlignment.Far
                    ? HorizontalPadding + available - totalWidth
                    : HorizontalPadding;
            float centerY = top + line.Height / 2f;

            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.SetClip(
                new RectangleF(0, top, ClientSize.Width, line.Height * reveal),
                CombineMode.Intersect);

            using (var brush = new SolidBrush(_inactiveColor))
            {
                for (int i = 0; i < 3; i++)
                {
                    if (playing)
                    {
                        float fill = Math.Max(0f, Math.Min(1f, progress * 3f - i));
                        float visibility = 0.25f + 0.75f * fill;
                        brush.Color = LyricsViewStyle.BlendColors(_activeColor, BackColor, visibility * reveal);
                    }
                    else
                    {
                        brush.Color = LyricsViewStyle.BlendColors(_inactiveColor, BackColor, 0.3f * reveal);
                    }

                    float size = GapDotSize * scale;
                    float centerX = x + i * (GapDotSize + GapDotSpacing) + GapDotSize / 2f;
                    graphics.FillEllipse(brush, centerX - size / 2f, centerY - size / 2f, size, size);
                }
            }

            graphics.Restore(state);
        }
    }
}