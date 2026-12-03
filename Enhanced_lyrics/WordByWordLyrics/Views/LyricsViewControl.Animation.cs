// SPDX-License-Identifier: Apache-2.0
// Copyright (C) 2026 Aditya Sharma (giingerr01)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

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
            float y = 0;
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
