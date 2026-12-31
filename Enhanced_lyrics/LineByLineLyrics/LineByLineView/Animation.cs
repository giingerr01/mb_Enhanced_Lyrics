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
    public partial class LineByLineLyricsViewControl
    {
        private void StartScrollAnimation(float targetY, bool animate)
        {
            UpdateScrollAnimation();
            targetY = ClampScroll(targetY);

            if (!animate ||
                ClientSize.Height <= 0 ||
                Math.Abs(targetY - _scrollY) > ClientSize.Height * 2f ||
                Math.Abs(targetY - _scrollY) < 0.5f)
            {
                _scrollTimer.Stop();
                _scrollY = targetY;
                _scrollTargetY = targetY;
                return;
            }

            _scrollStartY = _scrollY;
            _scrollTargetY = targetY;
            _scrollStartedAt = _scrollClock.Elapsed.TotalMilliseconds;
            _scrollTimer.Start();
        }

        private void ScrollTimer_Tick(object sender, EventArgs e)
        {
            UpdateScrollAnimation();
            Invalidate();
        }

        private void UpdateScrollAnimation()
        {
            if (!_scrollTimer.Enabled)
            {
                return;
            }

            double elapsed = _scrollClock.Elapsed.TotalMilliseconds - _scrollStartedAt;
            float progress = (float)Math.Max(0d, Math.Min(1d, elapsed / ScrollDurationMilliseconds));
            float easedProgress = 1f - (float)Math.Pow(1d - progress, 3d);
            _scrollY = _scrollStartY + (_scrollTargetY - _scrollStartY) * easedProgress;

            if (progress >= 1f)
            {
                _scrollY = _scrollTargetY;
                _scrollTimer.Stop();
            }
        }
    }
}
