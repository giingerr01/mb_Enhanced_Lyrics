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
        public int OnDockablePanelCreated(Control panel)
        {
            if (panel == null)
            {
                return 0;
            }

            // Non-presence of these three lines has caused me so much Pain;
            try
            {
                if (panel.InvokeRequired)
                {
                    return (int)panel.Invoke(new Func<int>(() => OnDockablePanelCreated(panel)));
                }
            }
            catch (Exception ex)
            {
                Logger.Log("OnDockablePanel creation Failed: " + ex.Message);
                return 0;
            }

            // System.Diagnostics.Debug.WriteLine("<OnDocablePanelCreated()>: thread " + System.Threading.Thread.CurrentThread.ManagedThreadId);
            _dockablePanel = panel;
            if (_positionTimer == null)
            {
                _positionTimer = new System.Windows.Forms.Timer
                {
                    Interval = 33,
                };

                _positionTimer.Tick += PositionTimer_Tick;
            }
            if (!HasCurrentLyrics())
            {
                try
                {
                    string sourceFileUrl = mbApiInterface.NowPlaying_GetFileUrl();
                    if (_lyricsCache != null &&
                        _lyricsCache.TryGetLyrics(sourceFileUrl, out string cachedLyrics))
                    {
                        ApplyLyrics(cachedLyrics, sourceFileUrl);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log("Failed to load startup lyrics cache: " + ex);
                }
            }
            _lineByLineLyricsViewControl?.Dispose();
            _wordLyricsViewControl?.Dispose();
            _lineByLineLyricsViewControl = new LineByLineLyricsViewControl { Dock = DockStyle.Fill };
            _wordLyricsViewControl = new WordByWordLyricsViewControl { Dock = DockStyle.Fill };
            _lineByLineLyricsViewControl.SeekRequested += SeekToLyricsPosition;
            _wordLyricsViewControl.SeekRequested += SeekToLyricsPosition;
            CreateLyricsContextMenu();

            //ge the skin color for the background panel
            _lyricsPanelBackgroundColor = GetSkinPanelBackgroundColor();
            _lyricsPanelForegroundColor = GetSkinForeColor();

            //all intailization
            _lineByLineLyricsViewControl.SetFontSize(_fontSize, _font, _fontStyle);
            _lineByLineLyricsViewControl.SetLyricsAlignment(_lyricsAlignment);
            _lineByLineLyricsViewControl.SetLyrics(_currentLyrics);

            //all intailization
            // for the word by word lyrics view
            _wordLyricsViewControl.SetFontSize(_fontSize, _font, _fontStyle);
            _wordLyricsViewControl.SetLyricsAlignment(_lyricsAlignment);
            _wordLyricsViewControl.SetVerseBasedAlignment(_verseBasedAlignment);
            _wordLyricsViewControl.SetAnimationEnabled(_wordAnimationEnabled);
            _wordLyricsViewControl.SetLyrics(_currentWordLyrics);
            ApplyLyricsPalette();
            panel.Controls.Add(_lineByLineLyricsViewControl);
            panel.Controls.Add(_wordLyricsViewControl);
            UpdateLyricsViewVisibility();
            RefreshLyricsBackdrop();

            //makeing  sure that the lyrics are loaded even if plugin startup fired bfore panel creating
            if (!HasCurrentLyrics())
            {
                LoadCurrentTrackLyrics();
            }

            UpdateTimerState();
            SyncPosition();
            return 0;   // < 0: resizable, fills the space the panel is docked to
        }

        private void PositionTimer_Tick(object sender, EventArgs e)
        {
            // 0 free 1 a tick is queued
            // System.Diagnostics.Debug.WriteLine("<PositionTimer_Elapsed()>: thread " + System.Threading.Thread.CurrentThread.ManagedThreadId);
            SyncPosition();
        }

        //get skin fore  color for the texts
        private Color GetSkinPanelBackgroundColor()
        {
            try
            {
                return Color.FromArgb(mbApiInterface.Setting_GetSkinElementColour(
                    SkinElement.SkinSubPanel,
                    ElementState.ElementStateDefault,
                    ElementComponent.ComponentBackground));
            }
            catch (Exception ex)
            {
                Logger.Log("Error Getting Skin Background Color: " + ex.Message);
                return Color.White;
            }
        }

        private Color GetSkinForeColor()
        {
            try
            {
                return Color.FromArgb(mbApiInterface.Setting_GetSkinElementColour(
                    SkinElement.SkinSubPanel,
                    ElementState.ElementStateDefault,
                    ElementComponent.ComponentForeground
                ));
            }
            catch (Exception ex)
            {
                Logger.Log("Error Getting Skin Foreground Color: " + ex.Message);
                return Color.Black;
            }
        }

        private void ApplyLyricsPalette()
        {
            Color backgroundColor = _useCustomPanelSettings
                ? _lyricsPanelBackgroundColor
                : DefaultLyricsBackgroundColor;
            Color activeColor = _useCustomPanelSettings
                ? (_useCustomColor ? _activeColor : Color.Black)
                : Color.White;
            Color inactiveColor = _useCustomPanelSettings
                ? _lyricsPanelForegroundColor
                : DefaultLyricsInactiveColor;

            if (_lineByLineLyricsViewControl != null && !_lineByLineLyricsViewControl.IsDisposed)
            {
                _lineByLineLyricsViewControl.BackColor = backgroundColor;
                _lineByLineLyricsViewControl.SetActiveColor(activeColor);
                _lineByLineLyricsViewControl.SetInActiveColor(inactiveColor);
                _lineByLineLyricsViewControl.SetDistanceDimmingEnabled(_useCustomPanelSettings);
                _lineByLineLyricsViewControl.SetArtworkBackdropEnabled(!_useCustomPanelSettings);
            }

            if (_wordLyricsViewControl != null && !_wordLyricsViewControl.IsDisposed)
            {
                _wordLyricsViewControl.BackColor = backgroundColor;
                _wordLyricsViewControl.SetActiveColor(activeColor);
                _wordLyricsViewControl.SetInActiveColor(inactiveColor);
                _wordLyricsViewControl.SetDistanceDimmingEnabled(_useCustomPanelSettings);
                _wordLyricsViewControl.SetArtworkBackdropEnabled(!_useCustomPanelSettings);
            }
        }


        public void Close(PluginCloseReason reason)
        {
            if (_positionTimer != null)
            {
                _positionTimer.Stop();
                _positionTimer.Dispose();
            }
            _lineByLineLyricsViewControl?.Dispose();
            _wordLyricsViewControl?.Dispose();
            _lyricsContextMenu?.Dispose();
            _positionTimer = null;
            _dockablePanel = null;
            _lyricsContextMenu = null;
            _lineByLineLyricsViewControl = null;
            _wordLyricsViewControl = null;
        }

        private void RunOnUiThreadYouMf(Action action)
        {

            Control uiControl = _dockablePanel;

            //NOTE: if dockable panel exsists but it is already disposed our lyris contorl wont Fallback to control

            //DONE: Make sure to review it! banty and clean up the comments before meging
            if (uiControl == null || uiControl.IsDisposed)

            {
                uiControl = _lineByLineLyricsViewControl;
            }

            if (uiControl == null || uiControl.IsDisposed)
            {
                return;
            }

            try
            {
                if (uiControl.InvokeRequired)
                {
                    uiControl.BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch (InvalidOperationException ex)
            {
                Logger.Log("Ui dispatch failed: " + ex.Message);
            }





            // Control uiControl = _dockablePanel ?? (Control)_lineByLineLyricsViewControl;
            // if (uiControl != null && uiControl.InvokeRequired)
            // {
            //     uiControl.BeginInvoke(action);
            // }
            // else
            // {
            //     action();
            // }
        }

        // refresh handler for menu item in header
    }
}
