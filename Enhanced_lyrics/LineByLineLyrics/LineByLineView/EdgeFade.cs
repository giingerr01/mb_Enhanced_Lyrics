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
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MusicBeePlugin.Enhanced_lyrics
{
    public partial class LineByLineLyricsViewControl
    {
        private void DisposeBackdropCache()
        {
            _backdropCache?.Dispose();
            _backdropCache = null;
            _fadeTop?.Dispose();
            _fadeTop = null;
            _fadeBottom?.Dispose();
            _fadeBottom = null;
        }

        private Bitmap CreateFadeStrip(int width, int height, int sourceY, bool opaqueAtTop)
        {
            var strip = new Bitmap(width, height, PixelFormat.Format32bppPArgb);

            try
            {
                using (Graphics graphics = Graphics.FromImage(strip))
                {
                    graphics.CompositingMode = CompositingMode.SourceCopy;
                    if (_backdropCache != null)
                    {
                        graphics.DrawImage(
                            _backdropCache,
                            new Rectangle(0, 0, width, height),
                            0,
                            sourceY,
                            width,
                            height,
                            GraphicsUnit.Pixel);
                    }
                    else
                    {
                        graphics.Clear(BackColor);
                    }
                }

                BitmapData data = strip.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadWrite,
                    PixelFormat.Format32bppPArgb);
                try
                {
                    int rowLength = width * 4;
                    byte[] pixels = new byte[rowLength];

                    for (int y = 0; y < height; y++)
                    {
                        IntPtr row = IntPtr.Add(data.Scan0, y * data.Stride);
                        Marshal.Copy(row, pixels, 0, rowLength);

                        float t = (y + 0.5f) / height;
                        float alpha = opaqueAtTop ? 1f - t : t;
                        alpha = alpha * alpha * (3f - 2f * alpha);

                        for (int x = 0; x < width; x++)
                        {
                            int i = x * 4;
                            pixels[i] = (byte)(pixels[i] * alpha);
                            pixels[i + 1] = (byte)(pixels[i + 1] * alpha);
                            pixels[i + 2] = (byte)(pixels[i + 2] * alpha);
                            pixels[i + 3] = (byte)(255 * alpha);
                        }

                        Marshal.Copy(pixels, 0, row, rowLength);
                    }
                }
                finally
                {
                    strip.UnlockBits(data);
                }

                return strip;
            }
            catch
            {
                strip.Dispose();
                throw;
            }
        }

        private void DrawEdgeFades(Graphics graphics)
        {
            int fadeHeight = Math.Min(EdgeFadeHeight, ClientSize.Height / 4);
            if (fadeHeight < 4 || ClientSize.Width <= 0)
            {
                return;
            }

            if (_fadeTop == null ||
                _fadeBottom == null ||
                _fadeTop.Height != fadeHeight ||
                _fadeTop.Width != ClientSize.Width ||
                _fadeBottom.Height != fadeHeight ||
                _fadeBottom.Width != ClientSize.Width)
            {
                _fadeTop?.Dispose();
                _fadeBottom?.Dispose();
                _fadeTop = null;
                _fadeBottom = null;

                Bitmap fadeTop = null;
                Bitmap fadeBottom = null;
                try
                {
                    fadeTop = CreateFadeStrip(ClientSize.Width, fadeHeight, 0, true);
                    fadeBottom = CreateFadeStrip(
                        ClientSize.Width,
                        fadeHeight,
                        ClientSize.Height - fadeHeight,
                        false);
                    _fadeTop = fadeTop;
                    _fadeBottom = fadeBottom;
                }
                catch
                {
                    fadeTop?.Dispose();
                    fadeBottom?.Dispose();
                    throw;
                }
            }

            float topAmount = Math.Max(0f, Math.Min(1f, _scrollY / fadeHeight));
            float bottomAmount = Math.Max(
                0f,
                Math.Min(1f, (_totalHeight - ClientSize.Height - _scrollY) / fadeHeight));

            DrawFadeStrip(graphics, _fadeTop, 0, topAmount);
            DrawFadeStrip(graphics, _fadeBottom, ClientSize.Height - fadeHeight, bottomAmount);
        }

        private static void DrawFadeStrip(Graphics graphics, Bitmap strip, int y, float amount)
        {
            if (amount <= 0.01f)
            {
                return;
            }

            var destination = new Rectangle(0, y, strip.Width, strip.Height);
            if (amount >= 0.99f)
            {
                graphics.DrawImage(
                    strip,
                    destination,
                    0,
                    0,
                    strip.Width,
                    strip.Height,
                    GraphicsUnit.Pixel);
                return;
            }

            var matrix = new ColorMatrix { Matrix33 = amount };
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(matrix);
                graphics.DrawImage(
                    strip,
                    destination,
                    0,
                    0,
                    strip.Width,
                    strip.Height,
                    GraphicsUnit.Pixel,
                    attributes);
            }
        }
    }
}
