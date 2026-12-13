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
using System.Drawing;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Windows.Forms;
using MusicBeePlugin.Enhanced_lyrics;

namespace MusicBeePlugin
{
    public partial class Plugin
    {
        private ContextMenuStrip _lyricsContextMenu;

        private void RefreshLyricsPanel()
        {
            RunOnUiThreadYouMf(() =>
            {
                // NOTE:
                // gotta fix some stale paint and syncronuous force paint event its not here chaing oder here breaks things so some thing unknown is happening that i havent found out!!
                _sweepLyricsViewControl?.Invalidate();
                _sweepLyricsViewControl?.Refresh();
                _wordLyricsViewControl?.Invalidate();
                _wordLyricsViewControl?.Refresh();

                LoadCurrentTrackLyrics();
                SyncPosition();
            });
        }

        // added header menu items for menu using GetMenuItems for this method the Method "GetMenuHeaderItmes()" doesnt work or it seems its been update to the one iam using
        // for my method dont change this method.The officail api from the boiler plate from officials and the one being used here are different,
        //or maybe i have downloded an old api boilder plate, do a qick search for this in future!!🙄
        //                            |
        //                           ^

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
        //paste lyrics is not implementd!!!
        public static void PasteLyrcis(string text)
        {
            //TODO: remember to use try catch method here tooo
            System.Windows.Forms.Clipboard.GetData(text);
            // System.Windows.Forms.Clipboard.GetText(_pastedLyrics);
        }

        // inthis plugin i am removing the header menu completely and make my own right click menu
        //the thign is the when placing the panel beneatch the track info panel the header menu adds a thich seprator that break seprates them to solve that i ve removed it completery so we can resize the panel and make the top
        //touch the bottom of the arwork so it feel like one whole element, i am thinking about making it toggleable
        //but problem is the header menu is a runtime component and icant jsutt add a toggle
        // for it wil try someting in future



        //i did trired to save a bool value of  headermenu toggle and untoggle header menu and with limitation it need to restart bcz the
        // header amneu created on startup so changing making it dynamic showes some glitches and of course it need to restart on every change


        private void CreateLyricsContextMenu()
        {
            _lyricsContextMenu = new ContextMenuStrip();
            // NOTE: as it is now it has a real bug
            // // for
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

            _lyricsContextMenu.Items.Add(refreshItem);
            _lyricsContextMenu.Items.Add(copyItem);

            _lyricsContextMenu.Opening += (s, e) =>
            {
                copyItem.Enabled =
                    !string.IsNullOrWhiteSpace(_currentRawLyrics);
            };

            // Attach to both lyrics views
            _sweepLyricsViewControl.ContextMenuStrip = _lyricsContextMenu;
            _wordLyricsViewControl.ContextMenuStrip = _lyricsContextMenu;
        }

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
