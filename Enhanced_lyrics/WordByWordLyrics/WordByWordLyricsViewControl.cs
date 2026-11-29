using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public class WordByWordLyricsViewControl : UserControl
    {
        private const int HorizontalPadding = 24;
        private const int LineGap = 5;
        private const double MaxConsonantMs = 80.0;
        private const float FeatherHeightRatio = 0.6f; // gradient width as a fraction of line height

        private sealed class WordVisual
        {
            public LyricWord Word;
            public RectangleF Bounds;
            public int Ordinal; // position of the line among the drawn lines
        }

        private WordByWordParsedLyrics _lyrics = new WordByWordParsedLyrics();
        private readonly List<WordVisual> _visualWords = new List<WordVisual>();
        private readonly Dictionary<int, float> _lineTops = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _lineHeights = new Dictionary<int, float>();
        private readonly Dictionary<LyricWord, float[]> _charEdgeCache = new Dictionary<LyricWord, float[]>();
        private TimeSpan _currentPosition;
        private int _currentWordIndex = -1;
        private int _currentLineIndex = -1;
        private float _totalHeight;
        private float _scrollY;
        private bool _layoutDirty = true;
        private bool _animationEnabled = true;
        private string _font = "Lucida Sans";
        private int _fontSize = 10;
        private FontStyle _fontStyle = FontStyle.Regular;
        private StringAlignment _alignment = StringAlignment.Center;
        private Color _activeColor = Color.Black;
        private Font _lyricsFont = new Font("Lucida Sans", 10, FontStyle.Regular);
        private SolidBrush _activeBrush = new SolidBrush(Color.Black);
        private SolidBrush _inactiveBrush = new SolidBrush(Color.Gray);
        private Color _inactiveColor = Color.Gray;
        private static readonly float[] DimAmounts = { 0.70f, 0.65f, 0.50f, 0.35f, 0.20f, 0.15f, 0.10f };
        private readonly SolidBrush[] _dimBrushes = new SolidBrush[DimAmounts.Length];
        private readonly Dictionary<int, int> _lineOrdinals = new Dictionary<int, int>();
        private int _currentOrdinal = -1;
        private StringFormat _textFormat = CreateTextFormat();

        public WordByWordLyricsViewControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            RebuildDimBrushes();
        }

        public void SetLyrics(WordByWordParsedLyrics lyrics)
        {
            _lyrics = lyrics ?? new WordByWordParsedLyrics();
            _charEdgeCache.Clear();
            _currentWordIndex = -1;
            _currentLineIndex = -1;
            _scrollY = 0;
            _layoutDirty = true;
            Invalidate();
        }

        public void SetAnimationEnabled(bool enabled)
        {
            if (_animationEnabled == enabled)
            {
                return;
            }

            _animationEnabled = enabled;
            Invalidate();
        }

        public void SetFontSize(int fontSize, string font, FontStyle fontStyle)
        {
            int clampedSize = Math.Max(8, Math.Min(72, fontSize));
            string fontName = string.IsNullOrWhiteSpace(font) ? _font : font;
            if (_font == fontName && _fontSize == clampedSize && _fontStyle == fontStyle)
            {
                return;
            }

            var newFont = new Font(fontName, clampedSize, fontStyle);
            _lyricsFont.Dispose();
            _lyricsFont = newFont;
            _font = fontName;
            _fontSize = clampedSize;
            _fontStyle = fontStyle;
            _charEdgeCache.Clear();
            _layoutDirty = true;
            Invalidate();
        }

        public void SetLyricsAlignment(StringAlignment alignment)
        {
            if (alignment != StringAlignment.Near &&
                alignment != StringAlignment.Center &&
                alignment != StringAlignment.Far)
            {
                throw new ArgumentOutOfRangeException(nameof(alignment));
            }

            if (_alignment == alignment)
            {
                return;
            }

            _alignment = alignment;
            _layoutDirty = true;
            Invalidate();
        }

        public void SetActiveColor(Color color)
        {
            _activeColor = color;
            _activeBrush.Dispose();
            _activeBrush = new SolidBrush(color);
            Invalidate();
        }

        public void SetInActiveColor(Color color)
        {
            _inactiveColor = color;
            _inactiveBrush.Dispose();
            _inactiveBrush = new SolidBrush(color);
            RebuildDimBrushes();
            Invalidate();
        }

        public void UpdatePosition(TimeSpan position)
        {
            _currentPosition = position;
            int newWordIndex = FindCurrentWordIndex(position);
            int newLineIndex = newWordIndex >= 0
                ? _lyrics.Words[newWordIndex].LineIndex
                : -1;

            if (newLineIndex != _currentLineIndex)
            {
                _currentLineIndex = newLineIndex;
                _layoutDirty = true;
            }

            if (newWordIndex != _currentWordIndex)
            {
                _currentWordIndex = newWordIndex;
                Invalidate();
            }
            else if (_animationEnabled)
            {
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _layoutDirty = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.Clear(BackColor);

            if (_layoutDirty)
            {
                EnsureLayout(graphics);
                _layoutDirty = false;
            }

            _currentOrdinal = _currentLineIndex >= 0 &&
                _lineOrdinals.TryGetValue(_currentLineIndex, out int currentOrdinal)
                ? currentOrdinal
                : -1;

            if (_visualWords.Count == 0)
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

            foreach (WordVisual visual in _visualWords)
            {
                RectangleF bounds = visual.Bounds;
                bounds.Y -= _scrollY;
                if (bounds.Bottom < 0 || bounds.Top > ClientSize.Height)
                {
                    continue;
                }

                DrawWord(graphics, visual.Word, bounds, visual.Ordinal);
            }
        }

        private void DrawWord(Graphics graphics, LyricWord word, RectangleF bounds, int lineOrdinal)
        {
            if (!_lyrics.IsSynchronized)
            {
                graphics.DrawString(word.Text, _lyricsFont, _inactiveBrush, bounds, _textFormat);
                return;
            }

            // Every line except the active one fades out with its distance from it.
            if (word.LineIndex != _currentLineIndex)
            {
                graphics.DrawString(word.Text, _lyricsFont, GetLineBrush(lineOrdinal), bounds, _textFormat);
                return;
            }

            if (!_animationEnabled)
            {
                Brush brush = _currentPosition >= word.StartTime ? _activeBrush : _inactiveBrush;
                graphics.DrawString(word.Text, _lyricsFont, brush, bounds, _textFormat);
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
                graphics.DrawString(word.Text, _lyricsFont, _inactiveBrush, bounds, _textFormat);
                return;
            }

            if (progress >= 1f || bounds.Width < 1f)
            {
                graphics.DrawString(word.Text, _lyricsFont, _activeBrush, bounds, _textFormat);
                return;
            }

            // Soft leading edge: the text is filled with a horizontal gradient that is solid
            // active colour behind the edge, fades to the inactive colour over `feather` pixels,
            // and is inactive ahead of it. The edge travels `feather` px further than the
            // letters (edge = sweep + feather * progress) so it starts fully hidden at
            // progress 0 and has fully cleared the word at progress 1.
            float feather = Math.Max(6f, _lyricsFont.GetHeight(graphics) * FeatherHeightRatio);
            float edge = GetSweepWidth(graphics, word, progress, duration) + feather * progress;

            using (LinearGradientBrush sweepBrush = CreateSweepBrush(bounds, edge, feather))
            {
                graphics.DrawString(word.Text, _lyricsFont, sweepBrush, bounds, _textFormat);
            }
        }

        private LinearGradientBrush CreateSweepBrush(RectangleF bounds, float edge, float feather)
        {
            // The brush spans the word plus `feather` px of margin on both sides, so the
            // ramp [edge - feather, edge] (measured from the word's left) always fits inside it.
            float span = bounds.Width + feather * 2f;
            var brushRect = new RectangleF(bounds.X - feather, bounds.Y, span, bounds.Height);

            float rampStart = Math.Max(0f, Math.Min(1f, edge / span));
            float rampEnd = Math.Max(rampStart, Math.Min(1f, (edge + feather) / span));

            var brush = new LinearGradientBrush(
                brushRect,
                _activeColor,
                _inactiveColor,
                LinearGradientMode.Horizontal);

            brush.InterpolationColors = new ColorBlend(4)
            {
                Colors = new[] { _activeColor, _activeColor, _inactiveColor, _inactiveColor },
                Positions = new[] { 0f, rampStart, rampEnd, 1f }
            };
            return brush;
        }

        // Pixel offset (from the word's left edge) that the sweep has reached.
        // Linear time -> linear pixels cannot follow a held note, so the word's time is
        // split per character: consonants get a short fixed slice and the main vowel
        // takes whatever time is left. A long word therefore lingers on its vowel.
        private float GetSweepWidth(Graphics graphics, LyricWord word, float progress, double durationMs)
        {
            string text = word.Text ?? string.Empty;
            int count = text.TrimEnd().Length; // the trailing space is not part of the visible sweep
            if (count == 0)
            {
                return 0f;
            }

            float[] edges = GetCharEdges(graphics, word);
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
        private float[] GetCharEdges(Graphics graphics, LyricWord word)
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
                    _lyricsFont,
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

        private void EnsureLayout(Graphics graphics)
        {
            _visualWords.Clear();
            _lineTops.Clear();
            _lineHeights.Clear();
            _lineOrdinals.Clear();

            float availableWidth = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            float lineHeight = _lyricsFont.GetHeight(graphics) + 2;
            float y = 0;
            int firstWord = 0;
            int nextOrdinal = 0;

            while (firstWord < _lyrics.Words.Count)
            {
                int lineIndex = _lyrics.Words[firstWord].LineIndex;
                int endWord = firstWord + 1;
                while (endWord < _lyrics.Words.Count &&
                    _lyrics.Words[endWord].LineIndex == lineIndex)
                {
                    endWord++;
                }

                _lineTops[lineIndex] = y;
                int ordinal = nextOrdinal++;
                _lineOrdinals[lineIndex] = ordinal;
                float lineTop = y;
                var row = new List<WordVisual>();
                float rowWidth = 0;

                for (int i = firstWord; i < endWord; i++)
                {
                    LyricWord word = _lyrics.Words[i];
                    float wordWidth = MeasureWord(graphics, word.Text);
                    if (row.Count > 0 && rowWidth + wordWidth > availableWidth)
                    {
                        CommitRow(row, rowWidth, y, lineHeight, availableWidth);
                        y += lineHeight;
                        row = new List<WordVisual>();
                        rowWidth = 0;
                    }

                    row.Add(new WordVisual
                    {
                        Word = word,
                        Ordinal = ordinal,
                        Bounds = new RectangleF(rowWidth, y, wordWidth, lineHeight)
                    });
                    rowWidth += wordWidth;
                }

                if (row.Count > 0)
                {
                    CommitRow(row, rowWidth, y, lineHeight, availableWidth);
                    y += lineHeight;
                }

                _lineHeights[lineIndex] = y - lineTop;
                y += LineGap;
                firstWord = endWord;
            }

            _totalHeight = Math.Max(0, y - LineGap);
            if (_currentLineIndex >= 0 &&
                _lineTops.TryGetValue(_currentLineIndex, out float activeLineTop))
            {
                float activeLineHeight = _lineHeights[_currentLineIndex];
                _scrollY = Math.Max(
                    0,
                    activeLineTop + activeLineHeight / 2f - ClientSize.Height / 2f);
            }
            else
            {
                _scrollY = ClampScroll(_scrollY);
            }
        }

        private void CommitRow(
            List<WordVisual> row,
            float rowWidth,
            float y,
            float lineHeight,
            float availableWidth)
        {
            float alignmentOffset = _alignment == StringAlignment.Center
                ? (availableWidth - rowWidth) / 2f
                : _alignment == StringAlignment.Far ? availableWidth - rowWidth : 0;

            foreach (WordVisual visual in row)
            {
                visual.Bounds = new RectangleF(
                    HorizontalPadding + alignmentOffset + visual.Bounds.X,
                    y,
                    visual.Bounds.Width,
                    lineHeight);
                _visualWords.Add(visual);
            }
        }

        private float MeasureWord(Graphics graphics, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return graphics.MeasureString(text, _lyricsFont, int.MaxValue, _textFormat).Width;
        }

        // Brush for a non-active line: the further from the active line, the closer to the background.
        private Brush GetLineBrush(int lineOrdinal)
        {
            if (_currentOrdinal < 0)
            {
                return _inactiveBrush;
            }

            int distance = Math.Abs(lineOrdinal - _currentOrdinal);
            int brushIndex = Math.Max(0, Math.Min(distance - 1, _dimBrushes.Length - 1));
            return _dimBrushes[brushIndex];
        }

        private void RebuildDimBrushes()
        {
            for (int i = 0; i < DimAmounts.Length; i++)
            {
                _dimBrushes[i]?.Dispose();
                _dimBrushes[i] = new SolidBrush(BlendColors(_inactiveColor, BackColor, DimAmounts[i]));
            }
        }

        private static Color BlendColors(Color foreground, Color background, float visibility)
        {
            visibility = Math.Max(0f, Math.Min(1f, visibility));

            int r = (int)(background.R + (foreground.R - background.R) * visibility);
            int g = (int)(background.G + (foreground.G - background.G) * visibility);
            int b = (int)(background.B + (foreground.B - background.B) * visibility);

            return Color.FromArgb(r, g, b);
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            RebuildDimBrushes();
            Invalidate();
        }

        private int FindCurrentWordIndex(TimeSpan position)
        {
            int currentIndex = -1;
            TimeSpan currentStart = TimeSpan.MinValue;

            for (int i = 0; i < _lyrics.Words.Count; i++)
            {
                TimeSpan startTime = _lyrics.Words[i].StartTime;
                if (startTime <= position && startTime >= currentStart)
                {
                    currentIndex = i;
                    currentStart = startTime;
                }
            }

            return currentIndex;
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
        }

        private static StringFormat CreateTextFormat()
        {
            var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return format;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _lyricsFont.Dispose();
                _activeBrush.Dispose();
                _inactiveBrush.Dispose();
                _textFormat.Dispose();
                foreach (SolidBrush brush in _dimBrushes)
                {
                    brush?.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}