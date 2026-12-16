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
        private bool _useCustomColor = false;
        private bool _useCustomPanelSettings;
        private bool _animationEnabled = true;
        private bool _dimmingEnabled = true;
        private Color _activeColor = Color.Black;
        private Color _inactiveColor = Color.Gray;
        private bool _wordAnimationEnabled = true;
        private Color _lyricsPanelBackgroundColor = Color.White;
        private Color _lyricsPanelForegroundColor = Color.Black;
        private static readonly Color DefaultLyricsBackgroundColor = Color.FromArgb(24, 24, 24);
        private static readonly Color DefaultLyricsInactiveColor = Color.FromArgb(128, 255, 255, 255);
        private System.Windows.Forms.Timer _positionTimer;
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
            about.VersionMajor = 3;
            about.VersionMinor = 0;
            about.Revision = 0;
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
            lyricsSettings["Font"] = _font;
            lyricsSettings["FontSize"] = _fontSize;
            lyricsSettings["FontStyle"] = _fontStyle.ToString();
            lyricsSettings["ActiveColor"] = ColorTranslator.ToHtml(_activeColor);
            lyricsSettings["DimmingEnabled"] = _dimmingEnabled;
            lyricsSettings["UseCustomColor"] = _useCustomColor;
            lyricsSettings["LyricsAlignment"] = _lyricsAlignment.ToString();
            lyricsSettings["AnimationEnabled"] = _animationEnabled;
            lyricsSettings["VerseBasedAlignment"] = _verseBasedAlignment;
            lyricsSettings["WordAnimationEnabled"] = _wordAnimationEnabled;
            lyricsSettings["UseCustomPanelSettings"] = _useCustomPanelSettings;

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
                _lyricsAlignment, _verseBasedAlignment, _animationEnabled, _wordAnimationEnabled)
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
                SaveSettings();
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

            configPanel.Controls.Add(lrcSettings);

            return false;
        }

        // presence of this method tells MusicBee the plugin has a dockable panel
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
            _dimmingEnabled = Settings.Value<bool?>("EnableDimming") ?? false;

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
