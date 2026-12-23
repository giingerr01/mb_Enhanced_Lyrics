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
    public partial class WordByWordLyricsViewControl
    {

        // its finally fucking time to draw tht lyics

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            if (_artworkBackdropEnabled && _backdropImage != null)
            {
                if (_backdropCache == null)
                {
                    _backdropCache = LyricsBackdrop.CreateBackdrop(_backdropImage, ClientSize, BackColor);
                }

                if (_backdropCache != null)
                {
                    graphics.CompositingMode = CompositingMode.SourceCopy;
                    graphics.DrawImage(
                        _backdropCache,
                        ClientRectangle,
                        0, 0, _backdropCache.Width, _backdropCache.Height,
                        GraphicsUnit.Pixel);
                    graphics.CompositingMode = CompositingMode.SourceOver;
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

            if (_lines.Count == 0)
            {
                using (var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                })
                {
                    graphics.DrawString(
                        "No Lyrics Available",
                        _lyricsFont,
                        _activeBrush,
                        ClientRectangle,
                        format);
                }

                return;
            }

            if (_layoutDirty)
            {
                EnsureLayout(graphics);
                _layoutDirty = false;
                _snapScroll = true;
            }

            RecomputeTops();
            if (_snapScroll)
            {
                _scrollY = ComputeScrollTarget();
                _snapScroll = false;
            }
            try
            {
                Rectangle clip = e.ClipRectangle;
                foreach (LineModel line in _lines)
                {
                    float visibleHeight = line.Folds ? line.Height * line.Reveal : line.Height;
                    if (visibleHeight <= 0.5f)
                    {
                        continue;
                    }

                    float top = line.Top - _scrollY;
                    if (top + visibleHeight < clip.Top || top > clip.Bottom)
                    {
                        continue;
                    }

                    if (line.IsGap)
                    {
                        DrawGapLine(graphics, line, top);
                    }
                    else if (line.IsBackground)
                    {
                        DrawBackgroundLine(graphics, line, top);
                    }
                    else
                    {
                        DrawMainLine(graphics, line, top);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Error while drawing lyrics: " + ex.Message);
            }

            DrawEdgeFades(graphics);
        }

        private void DrawMainLine(Graphics graphics, LineModel line, float top)
        {
            double nowMs = _animationTimeline.Elapsed.TotalMilliseconds;
            LineVisualState visualState = GetLineVisualState(line, nowMs);
            GraphicsState state = graphics.Save();
            ApplyLineScale(graphics, visualState.Scale, top, line.Height);

            try
            {
                if (!_lyrics.IsSynchronized)
                {
                    DrawPlainStyled(
                        graphics,
                        line,
                        top,
                        _lyricsFont,
                        _inactiveColor,
                        visualState.Alpha,
                        visualState.Blur);
                    return;
                }

                if (line.IsActive)
                {
                    using (var activeBrush = new SolidBrush(ApplyOpacity(_activeColor, visualState.Alpha)))
                    using (var inactiveBrush = new SolidBrush(ApplyOpacity(_inactiveColor, visualState.Alpha)))
                    {
                        for (int i = 0; i < line.Visuals.Count; i++)
                        {
                            WordVisual visual = line.Visuals[i];
                            var bounds = new RectangleF(visual.X, top + visual.Y, visual.Width, line.LineHeight);
                            DrawWord(
                                graphics,
                                line,
                                i,
                                visual.Word,
                                bounds,
                                visual.VisibleWidth,
                                _lyricsFont,
                                activeBrush,
                                inactiveBrush,
                                activeBrush.Color,
                                inactiveBrush.Color);
                        }
                    }

                    return;
                }

                // Sung lines stay at maximum dimming; upcoming lines fade with distance.
                Brush brush;
                if (!_distanceDimmingEnabled)
                {
                    brush = _inactiveBrush;
                }
                else if (_focusOrdinal < 0)
                {
                    brush = _inactiveBrush;
                }
                else if (line.Ordinal < _focusOrdinal)
                {
                    brush = _dimBrushes[_dimBrushes.Length - 1];
                }
                else
                {
                    brush = GetDimBrush(Math.Abs(line.Ordinal - _focusOrdinal));
                }
                DrawPlainStyled(
                    graphics,
                    line,
                    top,
                    _lyricsFont,
                    ((SolidBrush)brush).Color,
                    visualState.Alpha,
                    visualState.Blur);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        // Background vocals: smaller and dimmer, unfolded from the top while Reveal goes 0 -> 1,
        // fading in with it. They sweep with their own timings like any other line.
        private void DrawBackgroundLine(Graphics graphics, LineModel line, float top)
        {
            double nowMs = _animationTimeline.Elapsed.TotalMilliseconds;
            LineVisualState visualState = GetLineVisualState(line, nowMs);
            GraphicsState lineState = graphics.Save();
            ApplyLineScale(graphics, visualState.Scale, top, line.Height);

            try
            {
                float reveal = line.Reveal;
                Color activeColor;
                Color inactiveColor;
                if (!_distanceDimmingEnabled)
                {
                    bool isInactive = _focusOrdinal >= 0 &&
                        line.Ordinal != _focusOrdinal &&
                        _currentPosition > line.End;
                    int activeAlpha = (int)(255f * reveal);
                    int inactiveAlpha = (int)(128f * reveal);
                    activeColor = isInactive
                        ? Color.FromArgb(inactiveAlpha, Color.White)
                        : Color.FromArgb(activeAlpha, Color.White);
                    inactiveColor = Color.FromArgb(inactiveAlpha, Color.White);
                }
                else if (_focusOrdinal >= 0 && line.Ordinal != _focusOrdinal && _currentPosition > line.End)
                {
                    int distance = Math.Abs(line.Ordinal - _focusOrdinal);
                    int index = line.Ordinal < _focusOrdinal
                        ? DimAmounts.Length - 1
                        : Math.Max(0, Math.Min(distance - 1, DimAmounts.Length - 1));
                    activeColor = inactiveColor = LyricsViewStyle.BlendColors(
                        _inactiveColor,
                        BackColor,
                        DimAmounts[index] * BackgroundInactiveVisibility * reveal);
                }
                else
                {
                    activeColor = LyricsViewStyle.BlendColors(_activeColor, BackColor, BackgroundActiveVisibility * reveal);
                    inactiveColor = LyricsViewStyle.BlendColors(_inactiveColor, BackColor, BackgroundInactiveVisibility * reveal);
                }

                activeColor = ApplyOpacity(activeColor, visualState.Alpha);
                inactiveColor = ApplyOpacity(inactiveColor, visualState.Alpha);
                using (var activeBrush = new SolidBrush(activeColor))
                using (var inactiveBrush = new SolidBrush(inactiveColor))
                {
                    GraphicsState state = graphics.Save();
                    try
                    {
                        graphics.SetClip(
                            new RectangleF(0, top, ClientSize.Width, line.Height * reveal),
                            CombineMode.Intersect);

                        for (int i = 0; i < line.Visuals.Count; i++)
                        {
                            WordVisual visual = line.Visuals[i];
                            var bounds = new RectangleF(visual.X, top + visual.Y, visual.Width, line.LineHeight);
                            if (visualState.Blur > 0f)
                            {
                                DrawBlurredWord(graphics, visual.Word.Text, _backgroundFont, bounds, inactiveColor, visualState.Blur);
                            }

                            DrawWord(
                                graphics,
                                line,
                                i,
                                visual.Word,
                                bounds,
                                visual.VisibleWidth,
                                _backgroundFont,
                                activeBrush,
                                inactiveBrush,
                                activeColor,
                                inactiveColor);
                        }
                    }
                    finally
                    {
                        graphics.Restore(state);
                    }
                }
            }
            finally
            {
                graphics.Restore(lineState);
            }
        }

        private void DrawPlain(Graphics graphics, LineModel line, float top, Font font, Brush brush)
        {
            foreach (WordVisual visual in line.Visuals)
            {
                var bounds = new RectangleF(visual.X, top + visual.Y, visual.Width, line.LineHeight);
                graphics.DrawString(visual.Word.Text, font, brush, bounds, _textFormat);
            }
        }

        private void DrawPlainStyled(
            Graphics graphics,
            LineModel line,
            float top,
            Font font,
            Color color,
            float alpha,
            float blur)
        {
            if (blur > 0f)
            {
                Color blurColor = LyricsViewStyle.BlendColors(color, BackColor, 0.12f * alpha);
                foreach (WordVisual visual in line.Visuals)
                {
                    var bounds = new RectangleF(visual.X, top + visual.Y, visual.Width, line.LineHeight);
                    DrawBlurredWord(graphics, visual.Word.Text, font, bounds, blurColor, blur);
                }
            }

            using (var brush = new SolidBrush(ApplyOpacity(color, alpha)))
            {
                DrawPlain(graphics, line, top, font, brush);
            }
        }

        private void DrawBlurredWord(
            Graphics graphics,
            string text,
            Font font,
            RectangleF bounds,
            Color color,
            float radius)
        {
            float offset = Math.Max(0.75f, radius * 0.45f);
            using (var brush = new SolidBrush(color))
            {
                graphics.DrawString(text, font, brush, new RectangleF(bounds.X - offset, bounds.Y - offset, bounds.Width, bounds.Height), _textFormat);
                graphics.DrawString(text, font, brush, new RectangleF(bounds.X + offset, bounds.Y - offset, bounds.Width, bounds.Height), _textFormat);
                graphics.DrawString(text, font, brush, new RectangleF(bounds.X - offset, bounds.Y + offset, bounds.Width, bounds.Height), _textFormat);
                graphics.DrawString(text, font, brush, new RectangleF(bounds.X + offset, bounds.Y + offset, bounds.Width, bounds.Height), _textFormat);
            }
        }

        private static Color ApplyOpacity(Color color, float opacity)
        {
            int alpha = (int)Math.Round(color.A * Math.Max(0f, Math.Min(1f, opacity)));
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        private void ApplyLineScale(Graphics graphics, float scale, float top, float height)
        {
            if (Math.Abs(scale - 1f) < 0.001f)
            {
                return;
            }

            float centerX = ClientSize.Width / 2f;
            float centerY = top + height / 2f;
            graphics.TranslateTransform(centerX, centerY);
            graphics.ScaleTransform(scale, scale);
            graphics.TranslateTransform(-centerX, -centerY);
        }



        // all the declarations for thsi functionis here just above it (GetLift)
        private const float MaxLift = 1f;
        private const double LiftRiseMs = 120;
        private const double LiftMinRiseMs = 60;
        private const double LiftFallMs = 60;

        private float GetLift(LyricWord word)
        {
            double sinceStart = (_currentPosition - word.StartTime).TotalMilliseconds;
            if (sinceStart <= 0)
            {
                return 0f;
            }
            TimeSpan endTime = word.EndTime ?? word.StartTime;
            double duration = (endTime - word.StartTime).TotalMilliseconds;
            double sinceEnd = sinceStart - duration;
            if (sinceEnd >= LiftFallMs)
            {
                return 0f;
            }
            double riseMs = Math.Max(LiftMinRiseMs, Math.Min(LiftRiseMs, duration));
            float rise = Smooth(sinceStart / riseMs);
            float fall = sinceEnd <= 0 ? 1f : 1f - Smooth(sinceEnd / LiftFallMs);
            return MaxLift * Math.Min(rise, fall);
        }

        private static float Smooth(double x)
        {
            //this mf "x" is every where, since class 6 and it wont get away💀
            x = Math.Max(0.0, Math.Min(1.0, x));
            return (float)(x * x * (3.0 - 2.0 * x));
        }

        private void DrawWord(
            Graphics graphics,
            LineModel line,
            int wordIndex,
            LyricWord word,
            RectangleF bounds,
            float visibleWidth,
            Font font,
            Brush activeBrush,
            Brush inactiveBrush,
            Color activeColor,
            Color inactiveColor)
        {
            if (!_animationEnabled)
            {
                Brush brush = _currentPosition >= word.StartTime ? activeBrush : inactiveBrush;
                graphics.DrawString(word.Text, font, brush, bounds, _textFormat);
                return;
            }

            float bounce = GetWordBounce(line, wordIndex, _animationTimeline.Elapsed.TotalMilliseconds);
            GraphicsState state = graphics.Save();
            try
            {
                if (Math.Abs(bounce) > 0.001f)
                {
                    float centerX = bounds.X + bounds.Width / 2f;
                    float centerY = bounds.Y + bounds.Height / 2f;
                    float scale = 1f + 0.045f * bounce;
                    graphics.TranslateTransform(centerX, centerY - 5f * bounce);
                    graphics.ScaleTransform(scale, scale);
                    graphics.TranslateTransform(-centerX, -centerY);
                }

                bounds.Y -= GetLift(word);
                DrawWordContent(
                    graphics,
                    word,
                    bounds,
                    visibleWidth,
                    font,
                    activeBrush,
                    inactiveBrush,
                    activeColor,
                    inactiveColor);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private void DrawWordContent(
            Graphics graphics,
            LyricWord word,
            RectangleF bounds,
            float visibleWidth,
            Font font,
            Brush activeBrush,
            Brush inactiveBrush,
            Color activeColor,
            Color inactiveColor)
        {
            TimeSpan endTime = word.EndTime ?? word.StartTime;
            double duration = (endTime - word.StartTime).TotalMilliseconds;
            float progress;
            if (duration <= 0)
            {
                progress = _currentPosition >= word.StartTime ? 1f : 0f;
            }
            else
            {
                progress = (float)((_currentPosition - word.StartTime).TotalMilliseconds / duration);
                progress = Math.Max(0f, Math.Min(1f, progress));
            }

            if (progress <= 0f)
            {
                graphics.DrawString(word.Text, font, inactiveBrush, bounds, _textFormat);
                return;
            }

            if (progress >= 1f || visibleWidth < 1f)
            {
                graphics.DrawString(word.Text, font, activeBrush, bounds, _textFormat);
                return;
            }

            // Start the reveal at the first letter; the feather trails the edge.
            float feather = Math.Max(MinFeather, Math.Min(MaxFeather, visibleWidth * FeatherWidthRatio));
            float edge = feather + progress * visibleWidth;

            using (LinearGradientBrush sweepBrush = CreateSweepBrush(
                bounds,
                visibleWidth,
                edge,
                feather,
                activeColor,
                inactiveColor))
            {
                graphics.DrawString(word.Text, font, sweepBrush, bounds, _textFormat);
            }
        }

        private static LinearGradientBrush CreateSweepBrush(
            RectangleF bounds,
            float visibleWidth,
            float edge,
            float feather,
            Color activeColor,
            Color inactiveColor)
        {
            // The brush spans the visible letters plus `feather` px of margin on both sides, so
            // the ramp [edge - feather, edge] always fits inside it.
            float span = visibleWidth + feather * 2f;
            var brushRect = new RectangleF(bounds.X - feather, bounds.Y, span, bounds.Height);

            float rampStart = Math.Max(0f, Math.Min(1f, edge / span));
            float rampEnd = Math.Max(rampStart, Math.Min(1f, (edge + feather) / span));

            var brush = new LinearGradientBrush(
                brushRect,
                activeColor,
                inactiveColor,
                LinearGradientMode.Horizontal);

            brush.InterpolationColors = new ColorBlend(4)
            {
                Colors = new[] { activeColor, activeColor, inactiveColor, inactiveColor },
                Positions = new[] { 0f, rampStart, rampEnd, 1f }
            };
            return brush;
        }

    }
}
