using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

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

    }
}