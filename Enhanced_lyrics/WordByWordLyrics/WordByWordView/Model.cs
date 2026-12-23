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

        // Groups the flat word list into lines. No measuring here, so it works before the first paint.
        private void BuildLines()
        {
            _lines.Clear();
            var words = _lyrics.Words;
            if (words == null)
            {
                return;
            }

            int i = 0;
            int mainOrdinal = -1;
            LineModel lastMain = null;

            while (i < words.Count)
            {
                int lineIndex = words[i].LineIndex;
                int end = i + 1;
                while (end < words.Count && words[end].LineIndex == lineIndex)
                {
                    end++;
                }

                var line = new LineModel
                {
                    FirstWord = i,
                    EndWord = end,
                    IsBackground = words[i].IsBackground && lastMain != null,
                    Voice = words[i].Voice
                };

                TimeSpan start = words[i].StartTime;
                TimeSpan stop = start;
                for (int k = i; k < end; k++)
                {
                    if (words[k].StartTime < start)
                    {
                        start = words[k].StartTime;
                    }

                    TimeSpan wordEnd = words[k].EndTime ?? words[k].StartTime;
                    if (wordEnd > stop)
                    {
                        stop = wordEnd;
                    }
                }

                line.Start = start;
                line.End = stop;
                LyricWord lastWord = words[end - 1];
                line.ExplicitEnd = lastWord.HasExplicitEnd &&
                    lastWord.EndTime.HasValue &&
                    lastWord.EndTime.Value >= lastWord.StartTime
                        ? lastWord.EndTime
                        : null;

                if (line.IsBackground)
                {
                    line.Ordinal = lastMain.Ordinal;
                    line.Reveal = 0f;
                    line.RevealTarget = 0f;
                }
                else
                {
                    line.Ordinal = ++mainOrdinal;
                    lastMain = line;
                }

                _lines.Add(line);
                i = end;
            }

            InsertGaps();
        }

        private bool UpdateActivity(TimeSpan position)
        {
            int previousFocus = _focusLine;
            bool jumped = Math.Abs((position - _lastActivityPosition).TotalMilliseconds) > SeekJumpMs;
            _lastActivityPosition = position;
            int sticky = -1;
            TimeSpan stickyStart = TimeSpan.MinValue;
            int focus = -1;

            for (int i = 0; i < _lines.Count; i++)
            {
                LineModel line = _lines[i];

                if (line.IsGap)
                {
                    bool show = position >= line.Start - TimeSpan.FromMilliseconds(GapLeadInMs) &&
                        position < line.End;
                    line.RevealTarget = show ? 1f : 0f;
                    if (!_animationEnabled)
                    {
                        line.Reveal = line.RevealTarget;
                    }

                    line.IsActive = position >= line.Start && position < line.End;
                    if (line.IsActive && focus < 0)
                    {
                        focus = i;
                    }

                    continue;
                }

                if (line.IsBackground)
                {
                    line.RevealTarget = position >= line.Start - TimeSpan.FromMilliseconds(BackgroundLeadInMs) ? 1f : 0f;
                    if (!_animationEnabled || jumped)
                    {
                        line.Reveal = line.RevealTarget;
                    }

                    continue;
                }

                line.IsActive = position >= line.Start && position <= line.End;
                if (line.Start <= position && line.Start >= stickyStart)
                {
                    sticky = i;
                    stickyStart = line.Start;
                }

                if (line.IsActive && focus < 0)
                {
                    focus = i;
                }
            }

            if (focus < 0 && sticky >= 0)
            {
                _lines[sticky].IsActive = true;
                focus = sticky;
            }

            _focusLine = focus;
            _focusOrdinal = focus >= 0 ? _lines[focus].Ordinal : -1;

            double nowMs = _animationTimeline.Elapsed.TotalMilliseconds;
            bool animationChanged = UpdateLineVisualTargets(nowMs);
            if (_animationEnabled && focus >= 0 && focus != previousFocus)
            {
                LineModel focusedLine = _lines[focus];
                if (!focusedLine.IsGap && !focusedLine.IsBackground)
                {
                    focusedLine.BounceStartedMs = nowMs;
                    focusedLine.HasBounceStarted = true;
                    animationChanged = true;
                }
            }

            return animationChanged;
        }

    }
}
