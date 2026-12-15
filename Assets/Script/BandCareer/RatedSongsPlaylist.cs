using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Helpers;
using YARG.Playlists;
using YARG.Song;

namespace BandCareer.Game
{
    /// <summary>
    /// Keeps a YARG playlist, "Band Career: rated songs", holding every library song that has Band Career ratings
    /// (song_attributes.json), whether or not a band has adopted it. Rebuilt after every song scan, so it follows
    /// both a rescan and a newer ratings file. Only this one playlist is touched; the rest of the library and the
    /// player's own playlists stay as they are. Anything added to it by hand is replaced on the next scan.
    /// </summary>
    public static class RatedSongsPlaylist
    {
        public const string Name = "Band Career: rated songs";

        public static void Refresh()
        {
            try
            {
                var rated = LoadRatedKeys();
                if (rated.Count == 0) return;

                var hashes = new List<HashWrapper>();
                var seen = new HashSet<HashWrapper>();
                foreach (var entries in SongContainer.SongsByHash.Values)
                {
                    foreach (var song in entries)
                    {
                        // Same rule as SongCatalog: the career key first, then artist + title (ratings made from
                        // an older library export only know artist and title).
                        bool isRated = rated.Contains(SongKeys.For(song)) ||
                            rated.Contains(BandCareer.Sim.SongKey.From(null, null, song.Artist.Original, song.Name.Original));
                        if (isRated && seen.Add(song.Hash))
                            hashes.Add(song.Hash);
                    }
                }

                Playlist playlist = null;
                foreach (var p in PlaylistContainer.Playlists)
                {
                    if (p != null && p.Name == Name) { playlist = p; break; }
                }
                playlist ??= PlaylistContainer.CreatePlaylist(Name);
                playlist.Author = "Band Career";
                playlist.SongHashes = hashes;
                PlaylistContainer.SavePlaylist(playlist);

                YargLogger.LogInfo($"Band Career: rated-songs playlist has {hashes.Count} songs ({rated.Count} rated keys)");
            }
            catch (Exception e)
            {
                // Never break the song scan over this.
                YargLogger.LogException(e, "Band Career: could not build the rated-songs playlist");
            }
        }

        private static HashSet<string> LoadRatedKeys()
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            // PathHelper caches Application.streamingAssetsPath at startup, like Genrelizer and SongSources read theirs.
            string path = Path.Combine(PathHelper.StreamingAssetsPath, "BandCareer", "song_attributes.json");
            if (!File.Exists(path)) return keys;

            var songs = JObject.Parse(File.ReadAllText(path))["songs"] as JArray;
            if (songs == null) return keys;
            foreach (var s in songs)
            {
                string key = (string) s["key"];
                if (!string.IsNullOrEmpty(key)) keys.Add(key);
                string artist = (string) s["artist"], title = (string) s["title"];
                if (!string.IsNullOrEmpty(artist) && !string.IsNullOrEmpty(title))
                    keys.Add(BandCareer.Sim.SongKey.From(null, null, artist, title));
            }
            return keys;
        }
    }
}
