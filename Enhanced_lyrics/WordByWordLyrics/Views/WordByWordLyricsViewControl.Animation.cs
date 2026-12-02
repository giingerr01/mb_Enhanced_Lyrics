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
        // ------------------------------------------------------------------ animation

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
                if (!line.Collapsible)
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

            Invalidate();
            if (!busy)
            {
                _animTimer.Stop();
            }
        }

        // Cheap per-frame pass: stack the lines using their current reveal amount.
        private void RecomputeTops()
        {
            float y = 0;
            foreach (LineModel line in _lines)
            {
                line.Top = y;
                y += line.Collapsible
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

        private void DrawInterlude(Graphics graphics, LineModel line, float top)
        {
            float reveal = line.Reveal;
            Color restColor = BlendColors(_inactiveColor, BackColor, BackgroundInactiveVisibility * reveal);
            Color litColor = BlendColors(_activeColor, BackColor, reveal);

            double fillSpanMs = (line.End - line.Start).TotalMilliseconds - InterludeLeadOutMs;
            double progress = fillSpanMs <= 0
                ? 1.0
                : (_currentPosition - line.Start).TotalMilliseconds / fillSpanMs;
            progress = Math.Max(0.0, Math.Min(1.0, progress));

            float breath = 1f + 0.10f * (float)Math.Sin(_pulseClock.Elapsed.TotalSeconds * 2.0 * Math.PI / 2.4);
            float diameter = line.LineHeight * 0.4f;
            float dotGap = diameter * 0.75f;
            float rowWidth = diameter * 3f + dotGap * 2f;
            float availableWidth = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            float left = _alignment == StringAlignment.Center
                ? HorizontalPadding + (availableWidth - rowWidth) / 2f
                : _alignment == StringAlignment.Far
                    ? HorizontalPadding + availableWidth - rowWidth
                    : HorizontalPadding;
            float centerY = top + line.Height / 2f;

            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.SetClip(
                new RectangleF(0, top, ClientSize.Width, line.Height * reveal),
                CombineMode.Intersect);

            for (int i = 0; i < 3; i++)
            {
                float fill = (float)Math.Max(0.0, Math.Min(1.0, progress * 3.0 - i));
                float radius = diameter / 2f * (0.75f + 0.25f * fill) * breath;
                float centerX = left + diameter / 2f + i * (diameter + dotGap);
                using (var brush = new SolidBrush(BlendColors(litColor, restColor, fill)))
                {
                    graphics.FillEllipse(brush, centerX - radius, centerY - radius, radius * 2f, radius * 2f);
                }
            }

            graphics.Restore(state);
        }

        private float ClampScroll(float value)
        {
            return Math.Max(0, Math.Min(Math.Max(0, _totalHeight - ClientSize.Height), value));
        }

    }
}
