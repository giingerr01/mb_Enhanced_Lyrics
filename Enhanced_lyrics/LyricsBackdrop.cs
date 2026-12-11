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

namespace MusicBeePlugin.Enhanced_lyrics
{
    internal static class LyricsBackdrop
    {
        // Longest side, in pixelsof the shrink copy of the artwork. This is the blur power
        // we taking a smaller size picture the more small we take the more detai l it would loose and then we strch it then pass a tint blanket
        //
        private const int BlurSourceSize = 8;

        // hwo much strong the panel color in background is lain over the blurrerd picture it 0 to 255
        // Higher = darker/flatter backdrop and easier-to-read lyrics.
        private const int OverlayAlpha = 145;

        // Reads the artwork file and returns a tiny copy of it. The tiny size IS the blur.
        public static Bitmap CreateBlurredArtwork(string path)
        {
            Uri artworkUri;
            string artworkPath = Uri.TryCreate(path, UriKind.Absolute, out artworkUri) && artworkUri.IsFile
                ? artworkUri.LocalPath
                : path;

            using (Image artwork = Image.FromFile(artworkPath))
            {
                float scale = Math.Min(1f, BlurSourceSize / (float)Math.Max(artwork.Width, artwork.Height));
                int width = Math.Max(1, (int)Math.Round(artwork.Width * scale));
                int height = Math.Max(1, (int)Math.Round(artwork.Height * scale));

                // PArgb is the pixel format GDI+ draws fastest.
                var blurredArtwork = new Bitmap(width, height, PixelFormat.Format32bppPArgb);

                try
                {
                    using (Graphics graphics = Graphics.FromImage(blurredArtwork))
                    {
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        graphics.DrawImage(artwork, new Rectangle(0, 0, width, height));
                    }

                    blurredArtwork.RotateFlip(RotateFlipType.RotateNoneFlipY);
                    return blurredArtwork;
                }
                catch (Exception ex)
                {
                    blurredArtwork.Dispose();
                    Logger.Log("Draw backdrop erro: " + ex);
                    throw;
                }
            }
        }

        // Draws the backdrop straight onto a Graphics. The bicubic stretch is the expensive part,
        // so for painting every frame use CreateBackdrop once and draw its result instead.
        public static void Draw(Graphics graphics, Rectangle bounds, Bitmap artwork, Color backgroundColor)
        {
            graphics.Clear(backgroundColor);
            if (artwork == null || bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            // "Cover" fit: fill the whole area, keep the aspect ratio, crop the overflow evenly.
            float scale = Math.Max(
                bounds.Width / (float)artwork.Width,
                bounds.Height / (float)artwork.Height);
            float width = artwork.Width * scale;
            float height = artwork.Height * scale;
            var destination = new RectangleF(
                bounds.X + (bounds.Width - width) / 2f,
                bounds.Y + (bounds.Height - height) / 2f,
                width,
                height);

            GraphicsState state = graphics.Save();
            try
            {
                graphics.SetClip(bounds);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                // Mirroring at the edges stops the stretch from fading to a faint border.
                using (var attributes = new ImageAttributes())
                {
                    attributes.SetWrapMode(WrapMode.TileFlipXY);
                    graphics.DrawImage(
                        artwork,
                        Rectangle.Round(destination),
                        0,
                        0,
                        artwork.Width,
                        artwork.Height,
                        GraphicsUnit.Pixel,
                        attributes);
                }
            }
            finally
            {
                graphics.Restore(state);
            }

            using (var overlay = new SolidBrush(Color.FromArgb(OverlayAlpha, backgroundColor)))
            {
                graphics.FillRectangle(overlay, bounds);
            }
        }

        // Renders the finished backdrop (blurred picture + tint) once, at the panel's exact size.
        // Keep the result in a field and draw it 1:1 on every paint; make a new one only when the
        // artwork, the panel size or the background colour changes. Dispose the old one first.
        public static Bitmap CreateBackdrop(Bitmap blurredArtwork, Size size, Color backgroundColor)
        {
            if (size.Width <= 0 || size.Height <= 0)
            {
                return null;
            }

            var backdrop = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);

            try
            {
                using (Graphics graphics = Graphics.FromImage(backdrop))
                {
                    Draw(graphics, new Rectangle(Point.Empty, size), blurredArtwork, backgroundColor);
                }

                return backdrop;
            }
            catch
            {
                backdrop.Dispose();
                throw;
            }
        }
    }
}
