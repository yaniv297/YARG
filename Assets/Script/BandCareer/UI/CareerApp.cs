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
            world.Borders = BordersData.Parse(ReadIfThere("borders.json"));
            world.Flights = FlightData.Parse(ReadIfThere("flights.json"));
            world.Achievements = AchievementData.Parse(ReadIfThere("achievements.json"));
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

        /// <summary>
        /// Touring abroad: pounds in the money of the country a venue is in, on that date ("€1,590"), or null at home or where the
        /// world doesn't know the money. A symbol the fonts may not have is shown as its code ("RSD").
        /// </summary>
        public static string Local(int pounds, string country, GameDate date)
        {
            var borders = World.Borders;
            if (borders == null || country == null || country == (World.City.Country ?? "GB")) return null;
            var cur = borders.Currency(country, date.Calendar);
            double rate = borders.Rate(country, date.Calendar.Year);
            if (cur == null || rate <= 0) return null;
            string n = Math.Round(Math.Abs(pounds) * rate).ToString("N0", CultureInfo.InvariantCulture);
            string sign = pounds < 0 ? "-" : "";
            string sym = cur.Symbol ?? "";
            if (sym == "€" || sym == "$" || sym == "£") return sign + sym + n;
            bool plain = sym.Length > 0 && sym.All(ch => ch < 128 && char.IsLetter(ch));
            return sign + n + " " + (plain ? sym : cur.Code);
        }

        /// <summary>"£1,000 (€1,590)" abroad, "£1,000" at home.</summary>
        public static string MoneyThere(int pounds, string country, GameDate date)
        {
            string local = Local(pounds, country, date);
            return Money(pounds) + (local == null ? "" : " (" + local + ")");
        }

        /// <summary>A pound in that country's money that year ("€1.59 to the pound"), or null.</summary>
        public static string Exchange(string country, GameDate date)
        {
            var borders = World.Borders;
            var cur = borders?.Currency(country, date.Calendar);
            double rate = borders?.Rate(country, date.Calendar.Year) ?? 0;
            if (cur == null || rate <= 0 || country == (World.City.Country ?? "GB")) return null;
            string r = rate >= 100 ? Math.Round(rate).ToString("N0", CultureInfo.InvariantCulture) : rate.ToString(rate >= 10 ? "0.0" : "0.00", CultureInfo.InvariantCulture);
            string sym = cur.Symbol ?? "";
            bool front = sym == "€" || sym == "$";
            bool plain = sym.Length > 0 && sym.All(ch => ch < 128 && char.IsLetter(ch));
            string amount = front ? sym + r : r + " " + (plain ? sym : cur.Code);
            return amount + " to the pound (" + cur.Name + ")";
        }

        /// <summary>The papers as one line ("£344, start 30 days ahead"), or null when there's nothing to do.</summary>
        public static string Papers(BorderRule rule)
        {
            if (rule == null) return null;
            int cost = BandCareer.Sim.World.PapersCost(rule);
            string what = cost > 0 ? Money(cost) + (rule.WorkPermit ? " for work permits" : " for the papers") : rule.WorkPermit ? "Work permits" : "Nothing to pay";
            return what + (rule.LeadDays > 0 ? ", start " + rule.LeadDays + " days ahead" : "") + (rule.Carnet ? ", and a carnet for the gear" : "");
        }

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
