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
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class LineByLineLyricsViewControl : UserControl
    {
        private const int HorizontalPadding = 24;
        private const int LineGap = 2;
        private const float WheelStep = 30f;
        private const int EdgeFadeHeight = 50;
        private static readonly TimeSpan MinimumGap = TimeSpan.FromSeconds(4);
        private const float GapDotSize = 8f;
        private const float GapDotSpacing = 7f;
        private static readonly float[] DimAmounts = { 0.50f, 0.20f, 0.10f };

        private ParsedLyrics _lyrics = new ParsedLyrics();
        private int _currentIndex = -1;
        private float[] _tops = new float[0];
        private float[] _heights = new float[0];
        private float[] _gapTops = new float[0];
        private float[] _gapHeights = new float[0];
        private TimeSpan _currentPosition;
        private float _totalHeight;
        private bool _layoutDirty = true;
        private float _scrollY;
        private float _scrollTargetY;
        private bool _scrollTargetDirty = true;
        private bool _animateScrollTarget;
        private bool _distanceDimmingEnabled = true;
        private bool _artworkBackdropEnabled = true;
        private string _font = "Comic Sans Ms";
        private int _fontSize = 12;
        private FontStyle _fontStyle = FontStyle.Bold;
        private Color _activeColor = Color.DodgerBlue;
        private Color _inactiveColor = Color.DimGray;
        private Font _activeFont = new Font("Comic Sans Ms", 12, FontStyle.Bold);
        private Font _inactiveFont = new Font("Comic Sans Ms", 11, FontStyle.Regular);
        private SolidBrush _activeBrush = new SolidBrush(Color.DodgerBlue);
        private SolidBrush _inactiveBrush = new SolidBrush(Color.DimGray);
        private readonly SolidBrush[] _dimBrushes = new SolidBrush[DimAmounts.Length];
        private Bitmap _backdropImage;
        private Bitmap _backdropCache;
        private Bitmap _fadeTop;
        private Bitmap _fadeBottom;
        private readonly Stopwatch _scrollClock = Stopwatch.StartNew();
        private readonly Timer _scrollTimer;

        private StringFormat _lineFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.Word
        };

        public LineByLineLyricsViewControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            BackColor = Color.FromArgb(30, 30, 30);
            _scrollTimer = new Timer { Interval = 15 };
            _scrollTimer.Tick += ScrollTimer_Tick;
        }

        public event Action<TimeSpan> SeekRequested;

        public void SetBackdropImage(Image image)
        {
            // Note: that the
            //we are! iamge owner ship is improtand here new Bit map creates  a seprate supplied image
            Bitmap replacement = image == null ? null : new Bitmap(image);
            //then dispose the previous one
            _backdropImage?.Dispose();
            //assign the new one again
            _backdropImage = replacement;
            DisposeBackdropCache();
            //kabooom!!
            Invalidate();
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
        // theese are some helper funcions i tried to seprate them but it raises some impost and plugin class problem
        //again its not too big of a file
        public void SetActiveColor(Color color)
        {
            _activeColor = color;
            _activeBrush = LyricsViewStyle.ReplaceBrush(_activeBrush, _activeColor);
            Invalidate();
        }

        public void SetInActiveColor(Color color)
        {
            _inactiveColor = color;
            _inactiveBrush = LyricsViewStyle.ReplaceBrush(_inactiveBrush, _inactiveColor);
            RebuildDimBrushes();
            Invalidate();
        }

        public void SetFontSize(int fontSize, string font, FontStyle fontStyle)
        {
            //limit the size to 8-72
            int clampedSize = Math.Max(8, Math.Min(72, fontSize));
            // TODO; insted of hardcoding a default
            // font
            // make it it use the muscibee'\s default font
            string fontName = font ?? _font;
            if (_font == fontName && _fontSize == clampedSize && _fontStyle == fontStyle)
            {
                return;
            }

            var activeFont = new Font(fontName, clampedSize, fontStyle);
            var inactiveFont = new Font(fontName, Math.Max(9, clampedSize - 1), fontStyle);
            _activeFont.Dispose();
            _inactiveFont.Dispose();
            _activeFont = activeFont;
            _inactiveFont = inactiveFont;
            _font = fontName;
            _fontSize = clampedSize;
            _fontStyle = fontStyle;
            _layoutDirty = true;
            _scrollTargetDirty = true;
            _animateScrollTarget = false;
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

            _lineFormat.Alignment = alignment;
            Invalidate();
        }

        public void SetDistanceDimmingEnabled(bool enabled)
        {
            if (_distanceDimmingEnabled == enabled)
            {
                return;
            }

            _distanceDimmingEnabled = enabled;
            Invalidate();
        }

        public void SetLyrics(ParsedLyrics lyrics)
        {
            _lyrics = lyrics ?? new ParsedLyrics();
            _currentIndex = -1;
            _currentPosition = TimeSpan.Zero;
            _scrollY = 0;
            _scrollTimer.Stop();
            _scrollVelocity = 0f;
            _scrollTargetY = 0;
            _lineScroll = new float[0];
            _scrollTargetDirty = true;
            _animateScrollTarget = false;
            _layoutDirty = true;
            Invalidate();
        }
    }
}
