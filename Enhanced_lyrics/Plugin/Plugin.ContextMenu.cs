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
using System.Windows.Forms;

namespace MusicBeePlugin
{
    public partial class Plugin
    {

        private void RefreshLyricsPanel()
        {
            RunOnUiThreadYouMf(() =>
            {
                //NOTE: gotta fix some stale paint and syncronuous force paint event its not here chaing oder here breaks things so some thing unknown is happening that i havent found out!!
                _lineByLineLyricsViewControl?.Invalidate();
                _lineByLineLyricsViewControl?.Refresh();
                _wordLyricsViewControl?.Invalidate();
                _wordLyricsViewControl?.Refresh();

                LoadCurrentTrackLyrics();
                SyncPosition();
            });
        }

        public static void CopyLyrics(string text)
        {
            try
            {
                System.Windows.Forms.Clipboard.SetText(text);
            }
            catch (Exception ex)
            {
                Logger.Log("Failed to copy Lyrics From panel: " + ex);
            }
        }

        public static string PasteLyrics()
        {
            try
            {
                if (!System.Windows.Forms.Clipboard.ContainsText())
                {
                    return null;
                }

                return System.Windows.Forms.Clipboard.GetText(
                    System.Windows.Forms.TextDataFormat.UnicodeText);
            }
            catch (Exception ex)
            {
                Logger.Log("Failed to paste Lyrics into panel: " + ex);
                return null;
            }
        }

        private void ApplyPastedLyrics(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            try
            {
                _currentRawLyrics = text;

                if (WordLrcParser.ContainsWordTimestamps(text))
                {
                    _currentWordLyrics = WordLrcParser.Parse(text);
                    _currentLyrics = new ParsedLyrics();
                }
                else
                {
                    _currentWordLyrics = new WordByWordParsedLyrics();
                    _currentLyrics = LrcParser.Parse(text);
                }

                _lineByLineLyricsViewControl?.SetLyrics(_currentLyrics);
                _wordLyricsViewControl?.SetLyrics(_currentWordLyrics);
                UpdateLyricsViewVisibility();
                SyncPosition();
                UpdateTimerState();

                string sourceFileUrl = mbApiInterface.NowPlaying_GetFileUrl();
                if (!string.IsNullOrWhiteSpace(sourceFileUrl))
                {
                    _lyricsCache?.Save(sourceFileUrl, text);
                    if (mbApiInterface.Library_SetFileTag(
                        sourceFileUrl,
                        MetaDataType.Lyrics,
                        text))
                    {
                        mbApiInterface.Library_CommitTagsToFile(sourceFileUrl);
                    }
                    else
                    {
                        Logger.Log("Failed to save pasted lyrics to the current track.");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Failed to apply pasted Lyrics: " + ex);
            }
        }

        // inthis plugin i am removing the header menu completely and make my own right click menu
        //the thign is the when placing the panel beneatch the track info panel the header menu adds a thich seprator that break seprates them to solve that i ve removed it completery so we can resize the panel and make the top
        //touch the bottom of the arwork so it feel like one whole element, i am thinking about making it toggleable
        //but problem is the header menu is a runtime component and icant jsutt add a toggle
        // for it wil try someting in future



        //i did trired to save a bool value of  headermenu toggle and untoggle header menu and with limitation it need to restart bcz the
        // header amneu created on startup so changing making it dynamic showes some glitches and of course it need to restart on every change


        private ContextMenuStrip _lyricsContextMenu;
        private void CreateLyricsContextMenu()
        {
            _lyricsContextMenu = new ContextMenuStrip();
            // FIXME: as it is now it has a real bug
            // Order of taks in RefreshLyricsPanel() Calling Refresh() does a
            // force an immediate synchronous paint using the old lyrics/position before updates the first and drawing stale state on that forced repaint.

            var refreshItem = new ToolStripMenuItem(
                "Refresh Lyrics",
                null,
                (s, e) => RefreshLyricsPanel()
            );

            var copyItem = new ToolStripMenuItem(
                "Copy Lyrics",
                null,
                (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(_currentRawLyrics))
                    {
                        CopyLyrics(_currentRawLyrics);
                    }
                }
            );

            var pasteItem = new ToolStripMenuItem(
                "Paste Lyrics",
                null,
                (s, e) =>
                {
                    string pastedLyrics = PasteLyrics();
                    if (!string.IsNullOrWhiteSpace(pastedLyrics))
                    {
                        ApplyPastedLyrics(pastedLyrics);
                    }
                }
            );

            _lyricsContextMenu.Items.Add(refreshItem);
            _lyricsContextMenu.Items.Add(copyItem);
            _lyricsContextMenu.Items.Add(pasteItem);

            _lyricsContextMenu.Opening += (s, e) =>
            {
                copyItem.Enabled =
                    !string.IsNullOrWhiteSpace(_currentRawLyrics);
                try
                {
                    pasteItem.Enabled =
                        System.Windows.Forms.Clipboard.ContainsText();
                }
                catch (Exception ex)
                {
                    pasteItem.Enabled = false;
                    Logger.Log("Failed to check the clipboard: " + ex);
                }
            };

            // Attach to both lyrics views
            _lineByLineLyricsViewControl.ContextMenuStrip = _lyricsContextMenu;
            _wordLyricsViewControl.ContextMenuStrip = _lyricsContextMenu;
        }

        // added header menu items for menu using GetMenuItems for this method the Method "GetMenuHeaderItmes()" doesnt work or it seems its been update to the one iam using // for my method dont change this method.The officail api from the boiler plate from officials and the one being used here are different,
        //or maybe i have downloded an old api boilder plate, do a qick search for this in future!!🙄
        //                            |
        //                            |
        public List<ToolStripItem> GetMenuItems()
        {
            List<ToolStripItem> list = new List<ToolStripItem>();
            // TODO: check if the rmeovein the menuitems and setting the name blank hiders the header permanentrly?
            // list.Add(new ToolStripMenuItem("Reload Lyrics", null, (s, e) => LoadCurrentTrackLyrics()));
            // list.Add(new ToolStripMenuItem("Refresh panel", null, (s, e) => RefreshLyricsPanel()));
            // list.Add(new ToolStripSeparator());
            // list.Add(new ToolStripMenuItem("Copy Lyrics", null, (s, e) =>
            // {
            //     if (!string.IsNullOrWhiteSpace(_currentRawLyrics))
            //     {
            //         CopyLyrics(_currentRawLyrics);
            //     }
            // }));
            // // list.Add(new ToolStripMenuItem("Paste Lyrics", null, (s, e) =>
            // // {
            // //     if (!string.IsNullOrWhiteSpace(_pastedLyrics))
            // //     {
            // //         PasteLyrcis(_pastedLyrics);
            // //     }
            // // }));

            return list;
        }
        public void Uninstall()
        {
        }

    }
}
