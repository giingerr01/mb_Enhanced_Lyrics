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
    public partial class WordByWordLyricsViewControl
    {
        //  wwanimation

        private void StartAnimation()
        {
            if (!_animTimer.Enabled)
            {
                _clock.Restart();
                _animTimer.Start();
            }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (_layoutDirty)
            {
                Invalidate(); // layout happens on paint
                return;
            }

            double dt = Math.Min(0.1, _clock.Elapsed.TotalSeconds);
            _clock.Restart();
            bool busy = false;

            float revealStep = 1f - (float)Math.Exp(-dt / RevealTauSeconds);
            foreach (LineModel line in _lines)
            {
                if (!line.Folds)
                {
                    continue;
                }

                float diff = line.RevealTarget - line.Reveal;
                if (Math.Abs(diff) < 0.005f)
                {
                    line.Reveal = line.RevealTarget;
                }
                else
                {
                    line.Reveal += diff * revealStep;
                    busy = true;
                }
            }

            RecomputeTops();
            float target = ComputeScrollTarget();
            float scrollDiff = target - _scrollY;
            if (Math.Abs(scrollDiff) < 0.5f)
            {
                _scrollY = target;
            }
            else
            {
                _scrollY += scrollDiff * (1f - (float)Math.Exp(-dt / ScrollTauSeconds));
                busy = true;
            }

            if (_animationEnabled && _focusLine >= 0 && _focusLine < _lines.Count)
            {
                LineModel focus = _lines[_focusLine];
                if (focus.IsGap && focus.IsActive && _currentPosition < focus.End)
                {
                    busy = true;
                }
            }

            Invalidate();
            if (!busy)
            {
                _animTimer.Stop();
            }
        }

        // Cheap perframe fpasss stak the lines using their current  amount amount fo view
        // .
        private void RecomputeTops()
        {
            float y = 10f;
            foreach (LineModel line in _lines)
            {
                line.Top = y;
                y += line.Folds
                    ? (line.Height + LineGap) * line.Reveal
                    : line.Height + LineGap;
            }

            _totalHeight = Math.Max(0, y - LineGap);
        }

        private float ComputeScrollTarget()
        {
            if (_focusLine < 0 || _focusLine >= _lines.Count)
            {
                return ClampScroll(_scrollY);
            }

            LineModel line = _lines[_focusLine];
            return Math.Max(0f, line.Top + line.Height / 2f - ClientSize.Height / 2f);
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
        }

    }
}
