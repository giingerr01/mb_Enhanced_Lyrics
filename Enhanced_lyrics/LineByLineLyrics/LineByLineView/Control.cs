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
using System.Windows.Forms;
using MusicBeePlugin.Enhanced_lyrics;

namespace MusicBeePlugin
{
    public partial class LyricsViewControl : UserControl
    {
        private float _scrollY;
        private float _targetY;
        private Font _activeFont;
        private int _fontSize = 10;
        private float _totalHeight;
        private Font _inactiveFont;
        private const int LineGap = 1;
        private int _currentIndex = -1;
        private SolidBrush _activeBrush;
        private bool _layoutDirty = true;
        private SolidBrush _inactiveBrush;
        private readonly Timer _animTimer;
        private const float WheelStep = 30f;
        private string _font = "Lucida Sans";
        private float[] _tops = new float[0];
        private float[] _heights = new float[0];
        private const int HorizontalPadding = 24;
        private Color _activeColor = Color.Black;
        private Color _inactiveColor = Color.Gray;
        private FontStyle _fontStyle = FontStyle.Regular;
        private ParsedLyrics _lyrics = new ParsedLyrics();
        private StringAlignment _lyricsAlignment = StringAlignment.Center;
        private readonly SolidBrush[] _dimBrushes = new SolidBrush[DimAmounts.Length];
        private static readonly float[] DimAmounts = { 0.70f, 0.65f, 0.50f, 0.35f, 0.20f, 0.15f, 0.10f };

        private readonly StringFormat _lineFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Near,
            Trimming = StringTrimming.Word
        };

        private readonly StringFormat _messageFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        public LyricsViewControl()
        {
            IntializeFonts();
            _activeBrush = new SolidBrush(_activeColor);
            _inactiveBrush = new SolidBrush(_inactiveColor);

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            UpdateStyles();
            BackColor = Color.White;
            RebuildDimBrushes();

            _animTimer = new Timer { Interval = 15 };
            _animTimer.Tick += AnimTimer_Tick;
        }

        public void SetActiveColor(Color color)
        {
            _activeColor = color;
            _activeBrush.Dispose();
            _activeBrush = new SolidBrush(_activeColor);
            Invalidate();
        }

        public void SetInActiveColor(Color color)
        {
            _inactiveColor = color;
            _inactiveBrush.Dispose();
            _inactiveBrush = new SolidBrush(_inactiveColor);
            RebuildDimBrushes();
            Invalidate();
        }

        public void SetLyrics(ParsedLyrics lyrics)
        {
            _lyrics = lyrics ?? new ParsedLyrics();
            _currentIndex = -1;
            _scrollY = 0;
            _targetY = 0;
            _layoutDirty = true;
            _animTimer.Stop();
            Invalidate();
        }

        public void SetFontSize(int fontSize, string font, FontStyle fontStyle)
        {
            int clampedSize = Math.Max(8, Math.Min(72, fontSize));
            if (_font == font && _fontSize == fontSize && _fontStyle == fontStyle)
            {
                return;
            }

            _font = font ?? _font;
            _fontSize = clampedSize;
            _fontStyle = fontStyle;

            _activeFont.Dispose();
            _inactiveFont.Dispose();
            IntializeFonts();

            _layoutDirty = true;
            _animTimer.Stop();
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

            if (_lyricsAlignment == alignment)
            {
                return;
            }

            _lyricsAlignment = alignment;
            _lineFormat.Alignment = alignment;
            Invalidate();
        }

        public void UpdatePosition(TimeSpan position)
        {
            if (!_lyrics.IsSynchronized || _lyrics.Lines.Count == 0)
            {
                return;
            }

            int newIndex = FindLineIndex(position);
            if (newIndex == _currentIndex)
            {
                return;
            }

            _currentIndex = newIndex;

            if (_layoutDirty)
            {
                Invalidate();
                return;
            }

            _targetY = ComputeTarget();
            if (Math.Abs(_targetY - _scrollY) > ClientSize.Height * 2f)
            {
                _scrollY = _targetY;
            }

            _animTimer.Start();
            Invalidate();
        }

        private void IntializeFonts()
        {
            _activeFont = new Font(_font, _fontSize, _fontStyle);
            _inactiveFont = new Font(_font, Math.Max(9, _fontSize - 1), _fontStyle);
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

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _layoutDirty = true;
            Invalidate();
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (_inactiveBrush != null)
            {
                RebuildDimBrushes();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
                _activeFont.Dispose();
                _inactiveFont.Dispose();
                _activeBrush.Dispose();
                _inactiveBrush.Dispose();
                _lineFormat.Dispose();
                _messageFormat.Dispose();
                foreach (SolidBrush brush in _dimBrushes)
                {
                    brush?.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
