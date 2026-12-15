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

namespace MusicBeePlugin.Enhanced_lyrics
{
    internal static class LyricsViewStyle
    {
        internal static SolidBrush ReplaceBrush(SolidBrush current, Color color)
        {
            var replacement = new SolidBrush(color);
            current?.Dispose();
            return replacement;
        }

        internal static void RebuildDimBrushes(
            SolidBrush[] brushes,
            float[] dimAmounts,
            Color inactiveColor,
            Color backgroundColor)
        {
            for (int i = 0; i < dimAmounts.Length; i++)
            {
                brushes[i]?.Dispose();
                brushes[i] = new SolidBrush(
                    BlendColors(inactiveColor, backgroundColor, dimAmounts[i]));
            }
        }

        internal static Color BlendColors(Color foreground, Color background, float visibility)
        {
            visibility = Math.Max(0f, Math.Min(1f, visibility));

            int r = (int)(background.R + (foreground.R - background.R) * visibility);
            int g = (int)(background.G + (foreground.G - background.G) * visibility);
            int b = (int)(background.B + (foreground.B - background.B) * visibility);

            return Color.FromArgb(r, g, b);
        }
    }
}
