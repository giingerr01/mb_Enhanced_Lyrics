using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MusicBeePlugin
{
    public static class WordLrcParser
    {
        private static readonly Regex MetaDataRegex = new Regex(
            @"^\[(?<key>[a-zA-Z]+):(?<value>.*)\]$",
            RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(250));

        private static readonly Regex LineTimeStampsRegex = new Regex(
            @"\[(?<min>\d+):(?<sec>\d{2})(?:[.:,](?<ms>\d{1,3}))?\]",
            RegexOptions.Compiled,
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

            var lines = lrcContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            int lineIndex = 0;
            bool hasWordTimestamps = false;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0)
                {
                    continue;
                }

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

                string remainder = LineTimeStampsRegex.Replace(line, string.Empty).Trim();
                MatchCollection wordMatches = WordTimingRegex.Matches(remainder);
                if (wordMatches.Count == 0)
                {
                    lineIndex++;
                    continue;
                }

                var lineWords = new List<LyricWord>();
                string prefix = remainder.Substring(0, wordMatches[0].Index);

                foreach (Match wordMatch in wordMatches)
                {
                    if (!TryParseTimestamp(
                        wordMatch.Groups["min"].Value,
                        wordMatch.Groups["sec"].Value,
                        wordMatch.Groups["ms"].Value,
                        out TimeSpan startTime))
                    {
                        continue;
                    }

                    string text = wordMatch.Groups["word"].Value;
                    if (lineWords.Count == 0)
                    {
                        text = prefix + text;
                    }

                    if (string.IsNullOrWhiteSpace(text))
                    {
                        if (lineWords.Count > 0)
                        {
                            lineWords[lineWords.Count - 1].Text += text;
                        }

                        continue;
                    }

                    lineWords.Add(new LyricWord
                    {
                        StartTime = startTime,
                        Text = text,
                        LineIndex = lineIndex
                    });
                    hasWordTimestamps = true;
                }

                ApplyOffset(lineWords, result.Offset);
                AssignEndTimes(lineWords);
                result.Words.AddRange(lineWords);
                lineIndex++;
            }

            result.IsSynchronized = hasWordTimestamps;
            return result;
        }

        private static void ApplyOffset(List<LyricWord> words, TimeSpan offset)
        {
            if (offset == TimeSpan.Zero)
            {
                return;
            }

            foreach (LyricWord word in words)
            {
                TimeSpan shifted = word.StartTime - offset;
                word.StartTime = shifted < TimeSpan.Zero ? TimeSpan.Zero : shifted;
            }
        }

        private static void AssignEndTimes(List<LyricWord> words)
        {
            for (int i = 0; i < words.Count; i++)
            {
                TimeSpan nextStart = i + 1 < words.Count
                    ? words[i + 1].StartTime
                    : words[i].StartTime + TimeSpan.FromMilliseconds(400);

                words[i].EndTime = nextStart >= words[i].StartTime
                    ? nextStart
                    : words[i].StartTime + TimeSpan.FromMilliseconds(400);
            }
        }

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
