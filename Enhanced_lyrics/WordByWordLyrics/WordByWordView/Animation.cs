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

        private const double LineActiveTransitionMs = 330;
        private const double LineInactiveTransitionMs = 500;
        private const double WordBounceStaggerMs = 40;
        private const double WordBounceDurationMs = 500;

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

            if (_animationEnabled && HasPendingVisualAnimations(_animationTimeline.Elapsed.TotalMilliseconds))
            {
                busy = true;
            }

            Invalidate();
            if (!busy)
            {
                _animTimer.Stop();
            }
        }

        private bool UpdateLineVisualTargets(double nowMs)
        {
            bool changed = false;
            foreach (LineModel line in _lines)
            {
                if (line.IsGap)
                {
                    continue;
                }

                int distance = _focusOrdinal < 0
                    ? int.MaxValue
                    : Math.Abs(line.Ordinal - _focusOrdinal);
                bool focused = distance == 0;
                float targetScale = focused ? 1f : 0.95f;
                float targetAlpha = GetLineAlpha(distance);
                float targetBlur = GetLineBlur(distance);

                if (!_animationEnabled)
                {
                    line.ScaleFrom = line.ScaleTarget = targetScale;
                    line.AlphaFrom = line.AlphaTarget = targetAlpha;
                    line.BlurFrom = line.BlurTarget = targetBlur;
                    line.VisualTransitionStartedMs = nowMs;
                    line.VisualTransitionDurationMs = 0;
                    continue;
                }

                if (Math.Abs(line.ScaleTarget - targetScale) < 0.001f &&
                    Math.Abs(line.AlphaTarget - targetAlpha) < 0.001f &&
                    Math.Abs(line.BlurTarget - targetBlur) < 0.001f)
                {
                    continue;
                }

                LineVisualState current = GetLineVisualState(line, nowMs);
                line.ScaleFrom = current.Scale;
                line.AlphaFrom = current.Alpha;
                line.BlurFrom = current.Blur;
                line.ScaleTarget = targetScale;
                line.AlphaTarget = targetAlpha;
                line.BlurTarget = targetBlur;
                line.VisualTransitionStartedMs = nowMs;
                line.VisualTransitionDurationMs = focused
                    ? LineActiveTransitionMs
                    : LineInactiveTransitionMs;
                changed = true;
            }

            return changed;
        }

        private float GetLineAlpha(int distance)
        {
            if (!_lyrics.IsSynchronized || distance == int.MaxValue)
            {
                return 0.92f;
            }

            if (!_distanceDimmingEnabled || distance == 0)
            {
                return 1f;
            }

            float sourceAlpha = distance == 1 ? 0.52f
                : distance == 2 ? 0.30f
                : distance == 3 ? 0.18f
                : 0.10f;
            float dimVisibility = distance == 1 ? DimAmounts[0]
                : distance == 2 ? DimAmounts[1]
                : DimAmounts[DimAmounts.Length - 1];
            return Math.Min(1f, sourceAlpha / dimVisibility);
        }

        private float GetLineBlur(int distance)
        {
            if (!_lyrics.IsSynchronized || !_distanceDimmingEnabled || distance == 0 ||
                distance == int.MaxValue)
            {
                return 0f;
            }

            return distance == 1 ? 2f : distance == 2 ? 5f : 12f;
        }

        private LineVisualState GetLineVisualState(LineModel line, double nowMs)
        {
            if (!_animationEnabled)
            {
                return new LineVisualState { Scale = 1f, Alpha = 1f, Blur = 0f };
            }

            double elapsed = nowMs - line.VisualTransitionStartedMs;
            float progress = line.VisualTransitionDurationMs <= 0
                ? 1f
                : (float)Math.Max(0d, Math.Min(1d, elapsed / line.VisualTransitionDurationMs));
            progress = progress * progress * (3f - 2f * progress);

            return new LineVisualState
            {
                Scale = Lerp(line.ScaleFrom, line.ScaleTarget, progress),
                Alpha = Lerp(line.AlphaFrom, line.AlphaTarget, progress),
                Blur = Lerp(line.BlurFrom, line.BlurTarget, progress)
            };
        }

        private bool HasPendingVisualAnimations(double nowMs)
        {
            foreach (LineModel line in _lines)
            {
                if ((Math.Abs(line.ScaleFrom - line.ScaleTarget) > 0.001f ||
                     Math.Abs(line.AlphaFrom - line.AlphaTarget) > 0.001f ||
                     Math.Abs(line.BlurFrom - line.BlurTarget) > 0.001f) &&
                    nowMs - line.VisualTransitionStartedMs < line.VisualTransitionDurationMs)
                {
                    return true;
                }

                if (line.HasBounceStarted &&
                    nowMs - line.BounceStartedMs <
                    (line.EndWord - line.FirstWord - 1) * WordBounceStaggerMs + WordBounceDurationMs)
                {
                    return true;
                }
            }

            return false;
        }

        private float GetWordBounce(LineModel line, int wordIndex, double nowMs)
        {
            if (!_animationEnabled || !line.HasBounceStarted)
            {
                return 0f;
            }

            double elapsed = nowMs - line.BounceStartedMs - wordIndex * WordBounceStaggerMs;
            if (elapsed < 0 || elapsed >= WordBounceDurationMs)
            {
                return 0f;
            }

            double response = Math.Exp(-elapsed / 130d) * Math.Sin(elapsed / 27d) / 0.74d;
            return (float)Math.Max(-1d, Math.Min(1d, response));
        }

        private static float Lerp(float from, float to, float amount)
        {
            return from + (to - from) * amount;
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
