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
        // ------------------------------------------------------------------ layout

        // Measures and wraps every line. Only runs when the lyrics, size, font or alignment change;
        // line positions are re-stacked every frame by RecomputeTops.
        private void EnsureLayout(Graphics graphics)
        {
            float availableWidth = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            float mainLineHeight = _lyricsFont.GetHeight(graphics) + 2;
            float backgroundLineHeight = _backgroundFont.GetHeight(graphics) + 2;

            foreach (LineModel line in _lines)
            {
                if (line.IsInterlude)
                {
                    line.LineHeight = mainLineHeight;
                    line.Height = mainLineHeight;
                    continue;
                }

                Font font = line.IsBackground ? _backgroundFont : _lyricsFont;
                float lineHeight = line.IsBackground ? backgroundLineHeight : mainLineHeight;

                line.Visuals.Clear();
                line.LineHeight = lineHeight;

                var row = new List<WordVisual>();
                float rowWidth = 0;
                int rowIndex = 0;
                int i = line.FirstWord;

                while (i < line.EndWord)
                {
                    // Syllable chunks ("al" + "ways ") must stay together: gather chunks up to and
                    // including the first one that ends with a space, and wrap that group as a unit.
                    var chunks = new List<WordVisual>();
                    float chunkWidth = 0;
                    int j = i;
                    while (j < line.EndWord)
                    {
                        LyricWord word = _lyrics.Words[j];
                        float width = MeasureWord(graphics, word.Text, font);
                        chunks.Add(new WordVisual
                        {
                            Word = word,
                            Width = width,
                            VisibleWidth = MeasureWord(graphics, word.Text.TrimEnd(), font)
                        });
                        chunkWidth += width;
                        j++;

                        if (word.Text.Length > 0 && char.IsWhiteSpace(word.Text[word.Text.Length - 1]))
                        {
                            break;
                        }
                    }

                    if (row.Count > 0 && rowWidth + chunkWidth > availableWidth)
                    {
                        CommitRow(line, row, rowWidth, availableWidth);
                        row = new List<WordVisual>();
                        rowWidth = 0;
                        rowIndex++;
                    }

                    foreach (WordVisual visual in chunks)
                    {
                        visual.X = rowWidth;
                        visual.Y = rowIndex * lineHeight;
                        row.Add(visual);
                        rowWidth += visual.Width;
                    }

                    i = j;
                }

                if (row.Count > 0)
                {
                    CommitRow(line, row, rowWidth, availableWidth);
                    rowIndex++;
                }

                line.Height = rowIndex * lineHeight;
            }
        }

        private void CommitRow(LineModel line, List<WordVisual> row, float rowWidth, float availableWidth)
        {
            StringAlignment alignment = GetRowAlignment(line);
            float alignmentOffset = alignment == StringAlignment.Center
                ? (availableWidth - rowWidth) / 2f
                : alignment == StringAlignment.Far ? availableWidth - rowWidth : 0;

            foreach (WordVisual visual in row)
            {
                visual.X = HorizontalPadding + alignmentOffset + visual.X;
                line.Visuals.Add(visual);
            }
        }

        private StringAlignment GetRowAlignment(LineModel line)
        {
            if (!_verseBasedAlignment)
            {
                return _alignment;
            }

            string voice = line.Voice;
            if (voice != null &&
                voice.Length > 1 &&
                (voice[0] == 'v' || voice[0] == 'V') &&
                int.TryParse(voice.Substring(1), out int verseNumber) &&
                verseNumber > 0)
            {
                return verseNumber % 2 == 1
                    ? StringAlignment.Near
                    : StringAlignment.Far;
            }

            return line.Ordinal % 2 == 0
                ? StringAlignment.Near
                : StringAlignment.Far;
        }

        private float MeasureWord(Graphics graphics, string text, Font font)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            return graphics.MeasureString(text, font, int.MaxValue, _textFormat).Width;
        }

    }
}
