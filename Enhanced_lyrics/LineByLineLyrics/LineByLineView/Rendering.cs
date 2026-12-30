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

            DrawEdgeFades(g);
        }

        private void DrawEdgeFades(Graphics graphics)
        {
            int fadeHeight = Math.Min(50, ClientSize.Height / 4);
            if (fadeHeight < 4 || ClientSize.Width <= 0)
            {
                return;
            }

            float topAmount = Math.Max(0f, Math.Min(1f, _scrollY / fadeHeight));
            float bottomAmount = Math.Max(
                0f,
                Math.Min(1f, (_totalHeight - ClientSize.Height - _scrollY) / fadeHeight));

            DrawEdgeFade(graphics, new Rectangle(0, 0, ClientSize.Width, fadeHeight), topAmount, true);
            DrawEdgeFade(
                graphics,
                new Rectangle(0, ClientSize.Height - fadeHeight, ClientSize.Width, fadeHeight),
                bottomAmount,
                false);
        }

        private void DrawEdgeFade(Graphics graphics, Rectangle bounds, float amount, bool top)
        {
            if (amount <= 0.01f)
            {
                return;
            }

            int middleAlpha = (int)(66f * amount);
            int innerAlpha = (int)(189f * amount);
            int fullAlpha = (int)(255f * amount);
            Color transparent = Color.FromArgb(0, BackColor);
            Color middle = Color.FromArgb(middleAlpha, BackColor);
            Color inner = Color.FromArgb(innerAlpha, BackColor);
            Color opaque = Color.FromArgb(fullAlpha, BackColor);

            using (var brush = new LinearGradientBrush(
                bounds,
                top ? transparent : opaque,
                top ? opaque : transparent,
                LinearGradientMode.Vertical))
            {
                brush.InterpolationColors = new ColorBlend(4)
                {
                    Colors = top
                        ? new[] { transparent, middle, inner, opaque }
                        : new[] { opaque, inner, middle, transparent },
                    Positions = new[] { 0f, 1f / 3f, 2f / 3f, 1f }
                };
                graphics.FillRectangle(brush, bounds);
            }
        }
    }
}
