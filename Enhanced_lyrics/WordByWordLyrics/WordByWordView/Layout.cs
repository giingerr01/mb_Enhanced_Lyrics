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
        // Measures and wraps every line. Only runs when the lyrics, size, font or alignment change;
        // line positions are re-stacked every frame by RecomputeTops.
        private void EnsureLayout(Graphics graphics)
        {
            List<LyricWord> words = _lyrics.Words;
            int wordCount = words == null ? 0 : words.Count;
            if (_wordWidths == null ||
                _wordWidths.Length != wordCount ||
                _wordVisibleWidths == null ||
                _wordVisibleWidths.Length != wordCount)
            {
                _wordWidths = new float[wordCount];
                _wordVisibleWidths = new float[wordCount];
                for (int k = 0; k < wordCount; k++)
                {
                    _wordWidths[k] = -1f;
                }
            }

            float availableWidth = Math.Max(1, ClientSize.Width - HorizontalPadding * 2);
            float mainLineHeight = _lyricsFont.GetHeight(graphics) + 2;
            float backgroundLineHeight = _backgroundFont.GetHeight(graphics) + 2;

            foreach (LineModel line in _lines)
            {
                if (line.IsGap)
                {
                    line.Visuals.Clear();
                    line.LineHeight = mainLineHeight;
                    line.Height = mainLineHeight;
                    continue;
                }

                Font font = line.IsBackground ? _backgroundFont : _lyricsFont;
                float lineHeight = line.IsBackground ? backgroundLineHeight : mainLineHeight;

                line.Visuals.Clear();
                line.LineHeight = lineHeight;

                var row = new List<WordVisual>();
                var chunks = new List<WordVisual>();
                float rowWidth = 0;
                int rowIndex = 0;
                int i = line.FirstWord;

                while (i < line.EndWord)
                {
                    // Syllable chunks al + ways must stay togetherd gather chunks up to and
                    // this style of rendeirn is also i am copying from mornye application it wont look exactly as their cuz fo lang diff
                    chunks.Clear();
                    float chunkWidth = 0;
                    int j = i;
                    while (j < line.EndWord)
                    {
                        LyricWord word = _lyrics.Words[j];
                        if (_wordWidths[j] < 0f)
                        {
                            string text = word.Text;
                            string trimmed = text.TrimEnd();
                            float full = MeasureWord(graphics, text, font);
                            _wordWidths[j] = full;
                            _wordVisibleWidths[j] = trimmed.Length == text.Length
                                ? full
                                : MeasureWord(graphics, trimmed, font);
                        }

                        float width = _wordWidths[j];
                        chunks.Add(new WordVisual
                        {
                            Word = word,
                            Width = width,
                            VisibleWidth = _wordVisibleWidths[j]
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
                        row.Clear();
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
