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
using System.Globalization;
using System.Text.RegularExpressions;

namespace MusicBeePlugin
{
    // Members this parser expects on your model classes:
    //   LyricWord:               TimeSpan StartTime, TimeSpan? EndTime, string Text, int LineIndex,
    //                            string Voice, bool IsBackground, bool HasExplicitEnd
    //   WordByWordParsedLyrics:  bool IsSynchronized, TimeSpan Offset,
    //                            Dictionary<string,string> Metadata, List<LyricWord> Words
    public static class WordLrcParser
    {
        // "(Going up)" -> "Going up" for background vocals.
        private const bool StripBackgroundParentheses = true;

        // Last resort for a word with no usable end time (same value Mornye uses).
        private static readonly TimeSpan FallbackWordDuration = TimeSpan.FromMilliseconds(650);

        private static readonly Regex MetaDataRegex = new Regex(
            @"^\[(?<key>[a-zA-Z]+):(?<value>.*)\]$",
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(250));

        // Background vocal line: [bg:<time>word <time><time>word ... <time>]
        // Must be tested before MetaDataRegex, which would otherwise swallow it as a header tag.
        private static readonly Regex BackgroundLineRegex = new Regex(
            @"^\[bg:(?<body>.*)\]$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase,
            TimeSpan.FromMilliseconds(250));

        private static readonly Regex LineTimeStampsRegex = new Regex(
            @"\[(?<min>\d{1,3}):(?<sec>\d{1,2})(?:[.:,](?<ms>\d{1,3}))?\]",
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(250));

        // Voice/agent tag such as "v1:". It may come first ("v1:<00:26.252>Word") or after
        // leading word stamps ("<00:26.252>v1:Word"); the stamps are kept, the tag is removed.
        private static readonly Regex VoiceTagRegex = new Regex(
            @"^(?<lead>(?:\s*<\d{1,3}:\d{1,2}(?:[.:,]\d{1,3})?>)*)\s*(?<voice>v[1-9]\d*):[ \t]*",
            RegexOptions.Compiled | RegexOptions.IgnoreCase,
            TimeSpan.FromMilliseconds(250));

        private static readonly Regex WordTimingRegex = new Regex(
            @"<(?<min>\d{1,3}):(?<sec>\d{1,2})(?:[.:,](?<ms>\d{1,3}))?>(?<word>[^<]*)",
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(250));

        public static bool ContainsWordTimestamps(string lrcContent)
        {
            return !string.IsNullOrWhiteSpace(lrcContent) &&
                WordTimingRegex.IsMatch(lrcContent);
        }

        public static WordByWordParsedLyrics Parse(string lrcContent)
        {
            var result = new WordByWordParsedLyrics { IsSynchronized = false };
            if (string.IsNullOrWhiteSpace(lrcContent))
            {
                return result;
            }

            string[] lines = lrcContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            int lineIndex = 0;
            bool hasWordTimestamps = false;
            var blankStamps = new List<TimeSpan>();

            // Background lines belong to the main line that precedes them in the file.
            int lastMainLineIndex = -1;
            string lastMainVoice = null;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                string body;
                string voice;
                bool isBackground;

                Match bgMatch = BackgroundLineRegex.Match(line);
                if (bgMatch.Success)
                {
                    body = bgMatch.Groups["body"].Value.Trim();
                    isBackground = lastMainLineIndex >= 0; // a bg line with nothing before it is treated as a normal line
                    voice = lastMainVoice;
                }
                else
                {
                    // Header tags: [ti:...], [ar:...], [by:...], [offset:...]
                    Match metadataMatch = MetaDataRegex.Match(line);
                    if (metadataMatch.Success)
                    {
                        string key = metadataMatch.Groups["key"].Value.ToLowerInvariant();
                        string value = metadataMatch.Groups["value"].Value.Trim();

                        if (key == "offset")
                        {
                            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int offsetMs))
                            {
                                result.Offset = TimeSpan.FromMilliseconds(offsetMs);
                            }
                        }
                        else
                        {
                            result.Metadata[key] = value;
                        }

                        continue;
                    }

                    // Strip the line-level [mm:ss.xxx] stamp(s); word stamps carry the real timing.
                    body = LineTimeStampsRegex.Replace(line, string.Empty).Trim();
                    isBackground = false;
                    voice = null;

                    if (body.Length == 0)
                    {
                        foreach (Match match in LineTimeStampsRegex.Matches(line))
                        {
                            if (TryParseTimestamp(
                                match.Groups["min"].Value,
                                match.Groups["sec"].Value,
                                match.Groups["ms"].Value,
                                out TimeSpan timestamp))
                            {
                                blankStamps.Add(timestamp);
                            }
                        }

                        lineIndex++;
                        continue;
                    }
                }

                // Pull off the voice tag so it never ends up inside the first word.
                Match voiceMatch = VoiceTagRegex.Match(body);
                if (voiceMatch.Success)
                {
                    voice = voiceMatch.Groups["voice"].Value.ToLowerInvariant();
                    string lead = voiceMatch.Groups["lead"].Value.Replace(" ", string.Empty).Replace("\t", string.Empty);
                    body = lead + body.Substring(voiceMatch.Length);
                }

                List<LyricWord> lineWords = ParseWords(body, lineIndex, voice, isBackground);

                if (isBackground && StripBackgroundParentheses)
                {
                    StripParentheses(lineWords);
                }

                if (lineWords.Count == 0)
                {
                    lineIndex++;
                    continue;
                }

                AssignEndTimes(lineWords);
                ApplyOffset(lineWords, result.Offset);
                result.Words.AddRange(lineWords);
                hasWordTimestamps = true;

                if (!isBackground)
                {
                    lastMainLineIndex = lineIndex;
                    lastMainVoice = voice;
                }

                lineIndex++;
            }

            foreach (TimeSpan timestamp in blankStamps)
            {
                result.BlankStamps.Add(ClampToZero(timestamp - result.Offset));
            }

            result.BlankStamps.Sort();
            result.IsSynchronized = hasWordTimestamps;
            return result;
        }

        private static List<LyricWord> ParseWords(string body, int lineIndex, string voice, bool isBackground)
        {
            var lineWords = new List<LyricWord>();

            MatchCollection wordMatches = WordTimingRegex.Matches(body);
            if (wordMatches.Count == 0)
            {
                return lineWords;
            }

            // Any untimed text before the first <timestamp> joins the first word.
            string prefix = body.Substring(0, wordMatches[0].Index);
            bool prefixPending = prefix.Length > 0;

            foreach (Match wordMatch in wordMatches)
            {
                if (!TryParseTimestamp(
                    wordMatch.Groups["min"].Value,
                    wordMatch.Groups["sec"].Value,
                    wordMatch.Groups["ms"].Value,
                    out TimeSpan timestamp))
                {
                    continue;
                }

                string text = wordMatch.Groups["word"].Value;

                if (prefixPending)
                {
                    text = prefix + text;
                    prefixPending = false;
                }

                if (string.IsNullOrWhiteSpace(text))
                {
                    if (lineWords.Count > 0)
                    {
                        LyricWord previous = lineWords[lineWords.Count - 1];
                        previous.Text += text;

                        if (!previous.EndTime.HasValue && timestamp >= previous.StartTime)
                        {
                            previous.EndTime = timestamp;
                            previous.HasExplicitEnd = true;
                        }
                    }

                    continue;
                }

                lineWords.Add(new LyricWord
                {
                    StartTime = timestamp,
                    Text = text,
                    LineIndex = lineIndex,
                    Voice = voice,
                    IsBackground = isBackground
                });
            }

            return lineWords;
        }

        // Removes the fucking brackets for bg voices in lyrics as though mornye and archive tune keeps them but we will remove them"(" at the start and the ")" at the end of a background line.
        private static void StripParentheses(List<LyricWord> words)
        {
            if (words.Count == 0)
            {
                return;
            }

            LyricWord first = words[0];
            if (first.Text.StartsWith("(", StringComparison.Ordinal))
            {
                first.Text = first.Text.Substring(1);
            }

            LyricWord last = words[words.Count - 1];
            string trimmed = last.Text.TrimEnd();
            if (trimmed.EndsWith(")", StringComparison.Ordinal))
            {
                last.Text = trimmed.Substring(0, trimmed.Length - 1) + last.Text.Substring(trimmed.Length);
            }

            words.RemoveAll(w => w.Text.Length == 0);
        }

        private static void AssignEndTimes(List<LyricWord> words)
        {
            if (words.Count == 0)
            {
                return;
            }

            TimeSpan? lineEnd = words[words.Count - 1].EndTime;

            for (int i = 0; i < words.Count; i++)
            {
                LyricWord word = words[i];

                if (word.EndTime.HasValue && word.EndTime.Value >= word.StartTime)
                {
                    continue;
                }

                word.HasExplicitEnd = false;

                if (i + 1 < words.Count && words[i + 1].StartTime > word.StartTime)
                {
                    word.EndTime = words[i + 1].StartTime;
                }
                else if (lineEnd.HasValue && lineEnd.Value > word.StartTime)
                {
                    word.EndTime = lineEnd.Value;
                }
                else
                {
                    word.EndTime = word.StartTime + FallbackWordDuration;
                }
            }
        }

        // LRC convention positive offset makes lyrics appear sooner i am we subtrackitng tit.
        private static void ApplyOffset(List<LyricWord> words, TimeSpan offset)
        {
            if (offset == TimeSpan.Zero)
            {
                return;
            }

            foreach (LyricWord word in words)
            {
                word.StartTime = ClampToZero(word.StartTime - offset);
                if (word.EndTime.HasValue)
                {
                    word.EndTime = ClampToZero(word.EndTime.Value - offset);
                }
            }
        }

        private static TimeSpan ClampToZero(TimeSpan value)
        {
            return value < TimeSpan.Zero ? TimeSpan.Zero : value;
        }

        // The point after the dot is a point fraction: ".6" = 600 ms, ".36" = 360 ms, ".362" = 362 ms.
        private static bool TryParseTimestamp(
            string minutesText,
            string secondsText,
            string millisecondsText,
            out TimeSpan timestamp)
        {
            timestamp = TimeSpan.Zero;

            if (!int.TryParse(minutesText, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) ||
                !int.TryParse(secondsText, NumberStyles.None, CultureInfo.InvariantCulture, out int seconds) ||
                seconds > 59)
            {
                return false;
            }

            int milliseconds = 0;
            if (millisecondsText.Length > 0)
            {
                if (!int.TryParse(millisecondsText, NumberStyles.None, CultureInfo.InvariantCulture, out int fraction))
                {
                    return false;
                }

                milliseconds = millisecondsText.Length == 1
                    ? fraction * 100
                    : millisecondsText.Length == 2 ? fraction * 10 : fraction;
            }

            timestamp = TimeSpan.FromMinutes(minutes) +
                TimeSpan.FromSeconds(seconds) +
                TimeSpan.FromMilliseconds(milliseconds);
            return true;
        }
    }
}