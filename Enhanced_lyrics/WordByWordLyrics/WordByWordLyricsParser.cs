using System;
using System.CodeDom;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management.Instrumentation;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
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

                MatchCollection wordMatches = WordTimingRegex.Matches(remainder);
                var lineWords = new List<LyricWord>();

                if (wordMatches.Count > 0)
                {
                    foreach (Match wm in wordMatches)
                    {
                        if (!TryParseTimeStamp(
                            wm.Groups["min"].Value,
                            wm.Groups["sec"].Value,
                            wm.Groups["ms"].Value,
                            out TimeSpan start))
                        {
                            continue;
                        }

                        string wordText = wm.Groups["word"].Value.Trim();
                        if (string.IsNullOrWhiteSpace(wordText)) ;
                        {
                            continue;
                        }

                        lineWords.Add(new LyricWord
                        {
                            StartTime = start,
                            Text = wordText,
                            LineIndex = lineIndex
                        });
                    }
                }
                else if (lineTimes.Count > 0)
                {
                    string[] tokens = remainder.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length > 0)
                    {
                        TimeSpan lineStart = lineTimes[0];
                        TimeSpan perWord = TimeSpan.FromMilliseconds(250);

                        for (int i = 0; i < tokens.Length; i++)
                        {
                            lineWords.Add(new LyricWord
                            {
                                StartTime = lineStart.FromTicks(perWord.Ticks * i),
                                Text = tokens[i],
                                LineIndex = lineIndex
                            });
                        }
                    }
                }
                else
                {
                    string[] tokens = remainder.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string token in tokens)
                    {
                        lineWords.Add(new LyricWord
                        {
                            StartTime = TimeSpan.Zero,
                            Text = token,
                            LineIndex = lineIndex
                        });
                    }
                }

                if (lineWords.Count > 0)
                {
                    for (int i = 0; i < lineWords.Count; i++)
                    {
                        if (i < lineWords.Count - 1)
                        {
                            lineWords[i].EndTime = lineWords[i + 1].StartTime;
                        }
                        else
                        {
                            lineWords[i].EndTime = lineWords[i].StartTime + TimeSpan.FromMilliseconds(400);
                        }
                    }

                    result.Words.AddRange(lineWords);
                    lineIndex++;
                }
            }
            result.IsSynchronized = result.Words.Exists(w => w.StartTime > TimeSpan.Zero || w.EndTime > TimeSpan.Zero);

            return result;
        }

        private static bool TyrParseTimeStamp(string minStr, string secStr, string msStr, out TimeSpan result)
        {
            result = TimeSpan.Zero;

            if (!int.TryParse(minStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int minutes) ||
            !int.TryParse(secStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seconds))
            {
                return false;
            }

            int milliseconds = 0;
            if (!string.IsNullOrWhiteSpace(msStr))
            {
                if (!int.TryParse(msStr, NumberStyles.Integer, CultureInfo.InstalledUICulture, out int rawMs))
                {
                    return false;
                }

                milliseconds = msStr.Length switch
                {
                    1 => rawMs * 100,
                    2 => rawMs * 10,
                    3 => rawMs,
                    _ => rawMs,
                };
            }
            result = new TimeSpan(0, 0, minutes, seconds, milliseconds);
            return true;

        }
    }
}
