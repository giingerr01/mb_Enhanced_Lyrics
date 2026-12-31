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
    public partial class LineByLineLyricsViewControl
    {
        private void EnsureLayout(Graphics graphics)
        {
            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            int count = _lyrics.Lines.Count;
            _tops = new float[count];
            _heights = new float[count];
            if (_reveal.Length != count)
            {
                _reveal = new float[count];
            }
            if (_revealTarget.Length != count)
            {
                _revealTarget = new float[count];
            }

            _gapRowHeight = _activeFont.GetHeight(graphics);
            for (int i = 0; i < count; i++)
            {
                string text = _lyrics.Lines[i].Text;
                _heights[i] = IsGap(i) ? _gapRowHeight
                    : string.IsNullOrWhiteSpace(text) ? 0f
                    : graphics.MeasureString(text, _activeFont, width, _lineFormat).Height;
            }

            RecomputeTops();
            _scrollY = ClampScroll(_scrollY);
        }

        private float ComputeScrollTarget()
        {
            if (!_lyrics.IsSynchronized || _currentIndex < 0 || _currentIndex >= _tops.Length)
            {
                return ClampScroll(_scrollY);
            }

            return ClampScroll(
                _tops[_currentIndex] + _heights[_currentIndex] / 2f - ClientSize.Height / 2f);
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
        }

        private void RebuildDimBrushes()
        {
            LyricsViewStyle.RebuildDimBrushes(_dimBrushes, DimAmounts, _inactiveColor, BackColor);
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            DisposeBackdropCache();
            if (_inactiveBrush != null)
            {
                RebuildDimBrushes();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _scrollTimer.Stop();
                _scrollTimer.Dispose();
                _activeFont?.Dispose();
                _activeBrush?.Dispose();
                _inactiveBrush?.Dispose();
                _inactiveFont?.Dispose();
                _backdropImage?.Dispose();
                DisposeBackdropCache();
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
