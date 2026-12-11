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
    public class SweepLyricsViewControl : UserControl
    {
        private const int HorizontalPadding = 24;
        private const int LineGap = 2;
        private const float WheelStep = 30f;

        private ParsedLyrics _lyrics = new ParsedLyrics();
        private int _currentIndex = -1;

        private TimeSpan _currentPosition;

        private float[] _tops = new float[0];
        private float[] _heights = new float[0];
        private float _totalHeight;
        private bool _layoutDirty = true;
        private float _scrollY;
        private bool _animationEnabled = true;
        private bool _distanceDimmingEnabled = true;
        private bool _artworkBackdropEnabled = true;
        private string _font = "Comic Sans";
        private int _fontSize = 12;
        private FontStyle _fontStyle = FontStyle.Bold;
        private Color _activeColor = Color.DodgerBlue;
        private Color _inactiveColor = Color.DimGray;

        private Font _activeFont = new Font("Comic Sans", 12, FontStyle.Bold);
        private Font _inactiveFont = new Font("Comic Sans", 11, FontStyle.Regular);

        private SolidBrush _activeBrush = new SolidBrush(Color.DodgerBlue);
        private SolidBrush _inactiveBrush = new SolidBrush(Color.DimGray);
        private Bitmap _backdropImage;
        //this line below uses up to 6 line index for diming it is set to 3 for now it looks good in the 3 index mode btw!
        // private static readonly float[] DimAmounts = { 0.90f, 0.75f, 0.60f, 0.45f, 0.30f, 0.15f, 0.10f };


        // TODO: the sweep animation still calls 7 brushers that need to fixed to 3 or 4 brushers to reduce cpu cycles
        //for word by word lyrics actually the sweep animation is not working properly for word by word lyrisc it is only working for line by line lyrics so i need to fix that in the future

        //brushes tot reduce cpu cyles for painting
        private static readonly float[] DimAmounts = { 0.50f, 0.20f, 0.10f };
        private readonly SolidBrush[] _dimBrushes = new SolidBrush[DimAmounts.Length];

        private StringFormat _lineFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.Word
        };

        public SweepLyricsViewControl()
        {
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
            BackColor = Color.FromArgb(30, 30, 30);
        }

        public event Action<TimeSpan> SeekRequested;

        public void SetBackdropImage(Image image)
        {
            Bitmap replacement = image == null ? null : new Bitmap(image);
            _backdropImage?.Dispose();
            _backdropImage = replacement;
            Invalidate();
        }

        public void SetArtworkBackdropEnabled(bool enabled)
        {
            if (_artworkBackdropEnabled == enabled)
            {
                return;
            }

            _artworkBackdropEnabled = enabled;
            Invalidate();
        }

        public void SetActiveColor(Color color)
        {
            _activeColor = color;
            _activeBrush.Dispose();
            //initalize a new brush after disposing it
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


        // ALL THE  font nad font size and styles are definded here and the  the ive delebretly capped the font size to 8-72 so
        public void SetFontSize(int fontSize, string font, FontStyle fontStyle)
        {
            int clampedSize = Math.Max(8, Math.Min(72, fontSize));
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

        public void SetAnimationEnabled(bool enabled)
        {
            if (_animationEnabled == enabled)
            {
                return;
            }

            _animationEnabled = enabled;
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
            _scrollY = 0;
            _layoutDirty = true;
            Invalidate();
        }

        public void UpdatePosition(TimeSpan position)
        {
            _currentPosition = position;

            if (!_lyrics.IsSynchronized || _lyrics.Lines.Count == 0)
            {
                return;
            }

            int newIndex = FindLineIndex(position);

            if (newIndex != _currentIndex)
            {
                _currentIndex = newIndex;
                _layoutDirty = true; //recalculate fo rlayotu scroll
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

        // the thingis my mouse is broken so i am not being able toe test the scrolling mode for the unsycned lyircs i dont know if htis is working🤡

        //date : 2026-12-05
        //stil didnt got a new mouse🤡
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!_lyrics.IsSynchronized)
            {
                Focus();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_lyrics.IsSynchronized)
            {
                return;
            }

            float nextScroll = _scrollY - e.Delta / 120f * WheelStep;
            _scrollY = _layoutDirty ? Math.Max(0, nextScroll) : ClampScroll(nextScroll);
            Invalidate();
        }

        //seek mthod for lyrics click is definced here
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || !_lyrics.IsSynchronized || _lyrics.Lines.Count == 0)
            {
                return;
            }

            if (_layoutDirty)
            {
                using (Graphics graphics = CreateGraphics())
                {
                    EnsureLayout(graphics);
                }

                _layoutDirty = false;
            }

            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            PointF point = new PointF(e.X, e.Y);
            for (int i = 0; i < _lyrics.Lines.Count; i++)
            {
                string text = _lyrics.Lines[i].Text;
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                float y = _tops[i] - _scrollY;
                var rect = new RectangleF(HorizontalPadding, y, width, _heights[i] + LineGap);
                if (rect.Contains(point))
                {
                    SeekRequested?.Invoke(_lyrics.Lines[i].StartTime);
                    return;
                }
            }
        }

        //a simple binary search taken example from internet
        //
        private int FindLineIndex(TimeSpan position)
        {
            var lines = _lyrics.Lines;
            int lo = 0, hi = lines.Count - 1, result = -1;

            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                if (lines[mid].StartTime <= position)
                {
                    result = mid;
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return result;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            // g.SmoothingMode = SmoothingMode.AntiAlias; //smoothing modeis for glyphs and vector texts like star icon and heart icon
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; //high quality bicubic mode as musicbee has docable and resizeable panel
            if (_artworkBackdropEnabled)
            {
                LyricsBackdrop.Draw(g, ClientRectangle, _backdropImage, BackColor);
            }
            else
            {
                g.Clear(BackColor);
            }

            if (_layoutDirty)
            {
                EnsureLayout(g);
                _layoutDirty = false;
            }

            if (_lyrics.Lines.Count == 0)
            {
                g.DrawString("No Lyrics Available", _activeFont, _activeBrush, ClientRectangle, _lineFormat);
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
                    DrawSweepingLine(g, text, rect, i);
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

                    g.DrawString(text, _inactiveFont, brush, rect, _lineFormat);
                }
                else
                {
                    g.DrawString(text, _inactiveFont, _inactiveBrush, rect, _lineFormat);
                }
            }
        }

        private void DrawSweepingLine(Graphics g, string text, RectangleF rect, int lineIndex)
        {
            if (!_animationEnabled)
            {
                g.DrawString(text, _activeFont, _activeBrush, rect, _lineFormat);
                return;
            }

            var line = _lyrics.Lines[lineIndex];

            //finally here calculaitng progress (0 to 1)
            double totalMs = (line.EndTime - line.StartTime).TotalMilliseconds;
            if (totalMs <= 0)
            {
                totalMs = 1;
            }

            double elapsedMs = (_currentPosition - line.StartTime).TotalMilliseconds;

            float progress = (float)(elapsedMs / totalMs);

            //clamping between 0 to 1
            progress = Math.Max(0f, Math.Min(1f, progress));

            g.DrawString(text, _activeFont, _inactiveBrush, rect, _lineFormat);
            if (progress > 0f)
            {
                //saving the state and apply the and restore
                RectangleF sweepRect = new RectangleF(
                    rect.X,
                    rect.Y,
                    rect.Width * progress,
                    rect.Height);
                GraphicsState state = g.Save();
                g.SetClip(sweepRect, CombineMode.Intersect);
                g.DrawString(text, _activeFont, _activeBrush, rect, _lineFormat);
                g.Restore(state);
            }
        }

        private void EnsureLayout(Graphics g)
        {
            int width = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            int count = _lyrics.Lines.Count;
            _tops = new float[count];
            _heights = new float[count];

            float y = 0;
            for (int i = 0; i < count; i++)
            {
                float h = g.MeasureString(_lyrics.Lines[i].Text, _activeFont, width, _lineFormat).Height;
                _tops[i] = y;
                _heights[i] = h;
                y += h + LineGap;
            }

            _totalHeight = Math.Max(0, y - LineGap);
            if (_currentIndex >= 0 && _currentIndex < count)
            {
                _scrollY = Math.Max(
                    0,
                    _tops[_currentIndex] + _heights[_currentIndex] / 2f - ClientSize.Height / 2f);
            }
            else
            {
                _scrollY = ClampScroll(_scrollY);
            }
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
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
            // blenidng colror for gradient dimm for the lyrcs
            visibility = Math.Max(0f, Math.Min(1f, visibility));

            int r = (int)(background.R + (foreground.R - background.R) * visibility);
            int g = (int)(background.G + (foreground.G - background.G) * visibility);
            int b = (int)(background.B + (foreground.B - background.B) * visibility);

            return Color.FromArgb(r, g, b);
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
            //despose brushes
            if (disposing)
            {
                _activeFont?.Dispose();
                _activeBrush?.Dispose();
                _inactiveBrush?.Dispose();
                _inactiveFont?.Dispose();
                _backdropImage?.Dispose();
                _lineFormat?.Dispose();
                foreach (SolidBrush brush in _dimBrushes)
                {
                    brush?.Dispose();
                }
            }
            base.Dispose(disposing);
        }
        //its a miracle that is was able to write this code with out much AI and using a less Ai for my understanding of the code and the logic behind it🤡 some function and specially maths are calcuated by me and some are taken from the internet and modified to my needs and some times Ai is also involved in the code writing process

    }
}
