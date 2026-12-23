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
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class WordByWordLyricsViewControl : UserControl
    {
        private const int HorizontalPadding = 24;
        private const int LineGap = 5;

        // Sweep: soft edge width is 30% of the chunk's width, kept between 4 and 16 px

        private const float FeatherWidthRatio = 0.6f;
        private const float MinFeather = 4f;
        private const float MaxFeather = 16f;

        // Background vocals
        private const float BackgroundFontScale = 0.72f;
        private const double BackgroundLeadInMs = 150;   // pop in slightly before the first word
        private const double BackgroundHoldMs = 500;     // stay after the last word, then fold away
        private const float BackgroundActiveVisibility = 0.75f;
        private const float BackgroundInactiveVisibility = 0.5f;

        // Animation speed (exponential easing time constants, in seconds)
        private const double RevealTauSeconds = 0.10;
        private const double ScrollTauSeconds = 0.12;

        private static readonly float[] DimAmounts = { 0.70f, 0.35f, 0.10f };

        private sealed class WordVisual
        {
            public LyricWord Word;
            public float X;      // absolute, includes padding and alignment
            public float Y;      // relative to the top of its line
            public float Width;
            public float VisibleWidth; // width without the trailing space; the sweep runs across this
        }

        private struct LineVisualState
        {
            public float Scale;
            public float Alpha;
            public float Blur;
        }

        private sealed class LineModel
        {
            public int FirstWord;
            public int EndWord;
            public bool IsBackground;
            public bool IsGap;                // synthetic instrumental countdown row
            public bool Folds { get { return IsBackground || IsGap; } }
            public string Voice;
            public int Ordinal;               // index among MAIN lines (background lines share their parent's)
            public TimeSpan Start;
            public TimeSpan End;
            public TimeSpan? ExplicitEnd;
            public bool IsActive;             // main lines: lit and sweeping
            public float Reveal = 1f;         // background lines: 0 folded .. 1 fully shown
            public float RevealTarget = 1f;
            public float ScaleFrom = 1f;
            public float ScaleTarget = 1f;
            public float AlphaFrom = 1f;
            public float AlphaTarget = 1f;
            public float BlurFrom;
            public float BlurTarget;
            public double VisualTransitionStartedMs;
            public double VisualTransitionDurationMs;
            public double BounceStartedMs;
            public bool HasBounceStarted;
            public float LineHeight;          // height of one row
            public float Height;              // full height (all rows) at Reveal = 1
            public float Top;                 // current top in content coordinates
            public readonly List<WordVisual> Visuals = new List<WordVisual>();

        }

        private WordByWordParsedLyrics _lyrics = new WordByWordParsedLyrics();
        private readonly List<LineModel> _lines = new List<LineModel>();
        private float[] _wordWidths;
        private float[] _wordVisibleWidths;
        private TimeSpan _currentPosition;
        private int _focusLine = -1;       // index into _lines of the line the view scrolls to
        private int _focusOrdinal = -1;    // its main-line ordinal, used for the distance fade

        private const double SeekJumpMs = 1500;
        private TimeSpan _lastActivityPosition;
        private float _totalHeight;
        private float _scrollY;
        private bool _layoutDirty = true;
        private bool _snapScroll = true;
        private bool _animationEnabled = true;
        private bool _distanceDimmingEnabled = true;
        private bool _artworkBackdropEnabled = true;
        private bool _verseBasedAlignment;

        private const int EdgeFadeHeight = 50;
        //                                  ^
        //bttom and top fade height value   |
        //
        private Bitmap _fadeTop;
        private Bitmap _fadeBottom;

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
        private Bitmap _backdropImage;
        private readonly SolidBrush[] _dimBrushes = new SolidBrush[DimAmounts.Length];
        private StringFormat _textFormat = CreateTextFormat();

        private readonly Timer _animTimer;
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly Stopwatch _animationTimeline = Stopwatch.StartNew();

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

        public event Action<TimeSpan> SeekRequested;

        // public API

        public void SetBackdropImage(Image image)
        {
            if (InvokeRequired)
            {
                Invoke((Action)(() => SetBackdropImage(image)));
                return;
            }

            //TODO: add a exception safety for curroption images
            Bitmap replacement = image == null ? null : new Bitmap(image);
            _backdropImage?.Dispose();
            _backdropImage = replacement;
            DisposeBackdropCache();
            Invalidate();
        }

        private Bitmap _backdropCache;

        private void DisposeBackdropCache()
        {
            _backdropCache?.Dispose();
            _backdropCache = null;
            _fadeBottom?.Dispose();
            _fadeBottom = null;
            _fadeTop?.Dispose();
            _fadeTop = null;
        }

        public void SetArtworkBackdropEnabled(bool enabled)
        {
            if (_artworkBackdropEnabled == enabled)
            {
                return;
            }

            _artworkBackdropEnabled = enabled;
            DisposeBackdropCache();
            Invalidate();
        }

        public void SetLyrics(WordByWordParsedLyrics lyrics)
        {
            if (InvokeRequired)
            {
                Invoke((Action)(() => SetLyrics(lyrics)));
                return;
            }

            _lyrics = lyrics ?? new WordByWordParsedLyrics();
            BuildLines();
            _focusLine = -1;
            _focusOrdinal = -1;
            _scrollY = 0;
            _layoutDirty = true;
            _wordWidths = null;
            _wordVisibleWidths = null;
            _snapScroll = true;
            _animTimer.Stop();
            if (UpdateLineVisualTargets(_animationTimeline.Elapsed.TotalMilliseconds))
            {
                StartAnimation();
            }
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || !_lyrics.IsSynchronized || _lines.Count == 0)
            {
                return;
            }

            PrepareHitTestLayout();
            PointF point = new PointF(e.X, e.Y);
            foreach (LineModel line in _lines)
            {
                float visibleHeight = line.Folds ? line.Height * line.Reveal : line.Height;
                float top = line.Top - _scrollY;
                if (visibleHeight <= 0.5f || point.Y < top || point.Y >= top + visibleHeight)
                {
                    continue;
                }

                foreach (WordVisual visual in line.Visuals)
                {
                    var bounds = new RectangleF(visual.X, top + visual.Y, visual.Width, line.LineHeight);
                    if (bounds.Contains(point))
                    {
                        SeekRequested?.Invoke(visual.Word.StartTime);
                        return;
                    }
                }
            }
        }

        private void PrepareHitTestLayout()
        {
            if (_layoutDirty)
            {
                using (Graphics graphics = CreateGraphics())
                {
                    EnsureLayout(graphics);
                }

                _layoutDirty = false;
                _snapScroll = true;
            }

            RecomputeTops();
            if (_snapScroll)
            {
                _scrollY = ComputeScrollTarget();
                _snapScroll = false;
            }
        }

        public void SetAnimationEnabled(bool enabled)
        {
            if (_animationEnabled == enabled)
            {
                return;
            }

            _animationEnabled = enabled;
            bool animationChanged = false;
            if (enabled)
            {
                foreach (LineModel line in _lines)
                {
                    line.ScaleFrom = line.ScaleTarget = 1f;
                    line.AlphaFrom = line.AlphaTarget = 1f;
                    line.BlurFrom = line.BlurTarget = 0f;
                }
            }

            if (_lyrics.IsSynchronized && _lines.Count > 0)
            {
                animationChanged = UpdateActivity(_currentPosition);
            }
            else if (_lines.Count > 0)
            {
                animationChanged = UpdateLineVisualTargets(_animationTimeline.Elapsed.TotalMilliseconds);
            }

            if (enabled && animationChanged)
            {
                StartAnimation();
            }

            Invalidate();
        }

        public void SetDistanceDimmingEnabled(bool enabled)
        {
            if (_distanceDimmingEnabled == enabled)
            {
                return;
            }

            _distanceDimmingEnabled = enabled;
            if (_lyrics.IsSynchronized && _lines.Count > 0 && UpdateActivity(_currentPosition))
            {
                StartAnimation();
            }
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
            _layoutDirty = true;
            _wordWidths = null;
            _wordVisibleWidths = null;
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
            _activeBrush = LyricsViewStyle.ReplaceBrush(_activeBrush, color);
            Invalidate();
        }

        public void SetInActiveColor(Color color)
        {
            _inactiveColor = color;
            _inactiveBrush = LyricsViewStyle.ReplaceBrush(_inactiveBrush, color);
            RebuildDimBrushes();
            Invalidate();
        }

        public void UpdatePosition(TimeSpan position)
        {
            if (InvokeRequired)
            {
                Invoke((Action)(() => UpdatePosition(position)));
                return;
            }

            _currentPosition = position;

            if (!_lyrics.IsSynchronized || _lines.Count == 0)
            {
                return;
            }

            int previousFocus = _focusLine;
            Rectangle before = _layoutDirty ? Rectangle.Empty : ActiveLinesRect();
            bool hadVisibleFoldingLine = HasVisibleFoldingLine();
            bool visualAnimationChanged = UpdateActivity(position);

            bool animating = visualAnimationChanged;
            foreach (LineModel line in _lines)
            {
                if (line.Folds && Math.Abs(line.Reveal - line.RevealTarget) > 0.005f)
                {
                    animating = true;
                    break;
                }
            }

            if (_focusLine != previousFocus)
            {
                if (!_layoutDirty)
                {
                    // Seeking far away to reduce animation for perfromance jump instead of gliding through the whole song.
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

            if (animating ||
                _layoutDirty ||
                _snapScroll ||
                hadVisibleFoldingLine ||
                HasVisibleFoldingLine())
            {
                Invalidate();
            }
            else
            {
                Rectangle dirty = UnionNonEmpty(before, ActiveLinesRect());
                if (!dirty.IsEmpty)
                {
                    Invalidate(dirty);
                }
            }
        }

        private Rectangle ActiveLinesRect()
        {
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            foreach (LineModel line in _lines)
            {
                if (!line.IsActive)
                {
                    continue;
                }

                float top = line.Top - _scrollY;
                minY = Math.Min(minY, top);
                maxY = Math.Max(maxY, top + line.Height);
            }

            if (minY > maxY)
            {
                return Rectangle.Empty;
            }

            return new Rectangle(
                0,
                (int)Math.Floor(minY) - 3,
                ClientSize.Width,
                (int)Math.Ceiling(maxY - minY) + 6);
        }

        private static Rectangle UnionNonEmpty(Rectangle a, Rectangle b)
        {
            return a.IsEmpty ? b : b.IsEmpty ? a : Rectangle.Union(a, b);
        }

        private bool HasVisibleFoldingLine()
        {
            foreach (LineModel line in _lines)
            {
                if (line.Folds && line.Reveal > 0.005f)
                {
                    return true;
                }
            }

            return false;
        }

        //          bruses for dimmingj

        // Brush for a non-active line: the further from the active line (this idea is taken from stack overflow)the closer to the background.
        private Brush GetDimBrush(int distance)
        {
            int brushIndex = Math.Max(0, Math.Min(distance - 1, _dimBrushes.Length - 1));
            return _dimBrushes[brushIndex];
        }

        private void RebuildDimBrushes()
        {
            LyricsViewStyle.RebuildDimBrushes(_dimBrushes, DimAmounts, _inactiveColor, BackColor);
        }


        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            DisposeBackdropCache();
            _layoutDirty = true;
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            DisposeBackdropCache();
            //on background changne rebult the brushes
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
                _backdropImage?.Dispose();
                DisposeBackdropCache();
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
