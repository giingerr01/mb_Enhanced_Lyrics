// SPDX-License-Identifier: Apache-2.0
// Copyright (C) 2026 Aditya Sharma (giingerr01)
using System;
using System.Drawing;

namespace MusicBeePlugin
{
    public partial class LyricsViewControl
    {
        private void EnsureLayout(Graphics g)
        {
            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            int count = _lyrics.Lines.Count;

            _tops = new float[count];
            _heights = new float[count];

            float y = 0;
            for (int i = 0; i < count; i++)
            {
                string text = _lyrics.Lines[i].Text;
                float height = text.Length == 0
                    ? _activeFont.GetHeight(g) * 0.5f
                    : g.MeasureString(text, _activeFont, width, _lineFormat).Height;

                _tops[i] = y;
                _heights[i] = height;
                y += height + LineGap;
            }

            _totalHeight = Math.Max(0, y - LineGap);
            _layoutDirty = false;
        }

        private float MaxScroll()
        {
            return Math.Max(0, _totalHeight - ClientSize.Height);
        }

        private float ClampScroll(float value)
        {
            return Math.Max(-10, Math.Min(MaxScroll(), value));
        }

        private float ComputeTarget()
        {
            if (!_lyrics.IsSynchronized || _tops.Length == 0)
            {
                return ClampScroll(_targetY);
            }

            int i = Math.Max(_currentIndex, 0);
            return ClampScroll(_tops[i] + _heights[i] / 2f - ClientSize.Height / 2f);
        }
    }
}
