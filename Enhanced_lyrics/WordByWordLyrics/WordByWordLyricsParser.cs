using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management.Instrumentation;
using System.Security.Permissions;
using System.Text.RegularExpressions;
using System.Timers;

namespace MusicBeePlugin
{
    public static class WordLrcParser
    {
        private static readonly Regex MetaDataRegex = new Regex(@"^\[(?<key>[a-zA-Z]+)]: (?<value>.*)\]$", RegexOptions.Compiled, TimeSpan.FromMilliseconds(250));

        private static readonly Regex LineTimeStampsRegex = new Regex(
            @"\[(?<min>\d{1,2}):(?<sec>\d{2})(?:\.(?<ms>\d{1,3}))?\]",
            RegexOptions.Compiled, TimeSpan.FromMilliseconds(250)
        );

        private static readonly Regex WordTimingRegex = new Regex(
            @"<(?<min>\d{1,2}):(?<sec>\d{2})(?:\.(?<ms>\d{1,3}))?>\s*(?<word>[^<]+?)", RegexOptions.Compiled, TimeSpan.FromMilliseconds(250)
        );

        public static WordByWordParsedLyrics Parse(string? lrcContent)
        {
            var result = new WordByWordParsedLyrics();
            if (string.IsNullOrWhiteSpace(lrcContent))
            {
                result.IsSynchronized = false;
                return result;
            }

            string[] lines = lrcContent.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int lineIndex = 0;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                Match metaMatch = MetaDataRegex.Match(line);
                if (metaMatch.Success)
                {
                    string key = metaMatch.Groups["key"].Value.Trim().ToLowerInvariant();
                    string value = metaMatch.Groups["value"].Value.Trim();

                    if (key == "offset")
                    {
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InstalledUICulture, out int offsetMs))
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

                var lineTimes = new List<TimeSpan>();
                foreach (Match ltMatch in LineTimeStampsRegex.Matches(line))
                {
                    if (TryParseTimestamp(
                        ltMatch.Groups["min"].Value,
                        ltMatch.Groups["sec"].Value,
                        ltMatch.Groups["ms"].Value,
                        out TimeSpan ts
                    ))
                    {
                        lineTimes.Add(ts);
                    }
                }

                string remainder = LineTimeStampsRegex.Replace(line, string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(remainder))
                {
                    continue;
                }

            }

        }

    }
}