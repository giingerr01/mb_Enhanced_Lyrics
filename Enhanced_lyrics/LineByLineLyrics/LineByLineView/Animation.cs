// SPDX-License-Identifier: Apache-2.0
// Copyright (C) 2026 Aditya Sharma (giingerr01)
using System;

namespace MusicBeePlugin
{
    public partial class LyricsViewControl
    {
        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            float diff = _targetY - _scrollY;
            if (Math.Abs(diff) < 0.5f)
            {
                _scrollY = _targetY;
                _animTimer.Stop();
            }
            else
            {
                _scrollY += diff * 0.18f;
            }

            Invalidate();
        }
    }
}
