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
    public partial class LineByLineLyricsViewControl
    {
        private static readonly TimeSpan MinimumGap = TimeSpan.FromSeconds(2);
        private const float GapDotSize = 10f;
        private const float GapDotSpacing = 8f;
        private const double GapPulseMs = 3600;
        private const double RevealTauSeconds = 0.10;

        private readonly Stopwatch _pulseClock = Stopwatch.StartNew();
        // 0 = folded .. 1 = fully open. Only break rows ever leave 0.
        private float[] _reveal = new float[0];
        private float[] _revealTarget = new float[0];
        private float _gapRowHeight;

        private void EnsureGapState()
        {
            int count = _lyrics.Lines.Count;
            if (_reveal.Length == count && _revealTarget.Length == count)
            {
                return;
            }

            _reveal = new float[count];
            _revealTarget = new float[count];
        }

        // A break is an empty timed line lasting MinimumGap or more. This adds one for a
        // long intro and merges runs of empty lines. The caller's lyrics are not modified.
        private static ParsedLyrics AddBreakRows(ParsedLyrics source)
        {
            if (!source.IsSynchronized || source.Lines.Count == 0)
            {
                return source;
            }

            var lines = new List<LyricLine>(source.Lines.Count + 1);
            if (source.Lines[0].StartTime >= MinimumGap)
            {
                lines.Add(new LyricLine { EndTime = source.Lines[0].StartTime });
            }

            foreach (LyricLine line in source.Lines)
            {
                if (lines.Count > 0 &&
                    string.IsNullOrWhiteSpace(line.Text) &&
                    string.IsNullOrWhiteSpace(lines[lines.Count - 1].Text))
                {
                    continue;
                }

                lines.Add(line);
            }

            return new ParsedLyrics
            {
                Metadata = source.Metadata,
                Offset = source.Offset,
                Lines = lines
            };
        }

        private bool IsGap(int index)
        {
            return _lyrics.IsSynchronized &&
                index >= 0 &&
                index + 1 < _lyrics.Lines.Count &&
                string.IsNullOrWhiteSpace(_lyrics.Lines[index].Text) &&
                _lyrics.Lines[index + 1].StartTime - _lyrics.Lines[index].StartTime >= MinimumGap;
        }

        private float RevealGoal(int index)
        {
            return index == _currentIndex && IsGap(index) ? 1f : 0f;
        }

        // Stacks the lines using how far each break row is currently open.
        private void RecomputeTops()
        {
            float y = 0;
            for (int i = 0; i < _tops.Length; i++)
            {
                _tops[i] = y;
                if (IsGap(i))
                {
                    y += (_heights[i] + LineGap) * _reveal[i];
                }
                else if (_heights[i] > 0)
                {
                    y += _heights[i] + LineGap;
                }
            }

            _totalHeight = Math.Max(0, y - LineGap);
        }

        private void DrawGapLine(Graphics graphics, int index)
        {
            float reveal = _reveal[index];
            float top = _tops[index] - LineScroll(index);
            float height = _heights[index];
            if (reveal <= 0.01f || top + height < 0 || top > ClientSize.Height)
            {
                return;
            }

            TimeSpan start = _lyrics.Lines[index].StartTime;
            double totalMs = (_lyrics.Lines[index + 1].StartTime - start).TotalMilliseconds;
            double elapsedMs = (_currentPosition - start).TotalMilliseconds;
            float progress = (float)Math.Max(0, Math.Min(1, elapsedMs / totalMs));

            double phase = (_pulseClock.Elapsed.TotalMilliseconds % GapPulseMs) / GapPulseMs;
            double breath = Math.Sin(Math.PI * phase);
            float size = GapDotSize * (1f + 0.24f * (float)(breath * breath));

            float totalWidth = GapDotSize * 3 + GapDotSpacing * 2;
            float available = ClientSize.Width - HorizontalPadding * 2;
            float x = _lineFormat.Alignment == StringAlignment.Center
                ? HorizontalPadding + (available - totalWidth) / 2f
                : _lineFormat.Alignment == StringAlignment.Far
                    ? HorizontalPadding + available - totalWidth
                    : HorizontalPadding;
            float centerY = top + height / 2f;

            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.SetClip(
                new RectangleF(0, top, ClientSize.Width, height * reveal),
                CombineMode.Intersect);

            using (var brush = new SolidBrush(_activeColor))
            {
                for (int i = 0; i < 3; i++)
                {
                    float fill = Math.Max(0f, Math.Min(1f, progress * 3f - i));
                    float visibility = (0.25f + 0.75f * fill) * reveal;
                    brush.Color = LyricsViewStyle.BlendColors(_activeColor, BackColor, visibility);

                    float centerX = x + i * (GapDotSize + GapDotSpacing) + GapDotSize / 2f;
                    graphics.FillEllipse(brush, centerX - size / 2f, centerY - size / 2f, size, size);
                }
            }

            graphics.Restore(state);
        }
    }
}
