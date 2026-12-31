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
    public partial class LineByLineLyricsViewControl
    {
        private const float SpringStiffness = 16f;
        private const float StaggerSeconds = 0.035f;
        private const int MaxStaggeredLines = 6;
        private const float EmphasisSpeed = 12f;

        private float _scrollVelocity;
        private double _lastTickAt;
        private float[] _lineScroll = new float[0];
        private float[] _lineVelocity = new float[0];
        private float[] _lineTarget = new float[0];
        private float[] _lineDelay = new float[0];
        private float[] _emphasis = new float[0];

        private void StartScrollAnimation(float targetY, bool animate)
        {
            UpdateScrollAnimation();
            targetY = ClampScroll(targetY);
            EnsureAnimationState();

            if (!animate ||
                ClientSize.Height <= 0 ||
                Math.Abs(targetY - _scrollY) > ClientSize.Height * 2f)
            {
                SnapAnimation(targetY);
                return;
            }

            bool forward = targetY > _scrollTargetY;
            _scrollTargetY = targetY;

            for (int i = 0; i < _lineDelay.Length; i++)
            {
                int below = Math.Max(0, Math.Min(i - _currentIndex, MaxStaggeredLines));
                _lineDelay[i] = forward ? below * StaggerSeconds : 0f;
            }

            if (!_scrollTimer.Enabled)
            {
                _lastTickAt = _scrollClock.Elapsed.TotalSeconds;
                _scrollTimer.Start();
            }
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

            double now = _scrollClock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.05, now - _lastTickAt);
            _lastTickAt = now;

            Spring(ref _scrollY, ref _scrollVelocity, _scrollTargetY, dt);
            bool settled = IsSettled(_scrollY, _scrollVelocity, _scrollTargetY);
            float emphasisStep = 1f - (float)Math.Exp(-EmphasisSpeed * dt);

            for (int i = 0; i < _lineScroll.Length; i++)
            {
                _lineDelay[i] -= dt;
                if (_lineDelay[i] <= 0f)
                {
                    _lineTarget[i] = _scrollTargetY;
                }

                Spring(ref _lineScroll[i], ref _lineVelocity[i], _lineTarget[i], dt);

                float goal = i == _currentIndex ? 1f : 0f;
                _emphasis[i] += (goal - _emphasis[i]) * emphasisStep;

                settled &= _lineDelay[i] <= 0f &&
                    IsSettled(_lineScroll[i], _lineVelocity[i], _lineTarget[i]) &&
                    Math.Abs(goal - _emphasis[i]) < 0.01f;
            }

            if (settled)
            {
                SnapAnimation(_scrollTargetY);
            }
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

        private void EnsureAnimationState()
        {
            int count = _lyrics.Lines.Count;
            if (_lineScroll.Length == count)
            {
                return;
            }

            _lineScroll = new float[count];
            _lineVelocity = new float[count];
            _lineTarget = new float[count];
            _lineDelay = new float[count];
            _emphasis = new float[count];

            for (int i = 0; i < count; i++)
            {
                _lineScroll[i] = _lineTarget[i] = _scrollY;
            }
        }

        private void SnapAnimation(float targetY)
        {
            _scrollTimer.Stop();
            _scrollY = _scrollTargetY = targetY;
            _scrollVelocity = 0f;

            for (int i = 0; i < _lineScroll.Length; i++)
            {
                _lineScroll[i] = _lineTarget[i] = targetY;
                _lineVelocity[i] = _lineDelay[i] = 0f;
                _emphasis[i] = i == _currentIndex ? 1f : 0f;
            }
        }

        private float LineScroll(int index)
        {
            return _scrollTimer.Enabled && index < _lineScroll.Length ? _lineScroll[index] : _scrollY;
        }

        private float Emphasis(int index)
        {
            if (!_lyrics.IsSynchronized)
            {
                return 0f;
            }

            if (_scrollTimer.Enabled && index < _emphasis.Length)
            {
                return _emphasis[index];
            }

            return index == _currentIndex ? 1f : 0f;
        }

        private static Color Blend(Color from, Color to, float amount)
        {
            return Color.FromArgb(
                (int)(from.A + (to.A - from.A) * amount),
                (int)(from.R + (to.R - from.R) * amount),
                (int)(from.G + (to.G - from.G) * amount),
                (int)(from.B + (to.B - from.B) * amount));
        }
    }
}
