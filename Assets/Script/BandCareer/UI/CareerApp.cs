using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Song;
using YARG.Song;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// What every career screen works with: the world and its rules, and the band that's open. The world is built
    /// here and nowhere else, from StreamingAssets/BandCareer and the song library; ask for <see cref="Career"/>
    /// each time rather than keeping it, because it's rebuilt when the library is rescanned.
    /// </summary>
    public static class CareerApp
    {
        public static readonly GameDate FirstDay = new GameDate(0);

        private static Career _career;
        private static int _libraryRevision = -1;
        private static readonly Dictionary<string, SongEntry> _songs = new Dictionary<string, SongEntry>();

        public static BandSave Save { get; private set; }
        public static CareerState State => Save?.State;

        public static Career Career
        {
            get
            {
                if (_career == null || _libraryRevision != SongContainer.LibraryRevision) Load();
                return _career;
            }
        }

        public static World World => Career.World;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _career = null;
            _libraryRevision = -1;
            _songs.Clear();
            Save = null;
            Application.quitting -= CloseBand;
            Application.quitting += CloseBand;
        }

        private static void Load()
        {
            int revision = SongContainer.LibraryRevision;
            _songs.Clear();
            var library = new List<LibrarySong>(SongContainer.Count);
            foreach (var entry in SongContainer.Songs)
            {
                string key = SongKeys.For(entry);
                if (_songs.ContainsKey(key)) continue;
                _songs[key] = entry;
                library.Add(ToLibrarySong(key, entry));
            }

            string folder = Path.Combine(Application.streamingAssetsPath, "BandCareer");
            string Read(params string[] parts) => File.ReadAllText(Path.Combine(folder, Path.Combine(parts)));
            string ReadIfThere(string file) => File.Exists(Path.Combine(folder, file)) ? Read(file) : null;

            var world = WorldLoader.Load(Read("attributes.json"), Read("scenes.json"), Read("cities", "london.json"),
                Read("tuning.json"), Read("song_attributes.json"), library, Read("publications.json"),
                ReadIfThere("events.json"), ReadIfThere("cast.json"), ReadIfThere("real_artists.json"), ReadIfThere("review_quotes.json"),
                ReadIfThere("world_songs.json"),
                Directory.GetFiles(Path.Combine(folder, "cities"), "*.json").Where(f => Path.GetFileName(f) != "london.json").OrderBy(f => f).Select(File.ReadAllText));
            world.RoadLines = RoadOfferLines.Parse(ReadIfThere("road_offers.json"));
            world.SetFestivals(FestivalFile.Parse(ReadIfThere("festivals.json")));
            CareerRatingFixes.Load(world);
            _career = new Career(world);
            _libraryRevision = revision;
        }

        private static LibrarySong ToLibrarySong(string key, SongEntry entry) => new LibrarySong
        {
            Key = key,
            Artist = entry.Artist.Original,
            Title = entry.Name.Original,
            Genre = entry.Genre.Original,
            LengthSeconds = entry.SongLengthSeconds,
        };

        /// <summary>The library's song for a key, or null when it's no longer in the library.</summary>
        public static SongEntry Song(string key)
        {
            _ = Career;
            return key != null && _songs.TryGetValue(key, out var entry) ? entry : null;
        }

        public static LibrarySong LibrarySong(SongEntry entry)
        {
            string key = SongKeys.For(entry);
            return World.Songs.Song(key) ?? ToLibrarySong(key, entry);
        }

        /// <summary>Forms a band in a save of its own and opens it. No other band is touched.</summary>
        public static void CreateBand(string name, IEnumerable<LibrarySong> songs)
        {
            ulong seed = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
            var state = Career.CreateBand(name, seed, FirstDay, songs);
            CloseBand();
            Save = CareerSaves.Library.Create(state);
        }

        /// <summary>Opens a band; a gig that a crash left behind is worked out on the way (see BandSave.Recovered).</summary>
        public static void OpenBand(string path)
        {
            if (Save != null && Save.Path == path) return;
            CloseBand();
            Save = CareerSaves.Library.Open(path, Career);
            CareerStudio.Recover();
        }

        public static void CloseBand()
        {
            if (Save != null) CareerPlans.Close();
            Save?.Dispose();
            Save = null;
        }

        // ---- The same words everywhere ----

        public static string Money(int amount) =>
            (amount < 0 ? "-" : "") + World.City.Currency + Math.Abs(amount).ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>"Sat 17 June"</summary>
        public static string ShortDate(GameDate date) => date.Calendar.ToString("ddd d MMMM", CultureInfo.InvariantCulture);

        /// <summary>"Saturday 17 June"</summary>
        public static string LongDate(GameDate date) => date.Calendar.ToString("dddd d MMMM", CultureInfo.InvariantCulture);

        /// <summary>"3:44"</summary>
        public static string Length(double seconds)
        {
            int total = (int) Math.Round(seconds);
            return total / 60 + ":" + (total % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>"1 song", "4 songs"</summary>
        public static string Count(int n, string one, string many = null) =>
            n.ToString("N0", CultureInfo.InvariantCulture) + " " + (n == 1 ? one : many ?? one + "s");
    }
}
