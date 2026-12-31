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
        public void UpdatePosition(TimeSpan position)
        {
            _currentPosition = position;
            if (!_lyrics.IsSynchronized || _lyrics.Lines.Count == 0)
            {
                return;
            }

            int newIndex = FindLineIndex(position);
            if (HasLongGapAt(position))
            {
                Invalidate();
            }

            if (newIndex != _currentIndex)
            {
                _currentIndex = newIndex;
                _scrollTargetDirty = true;
                _animateScrollTarget = true;
                Invalidate();
            }
        }

        private bool HasLongGapAt(TimeSpan position)
        {
            for (int i = 0; i < _lyrics.Lines.Count - 1; i++)
            {
                if (HasLongGapAfter(i) &&
                    position >= _lyrics.Lines[i].StartTime &&
                    position < _lyrics.Lines[i + 1].StartTime)
                {
                    return true;
                }
            }

            return false;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            DisposeBackdropCache();
            _layoutDirty = true;
            _scrollTargetDirty = true;
            _animateScrollTarget = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!_lyrics.IsSynchronized)
            {
                Focus();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_lyrics.IsSynchronized)
            {
                return;
            }

            float nextScroll = _scrollY - e.Delta / 120f * WheelStep;
            _scrollY = _layoutDirty ? Math.Max(0, nextScroll) : ClampScroll(nextScroll);
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || !_lyrics.IsSynchronized || _lyrics.Lines.Count == 0)
            {
                return;
            }

            if (_layoutDirty)
            {
                using (Graphics graphics = CreateGraphics())
                {
                    EnsureLayout(graphics);
                }

                _layoutDirty = false;
            }

            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            PointF point = new PointF(e.X, e.Y);
            for (int i = 0; i < _lyrics.Lines.Count; i++)
            {
                string text = _lyrics.Lines[i].Text;
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                float y = _tops[i] - LineScroll(i);
                var rect = new RectangleF(HorizontalPadding, y, width, _heights[i] + LineGap);
                if (rect.Contains(point))
                {
                    SeekRequested?.Invoke(_lyrics.Lines[i].StartTime);
                    return;
                }
            }
        }

        private int FindLineIndex(TimeSpan position)
        {
            var lines = _lyrics.Lines;
            int lo = 0, hi = lines.Count - 1, result = -1;

            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                if (lines[mid].StartTime <= position)
                {
                    result = mid;
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return result;
        }
    }
}
