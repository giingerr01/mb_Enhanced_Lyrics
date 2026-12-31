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
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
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
                float y = _tops[i] - _scrollY;
                var rect = new RectangleF(HorizontalPadding, y, width, _heights[i] + LineGap);

                if (y + _heights[i] < 0 || y > ClientSize.Height)
                {
                    continue;
                }

                string text = _lyrics.Lines[i].Text;
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                bool isActive = _lyrics.IsSynchronized && i == _currentIndex;
                if (isActive)
                {
                    graphics.DrawString(text, _activeFont, _activeBrush, rect, _lineFormat);
                }
                else if (_lyrics.IsSynchronized && _currentIndex >= 0)
                {
                    Brush brush;
                    if (!_distanceDimmingEnabled)
                    {
                        brush = _inactiveBrush;
                    }
                    else
                    {
                        int distance = Math.Abs(i - _currentIndex);
                        int brushIndex = i < _currentIndex
                            ? _dimBrushes.Length - 1
                            : Math.Max(0, Math.Min(distance - 1, _dimBrushes.Length - 1));
                        brush = _dimBrushes[brushIndex];
                    }

                    graphics.DrawString(text, _inactiveFont, brush, rect, _lineFormat);
                }
                else
                {
                    graphics.DrawString(text, _inactiveFont, _inactiveBrush, rect, _lineFormat);
                }
            }

            DrawEdgeFades(graphics);
        }

    }
}
