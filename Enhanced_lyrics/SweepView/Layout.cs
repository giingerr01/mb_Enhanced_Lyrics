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
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class SweepLyricsViewControl
    {
        private void EnsureLayout(Graphics graphics)
        {
            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            int count = _lyrics.Lines.Count;
            _tops = new float[count];
            _heights = new float[count];

            float y = 0;
            for (int i = 0; i < count; i++)
            {
                float height = graphics.MeasureString(_lyrics.Lines[i].Text, _activeFont, width, _lineFormat).Height;
                _tops[i] = y;
                _heights[i] = height;
                y += height + LineGap;
            }

            _totalHeight = Math.Max(0, y - LineGap);
            if (_currentIndex >= 0 && _currentIndex < count)
            {
                _scrollY = Math.Max(
                    0,
                    _tops[_currentIndex] + _heights[_currentIndex] / 2f - ClientSize.Height / 2f);
            }
            else
            {
                _scrollY = ClampScroll(_scrollY);
            }
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
        }

        private void RebuildDimBrushes()
        {
            for (int i = 0; i < DimAmounts.Length; i++)
            {
                _dimBrushes[i]?.Dispose();
                _dimBrushes[i] = new SolidBrush(BlendColors(_inactiveColor, BackColor, DimAmounts[i]));
            }
        }

        private static Color BlendColors(Color foreground, Color background, float visibility)
        {
            visibility = Math.Max(0f, Math.Min(1f, visibility));
            int r = (int)(background.R + (foreground.R - background.R) * visibility);
            int g = (int)(background.G + (foreground.G - background.G) * visibility);
            int b = (int)(background.B + (foreground.B - background.B) * visibility);
            return Color.FromArgb(r, g, b);
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (_inactiveBrush != null)
            {
                RebuildDimBrushes();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _activeFont?.Dispose();
                _activeBrush?.Dispose();
                _inactiveBrush?.Dispose();
                _inactiveFont?.Dispose();
                _backdropImage?.Dispose();
                _lineFormat?.Dispose();
                foreach (SolidBrush brush in _dimBrushes)
                {
                    brush?.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
