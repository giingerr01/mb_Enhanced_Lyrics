// SPDX-License-Identifier: Apache-2.0
// Copyright (C) 2026 Aditya Sharma (giingerr01)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MusicBeePlugin
{
    public partial class LyricsViewControl
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(BackColor);

            if (_lyrics.Lines.Count == 0)
            {
                g.DrawString("No Lyrics Available", _inactiveFont, _inactiveBrush, ClientRectangle, _messageFormat);
                return;
            }

            if (_layoutDirty)
            {
                EnsureLayout(g);
                _targetY = ComputeTarget();
                _scrollY = _targetY;
            }

            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            bool synced = _lyrics.IsSynchronized;

            for (int i = 0; i < _lyrics.Lines.Count; i++)
            {
                int distance = Math.Abs(i - _currentIndex);
                int brushIndex = Math.Max(0, Math.Min(distance - 1, _dimBrushes.Length - 1));
                float y = _tops[i] - _scrollY;

                if (y + _heights[i] < 0)
                {
                    continue;
                }

                if (y > ClientSize.Height)
                {
                    break;
                }

                string text = _lyrics.Lines[i].Text;
                if (text.Length == 0)
                {
                    continue;
                }

                bool isActive = synced && i == _currentIndex;
                var rect = new RectangleF(HorizontalPadding, y, width, _heights[i] + LineGap);

                if (isActive)
                {
                    g.DrawString(text, _activeFont, _activeBrush, rect, _lineFormat);
                }
                else if (synced && _currentIndex >= 0)
                {
                    g.DrawString(text, _inactiveFont, _dimBrushes[brushIndex], rect, _lineFormat);
                }
                else
                {
                    g.DrawString(text, _inactiveFont, _inactiveBrush, rect, _lineFormat);
                }
            }
        }
    }
}
