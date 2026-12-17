using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// A world for album tests: the TestWorld's scenes and city with more attributes (melancholy, euphoria...) and a
    /// library big enough for albums. Unlisted attributes are 5. Code-default tuning unless a tweak is given.
    /// </summary>
    public static class AlbumWorld
    {
        public static readonly string[] AttributeIds =
        {
            "energy", "rawness", "intimacy", "complexity", "catchiness", "heaviness", "melancholy", "euphoria", "atmosphere", "aggression",
        };

        public sealed class Def
        {
            public LibrarySong Song;
            public Dictionary<string, double> Values;
        }

        private static readonly List<Def> Defs = BuildDefs();

        private static List<Def> BuildDefs()
        {
            var list = new List<Def>();
            void Add(string key, string artist, string genre, double seconds, params (string a, double v)[] values)
            {
                var vals = AttributeIds.ToDictionary(a => a, a => 5.0);
                foreach (var (a, v) in values) vals[a] = v;
                list.Add(new Def { Song = TestWorld.Lib(key, artist, Title(key), genre, seconds), Values = vals });
            }

            for (int i = 1; i <= 12; i++) Add("m" + i, "Medium Artist " + i, "rock", 240);
            for (int i = 1; i <= 5; i++) Add("q" + i, "Quiet Artist " + i, "rock", 240, ("energy", 1));
            for (int i = 1; i <= 5; i++) Add("x" + i, "Explosive Artist " + i, "rock", 240, ("energy", 9));
            double[] build = { 1, 2, 3, 4, 5, 5, 6, 7, 8, 9 };
            for (int i = 1; i <= 10; i++) Add("b" + i, "Build Artist " + i, "rock", 240, ("energy", build[i - 1]));
            for (int i = 1; i <= 8; i++)
                Add("s" + i, "Sad Artist " + i, "country", 230 + i, ("melancholy", 9), ("energy", 2), ("intimacy", 8), ("euphoria", 1), ("heaviness", 1),
                    ("aggression", 1), ("catchiness", 4));
            for (int i = 1; i <= 8; i++)
                Add("h" + i, "Happy Artist " + i, "poprock", 200, ("melancholy", 1), ("energy", 9), ("euphoria", 9), ("catchiness", 8), ("intimacy", 2));
            // Four sad songs by one artist (the cap) and a happy one.
            for (int i = 1; i <= 4; i++)
                Add("bt" + i, "The Beatles", "country", 180, ("melancholy", 9), ("energy", 2), ("intimacy", 8), ("euphoria", 1), ("heaviness", 1),
                    ("aggression", 1), ("catchiness", 4));
            Add("bt5", "the beatles!", "poprock", 180, ("melancholy", 1), ("energy", 9), ("euphoria", 9), ("catchiness", 8));
            for (int i = 1; i <= 6; i++) Add("p" + i, "Prog Artist " + i, "prog", 600, ("complexity", 9));
            for (int i = 1; i <= 18; i++) Add("k" + i, "Punk Artist " + i, "punk", 120, ("energy", 9), ("rawness", 9), ("complexity", 1));
            for (int i = 1; i <= 18; i++) Add("l" + i, "Long Artist " + i, "rock", 270);
            // Eclectic: each one pushes different attributes to the ends.
            var e = new (string a, double v)[][]
            {
                new[] { ("energy", 10.0), ("heaviness", 10.0), ("aggression", 10.0), ("intimacy", 0.0) },
                new[] { ("energy", 0.0), ("intimacy", 10.0), ("melancholy", 10.0), ("atmosphere", 0.0) },
                new[] { ("euphoria", 10.0), ("catchiness", 10.0), ("complexity", 0.0), ("rawness", 0.0) },
                new[] { ("complexity", 10.0), ("atmosphere", 10.0), ("catchiness", 0.0), ("euphoria", 0.0) },
                new[] { ("rawness", 10.0), ("aggression", 0.0), ("heaviness", 0.0), ("melancholy", 0.0) },
                new[] { ("energy", 10.0), ("euphoria", 0.0), ("atmosphere", 10.0), ("intimacy", 0.0) },
                new[] { ("energy", 0.0), ("complexity", 0.0), ("catchiness", 10.0), ("heaviness", 10.0) },
                new[] { ("melancholy", 0.0), ("rawness", 10.0), ("aggression", 10.0), ("complexity", 10.0) },
            };
            for (int i = 0; i < e.Length; i++) Add("e" + (i + 1), "Eclectic Artist " + (i + 1), "rock", 240, e[i]);
            return list;
        }

        /// <summary>In the library with a folk-ish genre but never rated (uses its genre's average).</summary>
        public static LibrarySong Untagged => TestWorld.Lib("u1", "Unrated Artist", "Unrated", "country", 240);

        public static string Title(string key) => "Song " + key.ToUpperInvariant();

        public static LibrarySong Song(string key) =>
            key == "u1" ? Untagged : Defs.First(d => d.Song.Key == key).Song;

        public static IEnumerable<LibrarySong> Library => Defs.Select(d => d.Song).Concat(new[] { Untagged });

        /// <summary>
        /// Five made-up publications for press tests: a punk zine, a folk journal, a pop site, a mainstream magazine across
        /// the three scenes and a small blog.
        /// </summary>
        public static List<PublicationDef> Publications() => new List<PublicationDef>
        {
            Pub("punk-zine", "Test Zine", "punk zine", 0.08, "fan", new[] { ("punk", 0.05) }, new[] { ("punk", 1.0) },
                new[] { ("rawness", 0.4), ("energy", 0.3) }, 0.2, 0.5, 0.6, 0.1),
            Pub("folk-journal", "Test Journal", "folk journal", 0.25, "critic", new[] { ("folk", 0.07) }, new[] { ("folk", 1.0) },
                new[] { ("intimacy", 0.4), ("melancholy", 0.2) }, 0.1, 0.1, 0.6, 0.1),
            Pub("pop-site", "Test Pop", "pop site", 0.35, "fan", new[] { ("pop", 0.05) }, new[] { ("pop", 1.0) },
                new[] { ("catchiness", 0.5), ("euphoria", 0.3) }, 0.3, 0.0, 0.2, 0.8),
            Pub("big-mag", "Test Monthly", "mainstream music magazine", 0.6, "plain", new[] { ("pop", 0.04), ("punk", 0.01), ("folk", 0.02) },
                new[] { ("pop", 0.4), ("punk", 0.3), ("folk", 0.3) }, new[] { ("catchiness", 0.3) }, 0.1, 0.1, 0.3, 0.6),
            Pub("blog", "Test Blog", "music blog", 0.12, "fan", new[] { ("punk", 0.01), ("folk", 0.01), ("pop", 0.01) },
                new[] { ("punk", 0.34), ("folk", 0.33), ("pop", 0.33) }, new (string, double)[0], 0.3, 0.3, 0.3, 0.4),
        };

        private static PublicationDef Pub(string id, string name, string kind, double threshold, string style, (string s, double r)[] reach,
            (string s, double w)[] taste, (string a, double w)[] leanings, double generosity, double contrarianism, double loyalty, double fashion) =>
            new PublicationDef
            {
                Id = id, Name = name, Kind = kind, AttentionThreshold = threshold, Style = style,
                Reach = reach.ToDictionary(x => x.s, x => x.r),
                Taste = new PublicationTaste { Scenes = taste.ToDictionary(x => x.s, x => x.w), Leanings = leanings.ToDictionary(x => x.a, x => x.w) },
                Temperament = new PublicationTemperament { Generosity = generosity, Contrarianism = contrarianism, Loyalty = loyalty, Fashion = fashion },
            };

        public static World Build(Tuning tuning = null, IReadOnlyList<PublicationDef> publications = null)
        {
            var test = TestWorld.Build();
            var attributes = AttributeIds.Select(id => new AttributeDef { Id = id, Name = id }).ToList();
            var scenes = new List<SceneDef>
            {
                Scene("punk", 0.6, ("energy", 0.8), ("rawness", 0.8), ("complexity", -0.6)),
                Scene("folk", 0.55, ("intimacy", 0.8), ("heaviness", -0.8), ("energy", -0.3), ("melancholy", 0.4)),
                Scene("pop", 0.3, ("catchiness", 0.8), ("euphoria", 0.4), ("complexity", -0.3), ("heaviness", -0.3)),
            };
            var rated = Defs.Select(d => new RatedSong { Key = d.Song.Key, Artist = d.Song.Artist, Title = d.Song.Title, Genre = d.Song.Genre, Values = d.Values }).ToList();
            var catalog = new SongCatalog(AttributeIds, rated, Library);
            return new World(attributes, scenes, test.City, TestWorld.Plain(tuning), catalog, publications);
        }

        public static Career Career(Action<AlbumTuning> tweak = null)
        {
            var t = new Tuning();
            tweak?.Invoke(t.Album);
            return new Career(Build(t));
        }

        /// <summary>A band with these songs adopted and mastered (by FC rehearsal takes), lots of money and some punk fans.</summary>
        public static CareerState Band(Career c, params string[] keys)
        {
            var s = c.CreateBand("Album Band", 42, new GameDate(0), keys.Select(Song));
            s = c.RecordRehearsal(s, keys.Select(k => Take(k, 1.0, true))).State;
            s.Funds = 100000;
            s.Fans["punk"] = new SceneFans { Established = 500 }; // FANS T90: base follow rate
            return s;
        }

        public static RawSlotResult Take(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        /// <summary>Starts a project, records the songs and puts them on the tracklist in order.</summary>
        public static (CareerState s, int projectId) Album(Career c, CareerState s, ReleaseKind format, params string[] keys)
        {
            var start = c.StartProject(s, "Test Record", format);
            s = start.State;
            int id = start.Value.Id;
            s = Record(c, s, id, keys);
            foreach (var k in keys)
            {
                var rec = s.Recordings.Single(r => r.SongKey == k);
                var add = c.AddTrack(s, id, rec.Id);
                Assert.That(add.Value.Added, Is.True, add.Value.Refusal);
                s = add.State;
            }

            return (s, id);
        }

        /// <summary>Records the songs for the project in one session (all mastered).</summary>
        public static CareerState Record(Career c, CareerState s, int projectId, params string[] keys)
        {
            var o = c.RecordForProject(s, projectId, keys);
            Assert.That(o.Value.Refusal, Is.Null);
            Assert.That(o.Value.NotMastered, Is.Empty);
            return o.State;
        }

        public static AlbumProject Project(CareerState s, int id) => s.Projects.Single(p => p.Id == id);

        public static int RecId(CareerState s, string key) => s.Recordings.Single(r => r.SongKey == key).Id;

        private static SceneDef Scene(string id, double appetite, params (string attr, double w)[] likes) =>
            new SceneDef { Id = id, Name = id, NewMaterialAppetite = appetite, Likes = likes.ToDictionary(l => l.attr, l => l.w) };
    }
}
