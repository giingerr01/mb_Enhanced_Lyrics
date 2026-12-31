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
        //thenew scroll animatin for the word by word lyrics same across in the both vew

        //change these hardcoded values for the animation tweaking to your liking
        private const float SpringStiffness = 16f;
        private const float StaggerSeconds = 0.035f;
        private const int MaxStaggeredLines = 6;

        private float _scrollTargetY;
        private float _scrollVelocity;
        private float[] _lineScroll = new float[0];
        private float[] _lineVelocity = new float[0];
        private float[] _lineTarget = new float[0];
        private float[] _lineDelay = new float[0];

        private void StartAnimation()
        {
            if (!_animTimer.Enabled)
            {
                _clock.Restart();
                _animTimer.Start();
            }
        }

        private void SetScrollAnimationTarget(float target, int focusLine)
        {
            EnsureScrollAnimationState();
            target = ClampScroll(target);
            bool forward = target > _scrollTargetY;
            _scrollTargetY = target;

            for (int i = 0; i < _lineDelay.Length; i++)
            {
                int below = focusLine < 0
                    ? 0
                    : Math.Max(0, Math.Min(i - focusLine, MaxStaggeredLines));
                _lineDelay[i] = forward ? below * StaggerSeconds : 0f;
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
            _scrollTargetY = target;
            EnsureScrollAnimationState();

            float deltaSeconds = (float)dt;
            Spring(ref _scrollY, ref _scrollVelocity, _scrollTargetY, deltaSeconds);
            busy |= !IsSettled(_scrollY, _scrollVelocity, _scrollTargetY);

            for (int i = 0; i < _lineScroll.Length; i++)
            {
                _lineDelay[i] -= deltaSeconds;
                if (_lineDelay[i] <= 0f)
                {
                    _lineTarget[i] = _scrollTargetY;
                }

                Spring(ref _lineScroll[i], ref _lineVelocity[i], _lineTarget[i], deltaSeconds);
                busy |= _lineDelay[i] > 0f ||
                    !IsSettled(_lineScroll[i], _lineVelocity[i], _lineTarget[i]);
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
                SnapScrollAnimation(_scrollTargetY);
                _animTimer.Stop();
            }
        }

        private void EnsureScrollAnimationState()
        {
            int count = _lines.Count;
            if (_lineScroll.Length == count)
            {
                return;
            }

            _lineScroll = new float[count];
            _lineVelocity = new float[count];
            _lineTarget = new float[count];
            _lineDelay = new float[count];
            for (int i = 0; i < count; i++)
            {
                _lineScroll[i] = _lineTarget[i] = _scrollY;
            }
        }

        private void SnapScrollAnimation(float target)
        {
            _scrollY = _scrollTargetY = target;
            _scrollVelocity = 0f;
            for (int i = 0; i < _lineScroll.Length; i++)
            {
                _lineScroll[i] = _lineTarget[i] = target;
                _lineVelocity[i] = _lineDelay[i] = 0f;
            }
        }

        private float LineScroll(int index)
        {
            return _animTimer.Enabled && index < _lineScroll.Length
                ? _lineScroll[index]
                : _scrollY;
        }

        private static void Spring(ref float position, ref float velocity, float target, float dt)
        {
            float x = position - target;
            float temp = (velocity + SpringStiffness * x) * dt;
            float decay = (float)Math.Exp(-SpringStiffness * dt);
            position = target + (x + temp) * decay;
            velocity = (velocity - SpringStiffness * temp) * decay;
        }

        private static bool IsSettled(float position, float velocity, float target)
        {
            return Math.Abs(position - target) < 0.5f && Math.Abs(velocity) < 5f;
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
            return ClampScroll(line.Top + line.Height / 2f - ClientSize.Height / 2f);
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
        }

    }
}
