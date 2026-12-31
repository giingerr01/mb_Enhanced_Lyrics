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
using System.IO;
using Newtonsoft.Json;

namespace MusicBeePlugin
{
    public sealed class LyricsCache
    {
        private readonly string _cacheDirectory;
        private readonly string _cacheFilePath;

        public LyricsCache(string settingsDirectory)
        {
            _cacheDirectory = Path.Combine(settingsDirectory, "Cache");
            _cacheFilePath = Path.Combine(_cacheDirectory, "LastTrackLyrics.json");
            Directory.CreateDirectory(_cacheDirectory);
        }

        public bool TryGetLyrics(string trackUrl, out string lyrics)
        {
            lyrics = null;
            if (string.IsNullOrWhiteSpace(trackUrl) || !File.Exists(_cacheFilePath))
            {
                return false;
            }

            try
            {
                CacheEntry entry = JsonConvert.DeserializeObject<CacheEntry>(
                    File.ReadAllText(_cacheFilePath));
                if (entry == null ||
                    !string.Equals(entry.TrackUrl, trackUrl, StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrWhiteSpace(entry.Lyrics))
                {
                    return false;
                }

                lyrics = entry.Lyrics;
                return true;
            }
            catch (Exception ex)
            {
                Logger.Log("Failed to read lyrics cache: " + ex);
                return false;
            }
        }

        public bool Save(string trackUrl, string lyrics)
        {
            if (string.IsNullOrWhiteSpace(trackUrl) || string.IsNullOrWhiteSpace(lyrics))
            {
                return false;
            }

            string temporaryPath = _cacheFilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(_cacheDirectory);
                File.WriteAllText(
                    temporaryPath,
                    JsonConvert.SerializeObject(new CacheEntry
                    {
                        TrackUrl = trackUrl,
                        Lyrics = lyrics
                    }));

                if (File.Exists(_cacheFilePath))
                {
                    File.Replace(temporaryPath, _cacheFilePath, null);
                }
                else
                {
                    File.Move(temporaryPath, _cacheFilePath);
                }

                return true;
            }
            catch (Exception ex)
            {
                Logger.Log("Failed to save lyrics cache: " + ex);
                return false;
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    try
                    {
                        File.Delete(temporaryPath);
                    }
                    catch (Exception ex)
                    {
                        Logger.Log("Failed to clean up temporary lyrics cache: " + ex);
                    }
                }
            }
        }

        private sealed class CacheEntry
        {
            public string TrackUrl { get; set; }
            public string Lyrics { get; set; }
        }
    }
}
