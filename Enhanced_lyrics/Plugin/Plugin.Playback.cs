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
        private string _lastArtworkPath;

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
                            LoadCurrentTrackLyrics(
                                sourceFileUrl,
                                type != NotificationType.NowPlayingLyricsReady);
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
        private void LoadCurrentTrackLyrics(string sourceFileUrl = null, bool preferCache = true)
        {
            Control uiControl = _dockablePanel ?? (Control)_wordLyricsViewControl ?? _lineByLineLyricsViewControl;

            //these non-presence of these threelines has given me a lot of pain....
            if (uiControl != null && uiControl.InvokeRequired)
            {
                uiControl.BeginInvoke((Action)(() => LoadCurrentTrackLyrics(sourceFileUrl, preferCache)));
                return;
            }

            if (string.IsNullOrWhiteSpace(sourceFileUrl))
            {
                try
                {
                    sourceFileUrl = mbApiInterface.NowPlaying_GetFileUrl();
                }
                catch (Exception ex)
                {
                    Logger.Log("Error getting current track URL: " + ex.Message);
                }
            }

            string cachedLyrics = null;
            bool hasCachedLyrics = _lyricsCache != null &&
                _lyricsCache.TryGetLyrics(sourceFileUrl, out cachedLyrics);
            if (preferCache && hasCachedLyrics)
            {
                ApplyLyrics(cachedLyrics, sourceFileUrl);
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
                    return;
                }
            }

            if (string.IsNullOrWhiteSpace(rawLyrics) && hasCachedLyrics)
            {
                ApplyLyrics(cachedLyrics, sourceFileUrl);
                return;
            }

            ApplyLyrics(rawLyrics, sourceFileUrl);
        }

        private void ApplyLyrics(string rawLyrics, string sourceFileUrl)
        {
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

            // Feed standard line-timed lyrics to the line-by-line view.
            _lineByLineLyricsViewControl?.SetLyrics(_currentLyrics);
            _wordLyricsViewControl?.SetLyrics(_currentWordLyrics);
            UpdateLyricsViewVisibility();
            SyncPosition();
            UpdateTimerState();

            if (!string.IsNullOrWhiteSpace(_currentRawLyrics))
            {
                _lyricsCache?.Save(sourceFileUrl, _currentRawLyrics);
            }
        }

        private void RefreshLyricsBackdrop()
        {
            var getters = new Func<string>[]
            {
                () => mbApiInterface.NowPlaying_GetArtworkUrl(),
                () => mbApiInterface.NowPlaying_GetDownloadedArtwork(),
                () => mbApiInterface.NowPlaying_GetArtwork(),
            };

            Bitmap artwork = null;
            string usedPath = null;

            foreach (Func<string> getPath in getters)
            {
                string path;
                try { path = getPath(); }
                catch (Exception ex)
                {
                    Logger.Log("Error getting artwork for lyics backdrop: " + ex);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                if (path == _lastArtworkPath)
                {
                    return;
                }

                try
                {
                    artwork = LyricsBackdrop.CreateBlurredArtwork(path);
                    usedPath = path;
                    break;
                }
                catch (Exception ex)
                {
                    Logger.Log("Error gettng lyrics for artwork backdrop; " + ex);

                }
            }
            _lastArtworkPath = usedPath;

            using (artwork)
            {
                _lineByLineLyricsViewControl?.SetBackdropImage(artwork);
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
            if (_positionTimer != null)
            {
                //it detects if it has word by word lyrics as the standard .lrc is more (i dont know how ot say it )  it doesnt need so much
                // refreshes so we adapting to that

                // NOTE: well it is a good convention but i think we hav eot to mak eit more defensive
                //33 is not gurantedd to give 33 fps
                _positionTimer.Interval = hasWordByWordLyrics ? 33 : 100;
            }

            if (_lineByLineLyricsViewControl != null && !_lineByLineLyricsViewControl.IsDisposed)
            {
                _lineByLineLyricsViewControl.Visible = !hasWordByWordLyrics;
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

            bool playing = mbApiInterface.Player_GetPlayState() == PlayState.Playing;

            if (playing && HasCurrentLyrics())
            {
                _positionTimer.Start();
            }
            else
            {
                _positionTimer.Stop();
            }

            // if (mbApiInterface.Player_GetPlayState() == PlayState.Playing)
            // {
            //     _positionTimer.Start();
            // }
            // else
            // {
            //     _positionTimer.Stop();
            // }
        }

        //TODO: null-refrence condition doent protect against disposed control ivn found a way to do it bcz using some staackoverflow method it is breaking the wholeplugin
        //be caregull
        // inthis method function
        private void SyncPosition()
        {
            if (_lineByLineLyricsViewControl == null || _lineByLineLyricsViewControl.IsDisposed)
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
                _lineByLineLyricsViewControl?.UpdatePosition(position);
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

    }
}
