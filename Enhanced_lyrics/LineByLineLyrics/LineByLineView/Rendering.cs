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

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class LineByLineLyricsViewControl
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (_artworkBackdropEnabled)
            {
                if (_backdropCache == null)
                {
                    _backdropCache = LyricsBackdrop.CreateBackdrop(_backdropImage, ClientSize, BackColor);
                }

                if (_backdropCache != null)
                {
                    graphics.DrawImageUnscaled(_backdropCache, 0, 0);
                }
                else
                {
                    graphics.Clear(BackColor);
                }
            }
            else
            {
                graphics.Clear(BackColor);
            }

            if (_layoutDirty)
            {
                EnsureLayout(graphics);
                _layoutDirty = false;
            }

            if (_scrollTargetDirty)
            {
                _scrollTargetDirty = false;
                StartScrollAnimation(ComputeScrollTarget(), _animateScrollTarget);
                _animateScrollTarget = false;
            }

            if (_lyrics.Lines.Count == 0)
            {
                graphics.DrawString("No Lyrics Available", _activeFont, _activeBrush, ClientRectangle, _lineFormat);
                return;
            }

            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            for (int i = 0; i < _lyrics.Lines.Count; i++)
            {
                float y = _tops[i] - LineScroll(i);
                var rect = new RectangleF(HorizontalPadding, y, width, _heights[i] + LineGap);

                if (!rect.IntersectsWith(e.ClipRectangle) ||
                    y + _heights[i] < 0 ||
                    y > ClientSize.Height)
                {
                    continue;
                }

                string text = _lyrics.Lines[i].Text;
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                SolidBrush brush = _inactiveBrush;
                if (_distanceDimmingEnabled && _lyrics.IsSynchronized && _currentIndex >= 0 && i != _currentIndex)
                {
                    int distance = Math.Abs(i - _currentIndex);
                    int brushIndex = i < _currentIndex
                        ? _dimBrushes.Length - 1
                        : Math.Max(0, Math.Min(distance - 1, _dimBrushes.Length - 1));
                    brush = _dimBrushes[brushIndex];
                }

                DrawLine(graphics, text, rect, brush.Color, Emphasis(i));
            }

            for (int i = 0; i < _lyrics.Lines.Count - 1; i++)
            {
                var gapRect = new RectangleF(
                    0,
                    _tops[i] - LineScroll(i),
                    ClientSize.Width,
                    _heights[i]);
                if (IsGap(i) && gapRect.IntersectsWith(e.ClipRectangle))
                {
                    DrawGapLine(graphics, i);
                }
            }

            DrawEdgeFades(graphics);
        }

        private void DrawLine(Graphics graphics, string text, RectangleF rect, Color baseColor, float emphasis)
        {
            float inactiveScale = _inactiveFont.Size / _activeFont.Size;
            float scale = inactiveScale + (1f - inactiveScale) * emphasis;

            float anchorX = _lineFormat.Alignment == StringAlignment.Near ? rect.Left
                : _lineFormat.Alignment == StringAlignment.Far ? rect.Right
                : rect.Left + rect.Width / 2f;
            float anchorY = rect.Top + rect.Height / 2f;

            GraphicsState state = graphics.Save();
            graphics.TranslateTransform(anchorX, anchorY);
            graphics.ScaleTransform(scale, scale);
            graphics.TranslateTransform(-anchorX, -anchorY);

            using (var brush = new SolidBrush(Blend(baseColor, _activeColor, emphasis)))
            {
                graphics.DrawString(text, _activeFont, brush, rect, _lineFormat);
            }

            graphics.Restore(state);
        }

    }
}
