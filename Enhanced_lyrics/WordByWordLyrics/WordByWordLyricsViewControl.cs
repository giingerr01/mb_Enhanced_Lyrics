using System;
using System.Collections.Generic;
using System.Diagnostics;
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

        // Sweep
        private const double MaxConsonantMs = 80.0;
        private const float FeatherHeightRatio = 0.6f; // gradient width as a fraction of line height

        // Background vocals
        private const float BackgroundFontScale = 0.72f;
        private const double BackgroundLeadInMs = 150;   // pop in slightly before the first word
        private const double BackgroundHoldMs = 500;     // stay after the last word, then fold away
        private const float BackgroundActiveVisibility = 0.75f;
        private const float BackgroundInactiveVisibility = 0.5f;

        // Animation speed (exponential easing time constants, in seconds)
        private const double RevealTauSeconds = 0.10;
        private const double ScrollTauSeconds = 0.12;

        private static readonly float[] DimAmounts = { 0.70f, 0.65f, 0.50f, 0.35f, 0.20f, 0.15f, 0.10f };

        private sealed class WordVisual
        {
            public LyricWord Word;
            public float X;      // absolute, includes padding and alignment
            public float Y;      // relative to the top of its line
            public float Width;
        }

        private sealed class LineModel
        {
            public int FirstWord;
            public int EndWord;
            public bool IsBackground;
            public string Voice;
            public int Ordinal;               // index among MAIN lines (background lines share their parent's)
            public TimeSpan Start;
            public TimeSpan End;
            public bool IsActive;             // main lines: lit and sweeping
            public float Reveal = 1f;         // background lines: 0 folded .. 1 fully shown
            public float RevealTarget = 1f;
            public float LineHeight;          // height of one row
            public float Height;              // full height (all rows) at Reveal = 1
            public float Top;                 // current top in content coordinates
            public readonly List<WordVisual> Visuals = new List<WordVisual>();
        }

        private WordByWordParsedLyrics _lyrics = new WordByWordParsedLyrics();
        private readonly List<LineModel> _lines = new List<LineModel>();
        private readonly Dictionary<LyricWord, float[]> _charEdgeCache = new Dictionary<LyricWord, float[]>();

        private TimeSpan _currentPosition;
        private int _focusLine = -1;       // index into _lines of the line the view scrolls to
        private int _focusOrdinal = -1;    // its main-line ordinal, used for the distance fade
        private float _totalHeight;
        private float _scrollY;
        private bool _layoutDirty = true;
        private bool _snapScroll = true;
        private bool _animationEnabled = true;
        private bool _verseBasedAlignment;

        private string _font = "Lucida Sans";
        private int _fontSize = 10;
        private FontStyle _fontStyle = FontStyle.Regular;
        private StringAlignment _alignment = StringAlignment.Center;

        private Color _activeColor = Color.Black;
        private Color _inactiveColor = Color.Gray;
        private Font _lyricsFont = new Font("Lucida Sans", 10, FontStyle.Regular);
        private Font _backgroundFont = new Font("Lucida Sans", 10 * BackgroundFontScale, FontStyle.Regular);
        private SolidBrush _activeBrush = new SolidBrush(Color.Black);
        private SolidBrush _inactiveBrush = new SolidBrush(Color.Gray);
        private readonly SolidBrush[] _dimBrushes = new SolidBrush[DimAmounts.Length];
        private StringFormat _textFormat = CreateTextFormat();

        private readonly Timer _animTimer;
        private readonly Stopwatch _clock = new Stopwatch();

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

            _animTimer = new Timer { Interval = 15 };
            _animTimer.Tick += AnimTimer_Tick;
        }

        // ------------------------------------------------------------------ public API

        public void SetLyrics(WordByWordParsedLyrics lyrics)
        {
            _lyrics = lyrics ?? new WordByWordParsedLyrics();
            _charEdgeCache.Clear();
            BuildLines();
            _focusLine = -1;
            _focusOrdinal = -1;
            _scrollY = 0;
            _layoutDirty = true;
            _snapScroll = true;
            _animTimer.Stop();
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
            var newBackgroundFont = new Font(fontName, Math.Max(7f, clampedSize * BackgroundFontScale), fontStyle);
            _lyricsFont.Dispose();
            _backgroundFont.Dispose();
            _lyricsFont = newFont;
            _backgroundFont = newBackgroundFont;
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

        public void SetVerseBasedAlignment(bool enabled)
        {
            if (_verseBasedAlignment == enabled)
            {
                return;
            }

            _verseBasedAlignment = enabled;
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

            if (!_lyrics.IsSynchronized || _lines.Count == 0)
            {
                return;
            }

            int previousFocus = _focusLine;
            UpdateActivity(position);

            bool animating = false;
            foreach (LineModel line in _lines)
            {
                if (line.IsBackground && Math.Abs(line.Reveal - line.RevealTarget) > 0.005f)
                {
                    animating = true;
                    break;
                }
            }

            if (_focusLine != previousFocus)
            {
                if (!_layoutDirty)
                {
                    // Seeking far away: jump instead of gliding through the whole song.
                    RecomputeTops();
                    float target = ComputeScrollTarget();
                    if (Math.Abs(target - _scrollY) > ClientSize.Height * 2f)
                    {
                        _scrollY = target;
                    }
                }

                animating = true;
            }

            if (animating)
            {
                StartAnimation();
            }

            Invalidate();
        }

        // ------------------------------------------------------------------ model

        // Groups the flat word list into lines. No measuring here, so it works before the first paint.
        private void BuildLines()
        {
            _lines.Clear();
            var words = _lyrics.Words;
            if (words == null)
            {
                return;
            }

            int i = 0;
            int mainOrdinal = -1;
            LineModel lastMain = null;

            while (i < words.Count)
            {
                int lineIndex = words[i].LineIndex;
                int end = i + 1;
                while (end < words.Count && words[end].LineIndex == lineIndex)
                {
                    end++;
                }

                var line = new LineModel
                {
                    FirstWord = i,
                    EndWord = end,
                    IsBackground = words[i].IsBackground && lastMain != null,
                    Voice = words[i].Voice
                };

                TimeSpan start = words[i].StartTime;
                TimeSpan stop = start;
                for (int k = i; k < end; k++)
                {
                    if (words[k].StartTime < start)
                    {
                        start = words[k].StartTime;
                    }

                    TimeSpan wordEnd = words[k].EndTime ?? words[k].StartTime;
                    if (wordEnd > stop)
                    {
                        stop = wordEnd;
                    }
                }

                line.Start = start;
                line.End = stop;

                if (line.IsBackground)
                {
                    line.Ordinal = lastMain.Ordinal;
                    line.Reveal = 0f;
                    line.RevealTarget = 0f;
                }
                else
                {
                    line.Ordinal = ++mainOrdinal;
                    lastMain = line;
                }

                _lines.Add(line);
                i = end;
            }
        }

        // Decides which main lines are lit and which background lines should be showing.
        //  - A main line is active from its first word to its last word, so overlapping lines
        //    (duets) are lit at the same time.
        //  - Between lines, the most recently started main line stays lit.
        //  - A background line shows from just before its first word until shortly after its last.
        private void UpdateActivity(TimeSpan position)
        {
            int sticky = -1;
            TimeSpan stickyStart = TimeSpan.MinValue;
            int focus = -1;

            for (int i = 0; i < _lines.Count; i++)
            {
                LineModel line = _lines[i];

                if (line.IsBackground)
                {
                    bool show = position >= line.Start - TimeSpan.FromMilliseconds(BackgroundLeadInMs) &&
                        position <= line.End + TimeSpan.FromMilliseconds(BackgroundHoldMs);
                    line.RevealTarget = show ? 1f : 0f;
                    if (!_animationEnabled)
                    {
                        line.Reveal = line.RevealTarget;
                    }

                    continue;
                }

                line.IsActive = position >= line.Start && position <= line.End;
                if (line.Start <= position && line.Start >= stickyStart)
                {
                    sticky = i;
                    stickyStart = line.Start;
                }

                if (line.IsActive && focus < 0)
                {
                    focus = i;
                }
            }

            if (focus < 0 && sticky >= 0)
            {
                _lines[sticky].IsActive = true;
                focus = sticky;
            }

            _focusLine = focus;
            _focusOrdinal = focus >= 0 ? _lines[focus].Ordinal : -1;
        }

        // ------------------------------------------------------------------ animation

        private void StartAnimation()
        {
            if (!_animTimer.Enabled)
            {
                _clock.Restart();
                _animTimer.Start();
            }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (_layoutDirty)
            {
                Invalidate(); // layout happens on paint
                return;
            }

            double dt = Math.Min(0.1, _clock.Elapsed.TotalSeconds);
            _clock.Restart();
            bool busy = false;

            float revealStep = 1f - (float)Math.Exp(-dt / RevealTauSeconds);
            foreach (LineModel line in _lines)
            {
                if (!line.IsBackground)
                {
                    continue;
                }

                float diff = line.RevealTarget - line.Reveal;
                if (Math.Abs(diff) < 0.005f)
                {
                    line.Reveal = line.RevealTarget;
                }
                else
                {
                    line.Reveal += diff * revealStep;
                    busy = true;
                }
            }

            RecomputeTops();
            float target = ComputeScrollTarget();
            float scrollDiff = target - _scrollY;
            if (Math.Abs(scrollDiff) < 0.5f)
            {
                _scrollY = target;
            }
            else
            {
                _scrollY += scrollDiff * (1f - (float)Math.Exp(-dt / ScrollTauSeconds));
                busy = true;
            }

            Invalidate();
            if (!busy)
            {
                _animTimer.Stop();
            }
        }

        // Cheap per-frame pass: stack the lines using their current reveal amount.
        private void RecomputeTops()
        {
            float y = 0;
            foreach (LineModel line in _lines)
            {
                line.Top = y;
                y += line.IsBackground
                    ? (line.Height + LineGap) * line.Reveal
                    : line.Height + LineGap;
            }

            _totalHeight = Math.Max(0, y - LineGap);
        }

        private float ComputeScrollTarget()
        {
            if (_focusLine < 0 || _focusLine >= _lines.Count)
            {
                return ClampScroll(_scrollY);
            }

            LineModel line = _lines[_focusLine];
            return Math.Max(0f, line.Top + line.Height / 2f - ClientSize.Height / 2f);
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
        }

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

        // ------------------------------------------------------------------ layout

        // Measures and wraps every line. Only runs when the lyrics, size, font or alignment change;
        // line positions are re-stacked every frame by RecomputeTops.
        private void EnsureLayout(Graphics graphics)
        {
            float availableWidth = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            float mainLineHeight = _lyricsFont.GetHeight(graphics) + 2;
            float backgroundLineHeight = _backgroundFont.GetHeight(graphics) + 2;

            foreach (LineModel line in _lines)
            {
                Font font = line.IsBackground ? _backgroundFont : _lyricsFont;
                float lineHeight = line.IsBackground ? backgroundLineHeight : mainLineHeight;

                line.Visuals.Clear();
                line.LineHeight = lineHeight;

                var row = new List<WordVisual>();
                float rowWidth = 0;
                int rowIndex = 0;
                int i = line.FirstWord;

                while (i < line.EndWord)
                {
                    // Syllable chunks ("al" + "ways ") must stay together: gather chunks up to and
                    // including the first one that ends with a space, and wrap that group as a unit.
                    var chunks = new List<WordVisual>();
                    float chunkWidth = 0;
                    int j = i;
                    while (j < line.EndWord)
                    {
                        LyricWord word = _lyrics.Words[j];
                        float width = MeasureWord(graphics, word.Text, font);
                        chunks.Add(new WordVisual { Word = word, Width = width });
                        chunkWidth += width;
                        j++;

                        if (word.Text.Length > 0 && char.IsWhiteSpace(word.Text[word.Text.Length - 1]))
                        {
                            break;
                        }
                    }

                    if (row.Count > 0 && rowWidth + chunkWidth > availableWidth)
                    {
                        CommitRow(line, row, rowWidth, availableWidth);
                        row = new List<WordVisual>();
                        rowWidth = 0;
                        rowIndex++;
                    }

                    foreach (WordVisual visual in chunks)
                    {
                        visual.X = rowWidth;
                        visual.Y = rowIndex * lineHeight;
                        row.Add(visual);
                        rowWidth += visual.Width;
                    }

                    i = j;
                }

                if (row.Count > 0)
                {
                    CommitRow(line, row, rowWidth, availableWidth);
                    rowIndex++;
                }

                line.Height = rowIndex * lineHeight;
            }
        }

        private void CommitRow(LineModel line, List<WordVisual> row, float rowWidth, float availableWidth)
        {
            StringAlignment alignment = GetRowAlignment(line);
            float alignmentOffset = alignment == StringAlignment.Center
                ? (availableWidth - rowWidth) / 2f
                : alignment == StringAlignment.Far ? availableWidth - rowWidth : 0;

            foreach (WordVisual visual in row)
            {
                visual.X = HorizontalPadding + alignmentOffset + visual.X;
                line.Visuals.Add(visual);
            }
        }

        private StringAlignment GetRowAlignment(LineModel line)
        {
            if (!_verseBasedAlignment)
            {
                return _alignment;
            }

            string voice = line.Voice;
            if (voice != null &&
                voice.Length > 1 &&
                (voice[0] == 'v' || voice[0] == 'V') &&
                int.TryParse(voice.Substring(1), out int verseNumber) &&
                verseNumber > 0)
            {
                return verseNumber % 2 == 1
                    ? StringAlignment.Near
                    : StringAlignment.Far;
            }

            return line.Ordinal % 2 == 0
                ? StringAlignment.Near
                : StringAlignment.Far;
        }

        private float MeasureWord(Graphics graphics, string text, Font font)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return graphics.MeasureString(text, font, int.MaxValue, _textFormat).Width;
        }

        // ------------------------------------------------------------------ colours

        // Brush for a non-active line: the further from the active line, the closer to the background.
        private Brush GetDimBrush(int distance)
        {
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

        // ------------------------------------------------------------------ control plumbing

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _layoutDirty = true;
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            RebuildDimBrushes();
            Invalidate();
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
                _animTimer.Stop();
                _animTimer.Dispose();
                _lyricsFont.Dispose();
                _backgroundFont.Dispose();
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