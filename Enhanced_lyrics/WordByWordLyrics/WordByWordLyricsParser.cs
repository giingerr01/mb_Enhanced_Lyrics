using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MusicBeePlugin
{
    //   LyricWord:               TimeSpan StartTime, TimeSpan? EndTime, string Text, int LineIndex,
    //                            string Voice, bool IsBackground
    //   WordByWordParsedLyrics:  bool IsSynchronized, TimeSpan Offset,
    public static class WordLrcParser
    {
        // "(Going up)" -> "Going up" for background vocals.
        private const bool StripBackgroundParentheses = true;

        private static readonly TimeSpan FallbackWordDuration = TimeSpan.FromMilliseconds(400);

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
            @"\[(?<min>\d+):(?<sec>\d{2})(?:[.:,](?<ms>\d{1,3}))?\]",
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(250));

        private static readonly Regex VoiceTagRegex = new Regex(
            @"^(?<voice>v\d+):\s*",
            RegexOptions.Compiled | RegexOptions.IgnoreCase,
            TimeSpan.FromMilliseconds(250));

        private static readonly Regex WordTimingRegex = new Regex(
            @"<(?<min>\d+):(?<sec>\d{2})(?:[.:,](?<ms>\d{1,3}))?>(?<word>[^<]*)",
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
                }

                // Pull off the voice tag so it never ends up inside the first word.
                Match voiceMatch = VoiceTagRegex.Match(body);
                if (voiceMatch.Success)
                {
                    voice = voiceMatch.Groups["voice"].Value;
                    body = body.Substring(voiceMatch.Length);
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

                if (text.Length == 0)
                {
                    // Bare <timestamp> with no text = end time of the previous word.
                    if (lineWords.Count > 0)
                    {
                        lineWords[lineWords.Count - 1].EndTime = timestamp;
                    }

                    continue;
                }

                if (string.IsNullOrWhiteSpace(text))
                {
                    // Whitespace-only chunk: keep the space on the previous word.
                    if (lineWords.Count > 0)
                    {
                        LyricWord previous = lineWords[lineWords.Count - 1];
                        previous.Text += text;

                        if ((!previous.EndTime.HasValue || previous.EndTime.Value <= previous.StartTime) &&
                            timestamp > previous.StartTime)
                        {
                            previous.EndTime = timestamp;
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

        // Removes the "(" at the start and the ")" at the end of a background line.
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

        // Words that got an explicit end time from the file keep it.
        // Otherwise: end at the next word's start, or a short fallback for the last word.
        private static void AssignEndTimes(List<LyricWord> words)
        {
            for (int i = 0; i < words.Count; i++)
            {
                LyricWord word = words[i];

                if (word.EndTime.HasValue && word.EndTime.Value > word.StartTime)
                {
                    continue;
                }

                if (i + 1 < words.Count && words[i + 1].StartTime > word.StartTime)
                {
                    word.EndTime = words[i + 1].StartTime;
                }
                else
                {
                    word.EndTime = word.StartTime + FallbackWordDuration;
                }
            }
        }

        // LRC convention: positive offset makes lyrics appear sooner, so subtract it.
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

        // The fraction after the dot is a decimal fraction: ".6" = 600 ms, ".36" = 360 ms, ".362" = 362 ms.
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