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
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class LineByLineLyricsViewControl
    {
        private void DrawGapLine(Graphics graphics, int lineIndex)
        {
            float rowHeight = _gapHeights[lineIndex];
            float top = _gapTops[lineIndex] - LineScroll(lineIndex);
            if (top + rowHeight < 0 || top > ClientSize.Height)
            {
                return;
            }

            LyricLine line = _lyrics.Lines[lineIndex];
            LyricLine nextLine = _lyrics.Lines[lineIndex + 1];
            double duration = (nextLine.StartTime - line.StartTime).TotalMilliseconds;
            double elapsed = (_currentPosition - line.StartTime).TotalMilliseconds;
            float progress = (float)Math.Max(0d, Math.Min(1d, elapsed / duration));
            bool active = _currentPosition >= line.StartTime && _currentPosition < nextLine.StartTime;

            float totalWidth = GapDotSize * 3 + GapDotSpacing * 2;
            float availableWidth = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            float x = _lineFormat.Alignment == StringAlignment.Center
                ? HorizontalPadding + (availableWidth - totalWidth) / 2f
                : _lineFormat.Alignment == StringAlignment.Far
                    ? HorizontalPadding + availableWidth - totalWidth
                    : HorizontalPadding;
            float centerY = top + rowHeight / 2f;

            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(_inactiveColor))
            {
                for (int i = 0; i < 3; i++)
                {
                    if (active)
                    {
                        float fill = Math.Max(0f, Math.Min(1f, progress * 3f - i));
                        float visibility = 0.25f + 0.75f * fill;
                        brush.Color = LyricsViewStyle.BlendColors(_activeColor, BackColor, visibility);
                    }
                    else
                    {
                        brush.Color = LyricsViewStyle.BlendColors(_inactiveColor, BackColor, 0.3f);
                    }

                    float centerX = x + i * (GapDotSize + GapDotSpacing) + GapDotSize / 2f;
                    graphics.FillEllipse(
                        brush,
                        centerX - GapDotSize / 2f,
                        centerY - GapDotSize / 2f,
                        GapDotSize,
                        GapDotSize);
                }
            }

            graphics.Restore(state);
        }
    }
}
