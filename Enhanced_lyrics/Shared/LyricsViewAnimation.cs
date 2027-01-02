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

namespace MusicBeePlugin.Enhanced_lyrics
{
    internal static class LyricsViewAnimation
    {
        internal const float SpringStiffness = 14f;
        internal const float StaggerSeconds = 0.035f;
        internal const int MaxStaggeredLines = 6;
        internal const float EmphasisSpeed = 12f;

        internal static void Spring(ref float position, ref float velocity, float target, float dt)
        {
            float x = position - target;
            float temp = (velocity + SpringStiffness * x) * dt;
            float decay = (float)Math.Exp(-SpringStiffness * dt);
            position = target + (x + temp) * decay;
            velocity = (velocity - SpringStiffness * temp) * decay;
        }

        internal static bool IsSettled(float position, float velocity, float target)
        {
            return Math.Abs(position - target) < 0.5f && Math.Abs(velocity) < 5f;
        }
    }
}
