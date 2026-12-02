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
        // ------------------------------------------------------------------ model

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
            TimeSpan sungUntil = TimeSpan.Zero;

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

                if (!line.IsBackground &&
                    (line.Start - sungUntil).TotalSeconds >= InterludeMinGapSeconds)
                {
                    _lines.Add(new LineModel
                    {
                        IsInterlude = true,
                        Start = sungUntil,
                        End = line.Start,
                        Ordinal = mainOrdinal,
                        Reveal = 0f,
                        RevealTarget = 0f
                    });
                }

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
                if (line.End > sungUntil)
                {
                    sungUntil = line.End;
                }

                i = end;
            }
        }

        // Decides which main lines are lit and which background lines should be showing.
        //  - A main line is active from its first word to its last word, so overlapping lines
        //    (duets) are lit at the same time.
        //  - Between lines, the most recently started main line stays lit.
        //  - A background line shows from just before its first word until shortly after its last.
        private void UpdateActivity(TimeSpan position)
        {
            int sticky = -1;
            TimeSpan stickyStart = TimeSpan.MinValue;
            int focus = -1;
            int interlude = -1;

            for (int i = 0; i < _lines.Count; i++)
            {
                LineModel line = _lines[i];

                if (line.IsInterlude)
                {
                    bool inside = position >= line.Start && position < line.End;
                    bool show = inside &&
                        position < line.End - TimeSpan.FromMilliseconds(InterludeLeadOutMs);
                    line.RevealTarget = show ? 1f : 0f;
                    if (!_animationEnabled)
                    {
                        line.Reveal = line.RevealTarget;
                    }

                    if (inside)
                    {
                        interlude = i;
                    }

                    continue;
                }

                if (line.IsBackground)
                {
                    bool show = position >= line.Start - TimeSpan.FromMilliseconds(BackgroundLeadInMs) &&
                        position <= line.End + TimeSpan.FromMilliseconds(BackgroundHoldMs);
                    line.RevealTarget = show ? 1f : 0f;
                    if (!_animationEnabled)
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

            if (focus < 0)
            {
                if (interlude >= 0)
                {
                    focus = interlude;
                }
                else if (sticky >= 0)
                {
                    _lines[sticky].IsActive = true;
                    focus = sticky;
                }
            }

            _focusLine = focus;
            _focusOrdinal = focus >= 0 ? _lines[focus].Ordinal : -1;
        }

    }
}
