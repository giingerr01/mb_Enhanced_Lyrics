using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class WordByWordLyricsViewControl
    {
        // ------------------------------------------------------------------ painting

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.Clear(BackColor);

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

            foreach (LineModel line in _lines)
            {
                float visibleHeight = line.IsBackground ? line.Height * line.Reveal : line.Height;
                if (visibleHeight <= 0.5f)
                {
                    continue;
                }

                float top = line.Top - _scrollY;
                if (top + visibleHeight < 0 || top > ClientSize.Height)
                {
                    continue;
                }

                if (line.IsBackground)
                {
                    DrawBackgroundLine(graphics, line, top);
                }
                else
                {
                    DrawMainLine(graphics, line, top);
                }
            }
        }

        private void DrawMainLine(Graphics graphics, LineModel line, float top)
        {
            if (!_lyrics.IsSynchronized)
            {
                DrawPlain(graphics, line, top, _lyricsFont, _inactiveBrush);
                return;
            }

            if (line.IsActive)
            {
                foreach (WordVisual visual in line.Visuals)
                {
                    var bounds = new RectangleF(visual.X, top + visual.Y, visual.Width, line.LineHeight);
                    DrawWord(
                        graphics,
                        visual.Word,
                        bounds,
                        _lyricsFont,
                        _activeBrush,
                        _inactiveBrush,
                        _activeColor,
                        _inactiveColor);
                }

                return;
            }

            // Every other line fades out with its distance from the active line.
            Brush brush = _focusOrdinal < 0
                ? _inactiveBrush
                : GetDimBrush(Math.Abs(line.Ordinal - _focusOrdinal));
            DrawPlain(graphics, line, top, _lyricsFont, brush);
        }

        // Background vocals: smaller and dimmer, unfolded from the top while Reveal goes 0 -> 1,
        // fading in with it. They sweep with their own timings like any other line.
        private void DrawBackgroundLine(Graphics graphics, LineModel line, float top)
        {
            float reveal = line.Reveal;
            Color activeColor = BlendColors(_activeColor, BackColor, BackgroundActiveVisibility * reveal);
            Color inactiveColor = BlendColors(_inactiveColor, BackColor, BackgroundInactiveVisibility * reveal);

            using (var activeBrush = new SolidBrush(activeColor))
            using (var inactiveBrush = new SolidBrush(inactiveColor))
            {
                GraphicsState state = graphics.Save();
                graphics.SetClip(
                    new RectangleF(0, top, ClientSize.Width, line.Height * reveal),
                    CombineMode.Intersect);

                foreach (WordVisual visual in line.Visuals)
                {
                    var bounds = new RectangleF(visual.X, top + visual.Y, visual.Width, line.LineHeight);
                    DrawWord(
                        graphics,
                        visual.Word,
                        bounds,
                        _backgroundFont,
                        activeBrush,
                        inactiveBrush,
                        activeColor,
                        inactiveColor);
                }

                graphics.Restore(state);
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

        private void DrawWord(
            Graphics graphics,
            LyricWord word,
            RectangleF bounds,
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

            if (progress >= 1f || bounds.Width < 1f)
            {
                graphics.DrawString(word.Text, font, activeBrush, bounds, _textFormat);
                return;
            }

            // Soft leading edge: the text is filled with a horizontal gradient that is solid
            // active colour behind the edge, fades to the inactive colour over `feather` pixels,
            // and is inactive ahead of it. The edge travels `feather` px further than the
            // letters (edge = sweep + feather * progress) so it starts fully hidden at
            // progress 0 and has fully cleared the word at progress 1.
            float feather = Math.Max(6f, font.GetHeight(graphics) * FeatherHeightRatio);
            float edge = GetSweepWidth(graphics, word, progress, duration, font) + feather * progress;

            using (LinearGradientBrush sweepBrush = CreateSweepBrush(bounds, edge, feather, activeColor, inactiveColor))
            {
                graphics.DrawString(word.Text, font, sweepBrush, bounds, _textFormat);
            }
        }

        private static LinearGradientBrush CreateSweepBrush(
            RectangleF bounds,
            float edge,
            float feather,
            Color activeColor,
            Color inactiveColor)
        {
            // The brush spans the word plus `feather` px of margin on both sides, so the
            // ramp [edge - feather, edge] (measured from the word's left) always fits inside it.
            float span = bounds.Width + feather * 2f;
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

        // Pixel offset (from the word's left edge) that the sweep has reached.
        // Linear time -> linear pixels cannot follow a held note, so the word's time is
        // split per character: consonants get a short fixed slice and the main vowel
        // takes whatever time is left. A long word therefore lingers on its vowel.
        private float GetSweepWidth(Graphics graphics, LyricWord word, float progress, double durationMs, Font font)
        {
            string text = word.Text ?? string.Empty;
            int count = text.TrimEnd().Length; // the trailing space is not part of the visible sweep
            if (count == 0)
            {
                return 0f;
            }

            float[] edges = GetCharEdges(graphics, word, font);
            if (progress >= 1f)
            {
                return edges[count];
            }

            // Main vowel = longest vowel run (the first one on ties).
            int runStart = -1, runLength = 0, bestStart = -1, bestLength = 0;
            for (int i = 0; i < count; i++)
            {
                if (IsVowel(text[i]))
                {
                    if (runStart < 0)
                    {
                        runStart = i;
                        runLength = 0;
                    }

                    runLength++;
                    if (runLength > bestLength)
                    {
                        bestStart = runStart;
                        bestLength = runLength;
                    }
                }
                else
                {
                    runStart = -1;
                }
            }

            double evenMs = durationMs / count;
            double consonantMs = Math.Min(MaxConsonantMs, evenMs);
            double nucleusMs = bestLength > 0
                ? (durationMs - consonantMs * (count - bestLength)) / bestLength
                : evenMs;
            if (bestLength == 0)
            {
                consonantMs = evenMs;
            }

            double remaining = progress * durationMs;
            for (int i = 0; i < count; i++)
            {
                bool inNucleus = bestLength > 0 && i >= bestStart && i < bestStart + bestLength;
                double charMs = inNucleus ? nucleusMs : consonantMs;
                if (remaining < charMs || i == count - 1)
                {
                    double fraction = charMs <= 0 ? 1.0 : Math.Min(1.0, remaining / charMs);
                    return edges[i] + (edges[i + 1] - edges[i]) * (float)fraction;
                }

                remaining -= charMs;
            }

            return edges[count];
        }

        // edges[i] = width of the first i characters, measured exactly like the layout does.
        private float[] GetCharEdges(Graphics graphics, LyricWord word, Font font)
        {
            if (_charEdgeCache.TryGetValue(word, out float[] cached))
            {
                return cached;
            }

            string text = word.Text ?? string.Empty;
            var edges = new float[text.Length + 1];
            for (int i = 1; i <= text.Length; i++)
            {
                edges[i] = graphics.MeasureString(
                    text.Substring(0, i),
                    font,
                    int.MaxValue,
                    _textFormat).Width;
            }

            _charEdgeCache[word] = edges;
            return edges;
        }

        private static bool IsVowel(char c)
        {
            return "aeiouy\u00e0\u00e1\u00e2\u00e4\u00e5\u00e8\u00e9\u00ea\u00eb\u00ec\u00ed\u00ee\u00ef\u00f2\u00f3\u00f4\u00f6\u00f9\u00fa\u00fb\u00fc"
                .IndexOf(char.ToLowerInvariant(c)) >= 0;
        }

    }
}
