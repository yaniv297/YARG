using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>The loaded world plus lookups the tool needs (song fit by scene, venue by name). Read-only, so safe across threads.</summary>
    sealed class Rig
    {
        public World World;
        public Career Career;
        public List<LibrarySong> Library;
        readonly Dictionary<string, Dictionary<string, double>> _fit = new Dictionary<string, Dictionary<string, double>>();

        /// <summary>full: the whole world the game loads (other cities, festivals, borders, flights, road words), for the road.</summary>
        public static Rig Load(string root, bool full = false)
        {
            root = root ?? FindRoot();
            string data = Path.Combine(root, "Assets", "StreamingAssets", "BandCareer");
            string Read(params string[] p) => File.ReadAllText(Path.Combine(new[] { data }.Concat(p).ToArray()));

            var library = new List<LibrarySong>();
            var seen = new HashSet<string>();
            foreach (var row in Csv(Path.Combine(root, "band-career", "rating", "sample_songs.csv")))
            {
                if (row["keep"] != "yes" || string.IsNullOrEmpty(row["song_key"]) || !seen.Add(row["song_key"])) continue;
                library.Add(new LibrarySong
                {
                    Key = row["song_key"], Artist = row["artist"], Title = row["title"], Genre = row["genre"],
                    LengthSeconds = Seconds(row["length"]),
                });
            }

            string Maybe(string f) => File.Exists(Path.Combine(data, f)) ? Read(f) : null;
            var world = !full
                ? WorldLoader.Load(Read("attributes.json"), Read("scenes.json"), Read("cities", "london.json"),
                    Read("tuning.json"), Read("song_attributes.json"), library, Read("publications.json"),
                    Read("events.json"), Read("cast.json"), Maybe("real_artists.json"))
                : WorldLoader.Load(Read("attributes.json"), Read("scenes.json"), Read("cities", "london.json"),
                    Read("tuning.json"), Read("song_attributes.json"), library, Read("publications.json"),
                    Read("events.json"), Read("cast.json"), Maybe("real_artists.json"), Maybe("review_quotes.json"), Maybe("world_songs.json"),
                    Directory.GetFiles(Path.Combine(data, "cities"), "*.json").Where(f => Path.GetFileName(f) != "london.json").OrderBy(f => f).Select(File.ReadAllText).ToList());
            if (full)
            {
                world.RoadLines = RoadOfferLines.Parse(Maybe("road_offers.json"));
                world.SetFestivals(FestivalFile.Parse(Maybe("festivals.json")));
                world.Borders = BordersData.Parse(Maybe("borders.json"));
                world.Flights = FlightData.Parse(Maybe("flights.json"));
                world.Achievements = AchievementData.Parse(Maybe("achievements.json"));
            }
            var rig = new Rig { World = world, Career = new Career(world), Library = library };
            foreach (var s in library)
            {
                var profile = world.Songs.Profile(s);
                rig._fit[s.Key] = world.Scenes.ToDictionary(sc => sc.Id, sc => BandCareer.Sim.Fit.Of(profile, sc));
            }

            return rig;
        }

        static string FindRoot()
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "band-career")) && Directory.Exists(Path.Combine(d.FullName, "Assets"))) return d.FullName;
            return Directory.GetCurrentDirectory();
        }

        static double Seconds(string s)
        {
            var p = (s ?? "").Split(':');
            return p.Length == 2 && int.TryParse(p[0], out var m) && int.TryParse(p[1], out var sec) ? m * 60 + sec : 0;
        }

        static IEnumerable<Dictionary<string, string>> Csv(string path)
        {
            var lines = File.ReadAllLines(path);
            var head = Split(lines[0]);
            foreach (var line in lines.Skip(1).Where(l => l.Trim().Length > 0))
            {
                var f = Split(line);
                var row = new Dictionary<string, string>();
                for (int i = 0; i < head.Count; i++) row[head[i]] = i < f.Count ? f[i] : "";
                yield return row;
            }
        }

        static List<string> Split(string line)
        {
            var res = new List<string>();
            var cur = new System.Text.StringBuilder();
            bool q = false;
            foreach (char c in line)
            {
                if (c == '"') q = !q;
                else if (c == ',' && !q) { res.Add(cur.ToString()); cur.Clear(); }
                else cur.Append(c);
            }

            res.Add(cur.ToString());
            return res;
        }

        public double Fit(string key, string scene) => _fit[key][scene];

        /// <summary>Fit of a song for a venue: the venue's scene shares times the scene fits.</summary>
        public double VenueFit(string key, VenueDef v) => v.Scenes.Sum(kv => kv.Value * Fit(key, kv.Key));

        public LibrarySong Song(string key) => Library.First(s => s.Key == key);

        /// <summary>Library songs by descending Fit for one scene.</summary>
        public List<LibrarySong> TopFit(string scene, int n) =>
            Library.OrderByDescending(s => Fit(s.Key, scene)).ThenBy(s => s.Key, StringComparer.Ordinal).Take(n).ToList();

        public VenueDef Venue(string idOrPart)
        {
            var all = World.City.Venues;
            return all.FirstOrDefault(v => v.Id == idOrPart)
                ?? all.FirstOrDefault(v => v.Id.Contains(idOrPart))
                ?? throw new ArgumentException("no venue like '" + idOrPart + "'. Venues: " + string.Join(", ", all.Select(v => v.Id)));
        }

        public IEnumerable<LibrarySong> Resolve(string token)
        {
            var exact = Library.FirstOrDefault(s => s.Key == token);
            if (exact != null) return new[] { exact };
            var hits = Library.Where(s => (s.Artist + " " + s.Title).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (hits.Count == 0) throw new ArgumentException("no song like '" + token + "'");
            return hits.Take(1);
        }
    }

    static class Par
    {
        /// <summary>
        /// Runs f for seeds 1..n in parallel on every core; results come back in seed order. Each worker takes one
        /// seed at a time (no chunking), so a few long seeds never queue behind each other on one core.
        /// </summary>
        public static T[] Seeds<T>(int n, Func<int, T> f)
        {
            var res = new T[n];
            var seeds = System.Collections.Concurrent.Partitioner.Create(Enumerable.Range(0, n), System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering);
            Parallel.ForEach(seeds, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i => res[i] = f(i + 1));
            return res;
        }
    }

    static class Args
    {
        public static Dictionary<string, string> Parse(string[] a, int from = 1)
        {
            var d = new Dictionary<string, string>();
            for (int i = from; i < a.Length; i++)
            {
                if (!a[i].StartsWith("--")) throw new ArgumentException("unexpected " + a[i]);
                string k = a[i].Substring(2);
                if (i + 1 < a.Length && !a[i + 1].StartsWith("--")) d[k] = a[++i];
                else d[k] = "true";
            }

            return d;
        }

        public static string Get(this Dictionary<string, string> d, string k, string def) => d.TryGetValue(k, out var v) ? v : def;
        public static int Int(this Dictionary<string, string> d, string k, int def) => d.TryGetValue(k, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : def;
        public static double Dbl(this Dictionary<string, string> d, string k, double def) => d.TryGetValue(k, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : def;
    }

    static class F
    {
        public static string N(double v, string f = "0.00") => v.ToString(f, CultureInfo.InvariantCulture);
    }
}
