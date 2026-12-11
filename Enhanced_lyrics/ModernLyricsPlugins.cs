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
//ModernLyricsPlugin.cs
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
        private int _fontSize = 10;
        private Control _dockablePanel;
        private LRCSettings lrcSettings;
        private bool _verseBasedAlignment;
        private string _font = "Lucida Sans";
        private Color _bgColor = Color.White;
        private bool _showPanelHeader = false;
        private bool _useCustomColor = false;
        private bool _useCustomPanelSettings;
        private bool _animationEnabled = true;
        private Color _activeColor = Color.Black;
        private Color _inactiveColor = Color.Gray;
        private bool _wordAnimationEnabled = true;
        private Color _lyricsPanelBackgroundColor = Color.White;
        private Color _lyricsPanelForegroundColor = Color.Black;
        private static readonly Color DefaultLyricsBackgroundColor = Color.FromArgb(24, 24, 24);
        private static readonly Color DefaultLyricsInactiveColor = Color.FromArgb(128, 255, 255, 255);
        private System.Timers.Timer _positionTimer;
        private PluginInfo about = new PluginInfo();
        private MusicBeeApiInterface mbApiInterface;
        private SweepLyricsViewControl _sweepLyricsViewControl;
        private WordByWordLyricsViewControl _wordLyricsViewControl;
        private FontStyle _fontStyle = FontStyle.Regular;
        private JObject Settings { get; set; } = new JObject();
        private ParsedLyrics _currentLyrics = new ParsedLyrics();
        private WordByWordParsedLyrics _currentWordLyrics = new WordByWordParsedLyrics();
        private string _currentRawLyrics = string.Empty;
        private StringAlignment _lyricsAlignment = StringAlignment.Center;

        public PluginInfo Initialise(IntPtr apiInterfacePtr)
        {
            Logger.Log("Plugin Intialized!");
            System.Diagnostics.Debug.WriteLine("<Inialize()>: thread " + System.Threading.Thread.CurrentThread.ManagedThreadId);
            mbApiInterface = new MusicBeeApiInterface();
            mbApiInterface.Initialise(apiInterfacePtr);

            // storage
            string settingsPath = mbApiInterface.Setting_GetPersistentStoragePath();
            string LRCSettingsFolder = Path.Combine(settingsPath, "LrcSettings");
            Directory.CreateDirectory(LRCSettingsFolder);

            string jsonFilePath = Path.Combine(LRCSettingsFolder, "LrcSettings.json");
            JObject settingsJson = new JObject();
            if (File.Exists(jsonFilePath))
            {
                try
                {
                    settingsJson = JObject.Parse(File.ReadAllText(jsonFilePath));
                }
                catch (Exception ex)
                {
                    settingsJson = new JObject();
                    Logger.Log("Error while reading: " + ex.Message);
                }
            }
            //assining the path for the logge as the same folder for the settings folder
            Logger.FilePath = Path.Combine(LRCSettingsFolder, "LrcSettingsLog.log");

            JObject lyricsSettings = settingsJson["Lyrics-Settings"] as JObject
            ?? new JObject();
            Settings = lyricsSettings;
            LoadSettings();
            about.PluginInfoVersion = 1;
            //blanck name for testing
            about.Name = "ELRC LYRICS";
            about.Description = "Enhanced synchronized (ELRC) lyrics panel.";
            about.Author = "Aditya Sharma (giingerr01)";
            about.TargetApplication = "";
            about.Type = PluginType.PanelView;
            about.VersionMajor = 2;
            about.VersionMinor = 5;
            about.Revision = 3;
            about.MinInterfaceVersion = MinInterfaceVersion;
            about.MinApiRevision = MinApiRevision;
            about.ReceiveNotifications = (ReceiveNotificationFlags.PlayerEvents | ReceiveNotificationFlags.TagEvents);
            about.ConfigurationPanelHeight = 120;
            return about;
        }


        public void SaveSettings()
        {
            // Settings["FontSize"] = _fontSize;
            // Settings["Font"] = _font;

            string settingsPath = mbApiInterface.Setting_GetPersistentStoragePath();
            string LRCSettingsFolder = Path.Combine(settingsPath, "LrcSettings");
            Directory.CreateDirectory(LRCSettingsFolder);
            string jsonFilePath = Path.Combine(LRCSettingsFolder, "LrcSettings.json");
            JObject settingsJson = new JObject();

            if (File.Exists(jsonFilePath))
            {
                try
                {
                    settingsJson = JObject.Parse(File.ReadAllText(jsonFilePath));
                }
                catch (Exception ex)
                {
                    Logger.Log("Error reading settings: " + ex.Message);

                }
            }
            JObject lyricsSettings = settingsJson["Lyrics-Settings"] as JObject ?? new JObject();

            // property to be saved
            lyricsSettings["FontSize"] = _fontSize;
            lyricsSettings["Font"] = _font;
            lyricsSettings["ActiveColor"] = ColorTranslator.ToHtml(_activeColor);
            lyricsSettings["FontStyle"] = _fontStyle.ToString();
            lyricsSettings["UseCustomColor"] = _useCustomColor;
            lyricsSettings["UseCustomPanelSettings"] = _useCustomPanelSettings;
            lyricsSettings["LyricsAlignment"] = _lyricsAlignment.ToString();
            lyricsSettings["VerseBasedAlignment"] = _verseBasedAlignment;
            lyricsSettings["AnimationEnabled"] = _animationEnabled;
            lyricsSettings["WordAnimationEnabled"] = _wordAnimationEnabled;

            //attach the root
            settingsJson["Lyrics-Settings"] = lyricsSettings;

            File.WriteAllText(jsonFilePath, settingsJson.ToString(Formatting.Indented));

            //log success
            Logger.Log("Settings Saved!! IN Settings FIle");
        }
        public bool Configure(IntPtr panelHandle)
        {
            if (panelHandle == IntPtr.Zero)
            {
                return false;
            }

            Control configPanel = Control.FromHandle(panelHandle);
            if (configPanel == null)
            {
                return false;
            }

            configPanel.Controls.Clear();

            _bgColor = GetSettingsPanelBgColor();
            lrcSettings = new LRCSettings(
                _font, _fontSize, _bgColor, _fontStyle, _activeColor, _useCustomColor, _useCustomPanelSettings,
                _lyricsAlignment, _verseBasedAlignment, _animationEnabled, _wordAnimationEnabled, _showPanelHeader)
            {
                Dock = DockStyle.Fill
            };

            System.Diagnostics.Debug.WriteLine(
                $"LRCSettings null: {lrcSettings == null}");


            lrcSettings.FontSelectionChanged += (font, size, fontStyle) =>
            {
                _font = font;
                _fontSize = size;
                _fontStyle = fontStyle;

                SaveSettings();

                RunOnUiThreadYouMf(() =>
                {
                    _sweepLyricsViewControl?.SetFontSize(_fontSize, _font, _fontStyle);
                    _wordLyricsViewControl?.SetFontSize(_fontSize, _font, _fontStyle);
                });
            };

            lrcSettings.ActiveColorChanged += (color, useCustomColor) =>
            {
                _activeColor = color;
                _useCustomColor = useCustomColor;
                SaveSettings();

                RunOnUiThreadYouMf(() =>
                {
                    ApplyLyricsPalette();
                });
            };

            lrcSettings.CustomPanelSettingsChanged += enabled =>
            {
                _useCustomPanelSettings = enabled;
                SaveSettings();
                RunOnUiThreadYouMf(ApplyLyricsPalette);
            };

            lrcSettings.VerseBasedAlignmentChanged += enabled =>
            {
                _verseBasedAlignment = enabled;

                RunOnUiThreadYouMf(() =>
                {
                    _wordLyricsViewControl?.SetVerseBasedAlignment(_verseBasedAlignment);
                });
            };

            lrcSettings.LyricsAlignmentChanged += alignment =>
            {
                _lyricsAlignment = alignment;
                SaveSettings();

                RunOnUiThreadYouMf(() =>
                {
                    _sweepLyricsViewControl?.SetLyricsAlignment(_lyricsAlignment);
                    _wordLyricsViewControl?.SetLyricsAlignment(_lyricsAlignment);
                });
            };

            lrcSettings.AnimationEnabledChanged += enabled =>
            {
                _animationEnabled = enabled;
                SaveSettings();

                RunOnUiThreadYouMf(() =>
                {
                    _sweepLyricsViewControl?.SetAnimationEnabled(_animationEnabled);
                });
            };

            lrcSettings.WordAnimationEnabledChanged += enabled =>
            {
                _wordAnimationEnabled = enabled;
                SaveSettings();

                RunOnUiThreadYouMf(() =>
                {
                    _wordLyricsViewControl?.SetAnimationEnabled(_wordAnimationEnabled);
                });
            };

            lrcSettings.PanelHeaderVisibilityChanged += showPanelHeader =>
            {
                _showPanelHeader = showPanelHeader;
                about.TargetApplication = _showPanelHeader ? "ELRC Lyrics" : "";
                SaveSettings();
            };

            configPanel.Controls.Add(lrcSettings);

            return false;
        }

        // presence of this method tells MusicBee the plugin has a dockable panel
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
            }

            // System.Diagnostics.Debug.WriteLine("<OnDocablePanelCreated()>: thread " + System.Threading.Thread.CurrentThread.ManagedThreadId);
            _dockablePanel = panel;
            if (_positionTimer == null)
            {
                _positionTimer = new System.Timers.Timer
                {
                    Interval = 33,
                    AutoReset = true
                };
                _positionTimer.Elapsed += PositionTimer_Elapsed;
            }
            _sweepLyricsViewControl?.Dispose();
            _wordLyricsViewControl?.Dispose();
            _sweepLyricsViewControl = new SweepLyricsViewControl { Dock = DockStyle.Fill };
            _wordLyricsViewControl = new WordByWordLyricsViewControl { Dock = DockStyle.Fill };
            _sweepLyricsViewControl.SeekRequested += SeekToLyricsPosition;
            _wordLyricsViewControl.SeekRequested += SeekToLyricsPosition;
            CreateLyricsContextMenu();

            //ge the skin color for the background panel
            _lyricsPanelBackgroundColor = GetSkinPanelBackgroundColor();
            _lyricsPanelForegroundColor = GetSkinForeColor();

            //all intailization
            _sweepLyricsViewControl.SetFontSize(_fontSize, _font, _fontStyle);
            _sweepLyricsViewControl.SetLyricsAlignment(_lyricsAlignment);
            _sweepLyricsViewControl.SetAnimationEnabled(_animationEnabled);
            _sweepLyricsViewControl.SetLyrics(_currentLyrics);

            //all intailization
            // for the word by word lyrics view
            _wordLyricsViewControl.SetFontSize(_fontSize, _font, _fontStyle);
            _wordLyricsViewControl.SetLyricsAlignment(_lyricsAlignment);
            _wordLyricsViewControl.SetVerseBasedAlignment(_verseBasedAlignment);
            _wordLyricsViewControl.SetAnimationEnabled(_wordAnimationEnabled);
            _wordLyricsViewControl.SetLyrics(_currentWordLyrics);
            ApplyLyricsPalette();
            panel.Controls.Add(_sweepLyricsViewControl);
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

        private Color GetSettingsPanelBgColor()
        {
            try
            {
                return Color.FromArgb(mbApiInterface.Setting_GetSkinElementColour(
                    SkinElement.SkinInputPanel,
                    ElementState.ElementStateDefault,
                    ElementComponent.ComponentBackground));
            }
            catch (Exception ex)
            {
                Logger.Log("Error Getting Settings Panel Background Color: " + ex.Message);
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

            if (_sweepLyricsViewControl != null && !_sweepLyricsViewControl.IsDisposed)
            {
                _sweepLyricsViewControl.BackColor = backgroundColor;
                _sweepLyricsViewControl.SetActiveColor(activeColor);
                _sweepLyricsViewControl.SetInActiveColor(inactiveColor);
                _sweepLyricsViewControl.SetDistanceDimmingEnabled(_useCustomPanelSettings);
                _sweepLyricsViewControl.SetArtworkBackdropEnabled(!_useCustomPanelSettings);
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


        public void ReceiveNotification(string sourceFileUrl, NotificationType type)
        {
            switch (type)
            {
                case NotificationType.PluginStartup:
                case NotificationType.TrackChanged:
                case NotificationType.PlayingTracksChanged:
                case NotificationType.NowPlayingLyricsReady:
                    RunOnUiThreadYouMf(() =>
                        {
                            LoadCurrentTrackLyrics();
                            RefreshLyricsBackdrop();
                            UpdateTimerState();
                        });
                    break;

                case NotificationType.NowPlayingArtworkReady:
                    RunOnUiThreadYouMf(RefreshLyricsBackdrop);
                    break;

                case NotificationType.PlayStateChanged:
                    RunOnUiThreadYouMf(() =>
                    {
                        UpdateTimerState();
                        SyncPosition();
                    });
                    break;
            }
        }
        //function to load the lyrics of  curent playing trakc using official musicbee provided api
        private void LoadCurrentTrackLyrics()
        {
            Control uiControl = _dockablePanel ?? (Control)_wordLyricsViewControl ?? _sweepLyricsViewControl;

            //these non-presence of these threelines has given me a lot of pain....
            if (uiControl != null && uiControl.InvokeRequired)
            {
                uiControl.BeginInvoke((Action)LoadCurrentTrackLyrics);
                return;
            }

            string rawLyrics = mbApiInterface.NowPlaying_GetLyrics();


            if (string.IsNullOrWhiteSpace(rawLyrics))
            {
                try
                {
                    rawLyrics = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.Lyrics);
                }
                catch (Exception ex)
                {
                    Logger.Log("Error Getting Lyrics from Trackfile: " + ex.Message);
                }
            }
            if (string.IsNullOrWhiteSpace(rawLyrics))
            {
                try
                {
                    rawLyrics = ReadSidecarLrc();
                }
                catch (Exception ex)
                {
                    Logger.Log("Reading Embeded Lyrics failed: " + ex.Message);
                }
            }

            _currentRawLyrics = rawLyrics ?? string.Empty;

            if (WordLrcParser.ContainsWordTimestamps(rawLyrics))
            {
                _currentWordLyrics = WordLrcParser.Parse(rawLyrics);
                _currentLyrics = new ParsedLyrics();
            }
            else
            {
                _currentWordLyrics = new WordByWordParsedLyrics();
                _currentLyrics = LrcParser.Parse(rawLyrics);
            }

            //feed the fetched lyrics to sweeplyrics view
            _sweepLyricsViewControl?.SetLyrics(_currentLyrics);
            _wordLyricsViewControl?.SetLyrics(_currentWordLyrics);
            UpdateLyricsViewVisibility();
            SyncPosition();
        }

        private void RefreshLyricsBackdrop()
        {
            string[] artworkPaths;
            try
            {
                artworkPaths = new[]
                {
                    mbApiInterface.NowPlaying_GetArtworkUrl(),
                    mbApiInterface.NowPlaying_GetDownloadedArtworkUrl(),
                    mbApiInterface.NowPlaying_GetArtwork(),
                    mbApiInterface.NowPlaying_GetDownloadedArtwork()
                };
            }
            catch (Exception ex)
            {
                Logger.Log("Error getting artwork for lyrics backdrop: " + ex.Message);
                _sweepLyricsViewControl?.SetBackdropImage(null);
                _wordLyricsViewControl?.SetBackdropImage(null);
                return;
            }

            Bitmap artwork = null;
            foreach (string artworkPath in artworkPaths)
            {
                if (string.IsNullOrWhiteSpace(artworkPath))
                {
                    continue;
                }

                try
                {
                    artwork = LyricsBackdrop.CreateBlurredArtwork(artworkPath);
                    break;
                }
                catch (Exception ex)
                {
                    Logger.Log("Error creating lyrics artwork backdrop: " + ex.Message);
                }
            }

            if (artwork == null)
            {
                Logger.Log("MusicBee did not provide a usable artwork file for the lyrics backdrop.");
            }
            else
            {
                Logger.Log("Loaded artwork for the lyrics backdrop.");
            }

            using (artwork)
            {
                _sweepLyricsViewControl?.SetBackdropImage(artwork);
                _wordLyricsViewControl?.SetBackdropImage(artwork);
            }
        }



        private bool HasCurrentLyrics()
        {
            return _currentWordLyrics.Words.Count > 0 || _currentLyrics.Lines.Count > 0;
        }

        private void UpdateLyricsViewVisibility()
        {
            bool hasWordByWordLyrics = _currentWordLyrics.Words.Count > 0;
            if (_sweepLyricsViewControl != null && !_sweepLyricsViewControl.IsDisposed)
            {
                _sweepLyricsViewControl.Visible = !hasWordByWordLyrics;
            }

            if (_wordLyricsViewControl != null && !_wordLyricsViewControl.IsDisposed)
            {
                _wordLyricsViewControl.Visible = hasWordByWordLyrics;
            }
        }

        // song.flac -> song.lrc  get the file path of the song from api and change the songs title's extension to to .lrc that is next to it next to it
        private string ReadSidecarLrc()
        {
            try
            {
                string url = mbApiInterface.NowPlaying_GetFileUrl();
                if (string.IsNullOrEmpty(url))
                {
                    return null;
                }

                //chaingign extension
                string lrcPath = Path.ChangeExtension(url, ".lrc");
                return File.Exists(lrcPath) ? File.ReadAllText(lrcPath) : null;
            }
            catch (Exception ex)
            {
                Logger.Log("Reading LRC file Failed: " + ex.Message);
                return null;
            }
        }

        private void UpdateTimerState()
        {
            if (_positionTimer == null)
            {
                return;
            }

            if (mbApiInterface.Player_GetPlayState() == PlayState.Playing)
            {
                _positionTimer.Start();
            }
            else
            {
                _positionTimer.Stop();
            }
        }

        private void SyncPosition()
        {
            if (_sweepLyricsViewControl == null || _sweepLyricsViewControl.IsDisposed)
            {
                if (_wordLyricsViewControl == null || _wordLyricsViewControl.IsDisposed)
                {
                    return;
                }
            }

            int positionMs = mbApiInterface.Player_GetPosition();
            TimeSpan position = TimeSpan.FromMilliseconds(positionMs);
            if (_currentWordLyrics.Words.Count > 0)
            {
                _wordLyricsViewControl?.UpdatePosition(position);
            }
            else
            {
                _sweepLyricsViewControl?.UpdatePosition(position);
            }
        }

        private void SeekToLyricsPosition(TimeSpan position)
        {
            double positionMs = position.TotalMilliseconds;
            if (positionMs < 0)
            {
                positionMs = 0;
            }

            if (positionMs > int.MaxValue)
            {
                Logger.Log("Lyrics seek position is outside MusicBee's supported range: " + position);
                return;
            }

            int targetPositionMs = (int)positionMs;
            if (!mbApiInterface.Player_SetPosition(targetPositionMs))
            {
                Logger.Log("MusicBee rejected lyrics seek to " + targetPositionMs + " ms.");
                return;
            }

            SyncPosition();
        }

        private void PositionTimer_Elapsed(object sender, EventArgs e)
        {
            // System.Diagnostics.Debug.WriteLine("<PositionTimer_Elapsed()>: thread " + System.Threading.Thread.CurrentThread.ManagedThreadId);
            var uiControl = _dockablePanel ?? (Control)_sweepLyricsViewControl;
            if (uiControl == null || uiControl.IsDisposed || !uiControl.IsHandleCreated)
            {
                return;
            }
            if (uiControl.InvokeRequired)
            {
                uiControl.BeginInvoke((Action)SyncPosition);
            }
            else
            {
                SyncPosition();
            }
        }
        public void Close(PluginCloseReason reason)
        {
            if (_positionTimer != null)
            {
                _positionTimer.Stop();
                _positionTimer.Dispose();
            }
            _sweepLyricsViewControl?.Dispose();
            _wordLyricsViewControl?.Dispose();
            _lyricsContextMenu?.Dispose();
            _lyricsContextMenu = null;
            _sweepLyricsViewControl = null;
            _wordLyricsViewControl = null;
        }

        private void RunOnUiThreadYouMf(Action action)
        {
            Control uiControl = _dockablePanel ?? (Control)_sweepLyricsViewControl;
            if (uiControl != null && uiControl.InvokeRequired)
            {
                uiControl.BeginInvoke(action);
            }
            else
            {
                action();
            }
        }

        // refresh handler for menu item in header
        private void RefreshLyricsPanel()
        {
            RunOnUiThreadYouMf(() =>
            {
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
            System.Windows.Forms.Clipboard.SetText(text);
        }
        public static void PasteLyrcis(string text)
        {
            System.Windows.Forms.Clipboard.GetData(text);
            // System.Windows.Forms.Clipboard.GetText(_pastedLyrics);
        }

        private ContextMenuStrip _lyricsContextMenu;

        private void CreateLyricsContextMenu()
        {
            _lyricsContextMenu = new ContextMenuStrip();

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

        private void LoadSettings()
        {
            //loaded settings on start up using officail method
            _fontSize = Settings.Value<int?>("FontSize") ?? 10;
            _font = Settings.Value<string>("Font") ?? "Lucida sans";
            _useCustomColor = Settings.Value<bool?>("UseCustomColor") ?? false;
            _useCustomPanelSettings = Settings.Value<bool?>("UseCustomPanelSettings") ?? false;
            _animationEnabled = Settings.Value<bool?>("AnimationEnabled") ?? true;
            _wordAnimationEnabled = Settings.Value<bool?>("WordAnimationEnabled") ?? true;
            _verseBasedAlignment = Settings.Value<bool?>("VerseBasedAlignment") ?? false;

            string savedAlignment = Settings.Value<string>("LyricsAlignment");
            if (Enum.TryParse(savedAlignment, true, out StringAlignment alignment) &&
                (alignment == StringAlignment.Near ||
                 alignment == StringAlignment.Center ||
                 alignment == StringAlignment.Far))
            {
                _lyricsAlignment = alignment;
            }

            //fall back regular style if there is no saved settingis saved forstyle
            string savedStyle = Settings.Value<string>("FontStyle") ?? "Regular";
            if (Enum.TryParse(savedStyle, out FontStyle style))
            {
                _fontStyle = style;
            }
            //the saved colore is the default string that api provides it has been save in html format and loaded
            string savedColor = Settings.Value<string>("ActiveColor");
            if (!string.IsNullOrEmpty(savedColor))
            {
                try
                {
                    _activeColor = ColorTranslator.FromHtml(savedColor);
                }
                catch (Exception)
                {
                    _activeColor = Color.Black;
                }
            }

        }
    }
}
