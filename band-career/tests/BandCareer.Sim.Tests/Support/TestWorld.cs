using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// A small fixed world for tests: 6 attributes, 3 scenes (punk, folk, pop), 5 venues, a handful of songs
    /// with known attributes, and the code-default tuning (never the live tuning.json).
    /// </summary>
    public static class TestWorld
    {
        public static readonly string[] AttributeIds = { "energy", "rawness", "intimacy", "complexity", "catchiness", "heaviness" };

        public static LibrarySong Loud => Lib("loud", "The Shouters", "Loud", "punk", 150);
        public static LibrarySong Quiet => Lib("quiet", "The Whisperers", "Quiet", "country", 240);
        public static LibrarySong Hook => Lib("hook", "The Hooks", "Hook", "poprock", 200);
        public static LibrarySong Twisty => Lib("twisty", "The Mathletes", "Twisty", "prog", 480);
        public static LibrarySong Middle => Lib("middle", "The Averages", "Middle", "rock", 210);
        /// <summary>In the library but never rated: falls back to the "rock" genre average.</summary>
        public static LibrarySong Unrated => Lib("unrated", "Nobody Knows", "Unrated", "rock", 180);
        /// <summary>Rated under a different key on another machine; found through artist|title.</summary>
        public static LibrarySong OtherMachine => Lib("rb:999", "The Shouters", "Loud", "punk", 150);

        public static IEnumerable<LibrarySong> Library => new[] { Loud, Quiet, Hook, Twisty, Middle, Unrated };

        /// <summary>No letters in the inbox and a merch table from the start, so tests about other things aren't about those.</summary>
        public static Tuning Plain(Tuning tuning)
        {
            tuning = tuning ?? new Tuning();
            tuning.Letters.Enabled = false;
            tuning.Money.ShirtsCost = 0;
            tuning.Release.NearbyShare = 0;
            tuning.Tiers.OpeningBillCrowd = tuning.Tiers.SupportBillCrowd = 0;
            return tuning;
        }

        public static World Build(Tuning tuning = null)
        {
            var attributes = AttributeIds.Select(id => new AttributeDef { Id = id, Name = id }).ToList();
            var scenes = new List<SceneDef>
            {
                Scene("punk", 0.6, ("energy", 0.8), ("rawness", 0.8), ("complexity", -0.6)),
                Scene("folk", 0.55, ("intimacy", 0.8), ("heaviness", -0.8), ("energy", -0.3)),
                Scene("pop", 0.3, ("catchiness", 0.8), ("complexity", -0.3), ("heaviness", -0.3)),
            };
            var city = new CityDef
            {
                Id = "testcity",
                Name = "Test City",
                Currency = "£",
                SceneAudience = new Dictionary<string, int> { ["punk"] = 20000, ["folk"] = 15000, ["pop"] = 80000 },
                Venues = new List<VenueDef>
                {
                    Venue("punk-pub", 100, ("punk", 1.0)),
                    Venue("folk-room", 80, ("folk", 1.0)),
                    Venue("pop-bar", 140, ("pop", 1.0)),
                    Venue("mixed-club", 300, ("punk", 0.5), ("pop", 0.5)),
                    Venue("big-hall", 900, ("pop", 0.6), ("folk", 0.4)),
                },
            };
            var rated = new List<RatedSong>
            {
                Rated(Loud, energy: 9, rawness: 9, intimacy: 1, complexity: 2, catchiness: 6, heaviness: 7),
                Rated(Quiet, energy: 2, rawness: 3, intimacy: 9, complexity: 4, catchiness: 5, heaviness: 0),
                Rated(Hook, energy: 6, rawness: 2, intimacy: 4, complexity: 2, catchiness: 10, heaviness: 2),
                Rated(Twisty, energy: 6, rawness: 2, intimacy: 2, complexity: 10, catchiness: 2, heaviness: 6),
                Rated(Middle, energy: 5, rawness: 5, intimacy: 5, complexity: 5, catchiness: 5, heaviness: 5),
            };
            var catalog = new SongCatalog(AttributeIds, rated, Library);
            return new World(attributes, scenes, city, Plain(tuning), catalog);
        }

        public static Career Career(Tuning tuning = null) => new Career(Build(tuning));

        public static CareerState NewBand(Career career, ulong seed = 42, params LibrarySong[] songs) =>
            career.CreateBand("Test Band", seed, new GameDate(0), songs.Length > 0 ? songs : new[] { Loud, Quiet, Hook });

        public static LibrarySong Lib(string key, string artist, string title, string genre, double seconds) =>
            new LibrarySong { Key = key, Artist = artist, Title = title, Genre = genre, LengthSeconds = seconds };

        private static SceneDef Scene(string id, double appetite, params (string attr, double w)[] likes) =>
            new SceneDef { Id = id, Name = id, NewMaterialAppetite = appetite, Likes = likes.ToDictionary(l => l.attr, l => l.w) };

        private static VenueDef Venue(string id, int capacity, params (string scene, double w)[] scenes) =>
            new VenueDef { Id = id, Name = id, Area = "Test", Capacity = capacity, Scenes = scenes.ToDictionary(s => s.scene, s => s.w) };

        private static RatedSong Rated(LibrarySong s, double energy, double rawness, double intimacy, double complexity, double catchiness, double heaviness) =>
            new RatedSong
            {
                Key = s.Key, Artist = s.Artist, Title = s.Title, Genre = s.Genre,
                Values = new Dictionary<string, double>
                {
                    ["energy"] = energy, ["rawness"] = rawness, ["intimacy"] = intimacy,
                    ["complexity"] = complexity, ["catchiness"] = catchiness, ["heaviness"] = heaviness,
                },
            };
    }
}
