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

namespace MusicBeePlugin.Enhanced_lyrics
{
    internal static class LyricsBackdrop
    {
        private const int BlurSourceSize = 128;
        private const int OverlayAlpha = 145;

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
                var blurredArtwork = new Bitmap(width, height);

                try
                {
                    using (Graphics graphics = Graphics.FromImage(blurredArtwork))
                    {
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.SmoothingMode = SmoothingMode.HighQuality;
                        graphics.DrawImage(artwork, new Rectangle(0, 0, width, height));
                    }

                    return blurredArtwork;
                }
                catch
                {
                    blurredArtwork.Dispose();
                    throw;
                }
            }
        }

        public static void Draw(Graphics graphics, Rectangle bounds, Bitmap artwork, Color backgroundColor)
        {
            graphics.Clear(backgroundColor);
            if (artwork == null || bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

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
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(artwork, destination);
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
    }
}
