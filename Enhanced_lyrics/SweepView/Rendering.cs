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
    public partial class SweepLyricsViewControl
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (_artworkBackdropEnabled)
            {
                LyricsBackdrop.Draw(graphics, ClientRectangle, _backdropImage, BackColor);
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
                    DrawSweepingLine(graphics, text, rect, i);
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
        }

        private void DrawSweepingLine(Graphics graphics, string text, RectangleF rect, int lineIndex)
        {
            if (!_animationEnabled)
            {
                graphics.DrawString(text, _activeFont, _activeBrush, rect, _lineFormat);
                return;
            }

            var line = _lyrics.Lines[lineIndex];
            double totalMs = (line.EndTime - line.StartTime).TotalMilliseconds;
            if (totalMs <= 0)
            {
                totalMs = 1;
            }

            double elapsedMs = (_currentPosition - line.StartTime).TotalMilliseconds;
            float progress = Math.Max(0f, Math.Min(1f, (float)(elapsedMs / totalMs)));

            graphics.DrawString(text, _activeFont, _inactiveBrush, rect, _lineFormat);
            if (progress > 0f)
            {
                RectangleF sweepRect = new RectangleF(
                    rect.X,
                    rect.Y,
                    rect.Width * progress,
                    rect.Height);
                GraphicsState state = graphics.Save();
                graphics.SetClip(sweepRect, CombineMode.Intersect);
                graphics.DrawString(text, _activeFont, _activeBrush, rect, _lineFormat);
                graphics.Restore(state);
            }
        }
    }
}
