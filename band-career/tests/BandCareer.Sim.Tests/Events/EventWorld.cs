using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// A world for S4 event tests: the TestWorld's scenes and city (plus a historic venue, an iconic one and two places), songs by
    /// real artists in the library (a Bowie song, a song credited to "Paul McCartney &amp; Wings", one to "Queen &amp; David Bowie"),
    /// a handful of hand-made real artists, the live cast.json roles, and events data written for the test scenes. Code-default tuning.
    /// </summary>
    public static class EventWorld
    {
        public static LibrarySong LifeOnMars => TestWorld.Lib("lom", "David Bowie", "Life on Mars?", "punk", 230);
        public static LibrarySong UnderPressure => TestWorld.Lib("up", "Queen & David Bowie", "Under Pressure", "punk", 240);
        public static LibrarySong BandOnTheRun => TestWorld.Lib("botr", "Paul McCartney & Wings", "Band on the Run", "punk", 300);
        public static LibrarySong Jet => TestWorld.Lib("jet", "Wings", "Jet", "punk", 250);
        public static LibrarySong RealBand => TestWorld.Lib("rb", "The Real Band", "Their Song", "punk", 200);

        public static IEnumerable<LibrarySong> ExtraSongs => new[] { LifeOnMars, UnderPressure, BandOnTheRun, Jet, RealBand };

        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        public static string Fixture(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", name));

        public static CastData LiveCast() => EventsLoader.Cast(Live("cast.json"));

        /// <summary>Real artists for the test scenes. "The Real Band" is the original artist of "rb"; "Sleeper" is meant to be put inactive.</summary>
        public static List<RealArtistDef> Artists() => new List<RealArtistDef>
        {
            Artist("david bowie", "David Bowie"),
            Artist("paul mccartney", "Paul McCartney", "wings", "paul mccartney wings"),
            Artist("the real band", "The Real Band"),
            Artist("friendly band", "Friendly Band"),
            Artist("sleeper", "Sleeper"),
        };

        public static RealArtistDef Artist(string key, string name, params string[] aliases) => new RealArtistDef
        {
            Key = key, Name = name, Aliases = aliases.ToList(), Scene = "punk", Tier = "legendary", Stature = 4, SoundLeaning = 5,
            Affinities = new Dictionary<string, int> { ["punk"] = 3, ["folk"] = 1, ["pop"] = 2 },
            Credibility = new Dictionary<string, int> { ["punk"] = 2, ["folk"] = 1, ["pop"] = 1 },
            Events = EventVocabulary.ArtistRoles.ToList(), Confidence = "high",
        };

        /// <summary>The scope events data for this world is checked against.</summary>
        public static CompileScope Scope(Tuning tuning = null)
        {
            var w = TestWorld.Build(tuning);
            return EventsLoader.ScopeFor(w.Scenes, w.Attributes, w.Tuning, LiveCast());
        }

        public static World Build(string eventsJson = null, Tuning tuning = null, IEnumerable<RealArtistDef> artists = null)
        {
            tuning ??= new Tuning();
            var test = TestWorld.Build(tuning);
            var city = test.City;
            city.Venues.Add(new VenueDef { Id = "old-hall", Name = "The Old Hall", Capacity = 500, Status = "closed, historic", Closed = "1990", Scenes = { ["punk"] = 0.5, ["folk"] = 0.5 } });
            city.Venues.Add(new VenueDef { Id = "famous-hall", Name = "The Famous Hall", Capacity = 1500, Status = "closed, historic", Closed = "2008", Iconic = true, Scenes = { ["punk"] = 1.0 } });
            city.Places.Add(new VenueDef { Id = "test-shop", Name = "Test Records", Kind = "record shop", Capacity = 120, Scenes = { ["punk"] = 1.0 } });
            city.Places.Add(new VenueDef { Id = "test-church", Name = "St Test", Kind = "church", Capacity = 400, Scenes = { ["folk"] = 1.0 } });

            var library = TestWorld.Library.Concat(ExtraSongs).ToList();
            var rated = test.Songs.RatedProfiles().Select(p =>
            {
                var song = library.First(s => s.Key == p.Key);
                return new RatedSong { Key = p.Key, Artist = song.Artist, Title = song.Title, Genre = song.Genre, Values = p.Values.ToDictionary(kv => kv.Key, kv => kv.Value) };
            }).ToList();
            foreach (var s in ExtraSongs)
                rated.Add(new RatedSong
                {
                    Key = s.Key, Artist = s.Artist, Title = s.Title, Genre = s.Genre,
                    Values = new Dictionary<string, double> { ["energy"] = 8, ["rawness"] = 8, ["intimacy"] = 2, ["complexity"] = 2, ["catchiness"] = 6, ["heaviness"] = 5 },
                });
            var catalog = new SongCatalog(TestWorld.AttributeIds, rated, library);
            var cast = LiveCast();
            var events = EventsLoader.Events(eventsJson ?? TestEvents, EventsLoader.ScopeFor(test.Scenes, test.Attributes, tuning, cast));
            return new World(test.Attributes, test.Scenes, city, tuning, catalog, null, events, cast, (artists ?? Artists()).ToList());
        }

        public static Career Career(string eventsJson = null) => new Career(Build(eventsJson));

        /// <summary>A career with events switched on (the engine runs in Continue and PlayGig), tuning changed by <paramref name="tweak"/>.</summary>
        public static Career On(string eventsJson = null, Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            t.Events.Enabled = true;
            tweak?.Invoke(t);
            return new Career(Build(eventsJson, t));
        }

        public static EventSubject S(SubjectKind kind, object id) => new EventSubject(kind, Convert.ToString(id, System.Globalization.CultureInfo.InvariantCulture));

        /// <summary>Fires an archetype with these subjects straight away (no conditions, no selectors), on the state itself.</summary>
        public static EventEffects Fire(Career c, CareerState s, string archetype, Dictionary<string, EventSubject> subjects = null, EventTrigger trigger = null)
        {
            var a = c.World.Events.Archetype(archetype);
            return EventEngine.Fire(c, s, new EventCandidate { Archetype = a, Subjects = subjects ?? new Dictionary<string, EventSubject>(), Variants = a.Variants, Weight = 1 }, trigger);
        }

        /// <summary>An archetype with these subjects (slot, selector, args) and consequences; specificity follows the subjects.</summary>
        public static JObject Arch(string id, string consequences, string subjects = "[]", Action<JObject> change = null) => ArchetypeJson(id, a =>
        {
            a["subjects"] = JArray.Parse(subjects);
            a["consequences"] = JArray.Parse(consequences);
            bool specific = ((JArray) a["subjects"]).Any(x => new[] { "anySong", "oldRecording", "album", "triggerRecording", "lovedSong", "bSideRecording" }.Contains((string) x["selector"]));
            a["specificity"] = specific ? "specific" : "broad";
            change?.Invoke(a);
        });

        public const string VenueSlot = "{ \"slot\": \"venue\", \"selector\": \"venue\" }";
        public const string PersonSlot = "{ \"slot\": \"person\", \"selector\": \"castBy\", \"args\": { \"role\": \"promoter\" } }";
        public const string RecordingSlot = "{ \"slot\": \"recording\", \"selector\": \"oldRecording\", \"args\": { \"minYears\": 0 } }";
        public const string AlbumSlot = "{ \"slot\": \"album\", \"selector\": \"album\" }";
        public const string PublicationSlot = "{ \"slot\": \"publication\", \"selector\": \"publication\" }";
        public const string ShowSlot = "{ \"slot\": \"show\", \"selector\": \"media\" }";
        public const string PlaceSlot = "{ \"slot\": \"place\", \"selector\": \"place\" }";

        /// <summary>A band on day 1000 (about three years in) with these songs adopted and the given artists active in its roster.</summary>
        public static CareerState Band(Career c, IEnumerable<LibrarySong> songs = null, params string[] activeArtists)
        {
            var s = c.CreateBand("Event Band", 42, new GameDate(0), songs ?? new[] { TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle });
            s.Today = new GameDate(1000);
            foreach (var key in activeArtists) Roster(s, key, ArtistState.Established);
            return s;
        }

        public static void Roster(CareerState s, string key, ArtistState state, int? year = null) =>
            s.Roster[key] = new RosterArtist { Key = key, Name = key, State = state, ChangedYear = year ?? s.Today.Year - 1 };

        /// <summary>A recording of a song, released (as the A-side of its own single) when releasedOn is given.</summary>
        public static Recording Record(CareerState s, string songKey, GameDate recordedOn, GameDate? releasedOn = null, double popularity = 0, long listens = 0)
        {
            var r = new Recording { Id = s.TakeId(), SongKey = songKey, RecordedOn = recordedOn, ReleasedOn = releasedOn, Popularity = popularity, TotalListens = listens };
            s.Recordings.Add(r);
            if (releasedOn.HasValue)
            {
                var rel = new Release { Id = s.TakeId(), Kind = ReleaseKind.Single, Title = songKey, Date = releasedOn.Value, ASide = r.Id, Reported = true };
                r.FirstReleaseId = rel.Id;
                s.Releases.Add(rel);
            }

            return r;
        }

        /// <summary>An EP or album of the given recordings (already made), out on the date.</summary>
        public static Release Album(CareerState s, GameDate date, params Recording[] tracks)
        {
            var rel = new Release { Id = s.TakeId(), Kind = ReleaseKind.Album, Title = "Test Album", Date = date, Reported = true, Tracks = tracks.Select(t => t.Id).ToList() };
            foreach (var t in tracks)
            {
                t.ReleasedOn ??= date;
                t.FirstReleaseId ??= rel.Id;
            }

            s.Releases.Add(rel);
            return rel;
        }

        public static GigRecord Gig(CareerState s, string venueId, GameDate date, params string[] songs)
        {
            var g = new GigRecord { Id = s.TakeId(), VenueId = venueId, Date = date, SongKeys = songs.ToList() };
            s.Gigs.Add(g);
            return g;
        }

        public static CastMember Person(CareerState s, string role, double curiosity = 0.5, double warmth = 0)
        {
            var p = new CastMember { Id = s.TakeId(), Role = role, Name = "Test " + role, Personality = new Personality { Curiosity = curiosity }, Warmth = warmth };
            s.Cast.Add(p);
            return p;
        }

        /// <summary>One archetype as JSON, with every required field; <paramref name="change"/> edits it before use.</summary>
        public static JObject ArchetypeJson(string id = "test-archetype", Action<JObject> change = null)
        {
            var a = new JObject
            {
                ["id"] = id, ["name"] = "Test archetype", ["category"] = "fans", ["areas"] = new JArray("fans"), ["source"] = "world",
                ["format"] = "news", ["band"] = "detail", ["importance"] = 1, ["tone"] = "positive", ["specificity"] = "broad",
                ["consequences"] = new JArray(new JObject { ["digest"] = new JObject() }),
                ["variants"] = new JArray(new JObject { ["id"] = "only", ["lines"] = new JArray("Something happened.") }),
            };
            change?.Invoke(a);
            return a;
        }

        public static string EventsJson(params JObject[] archetypes) => EventsJson(null, archetypes);

        public static string EventsJson(JArray media, params JObject[] archetypes) => new JObject
        {
            ["format"] = 1,
            ["families"] = new JArray(new JObject { ["id"] = "the-headliner", ["name"] = "the headliner" }, new JObject { ["id"] = "the-sync", ["name"] = "the sync" }),
            ["media"] = media ?? TestMedia(),
            ["archetypes"] = new JArray(archetypes),
        }.ToString();

        public static JArray TestMedia() => new JArray(
            new JObject { ["id"] = "real-show", ["name"] = "A Real Show", ["kind"] = "tv", ["real"] = true },
            new JObject { ["id"] = "real-film", ["name"] = "A Real Film", ["kind"] = "film", ["real"] = true },
            new JObject { ["id"] = "fake-show", ["name"] = "A Made-up Show", ["kind"] = "tv", ["real"] = false },
            new JObject { ["id"] = "fake-film", ["name"] = "A Made-up Film", ["kind"] = "film", ["real"] = false });

        /// <summary>The default events for this world: a real-artist recommendation and a cover by an artist who isn't the original.</summary>
        public static string TestEvents => EventsJson(
            ArchetypeJson("recommends", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = new JArray(
                    new JObject { ["slot"] = "recording", ["selector"] = "oldRecording", ["args"] = new JObject { ["minYears"] = 0 } },
                    new JObject { ["slot"] = "artist", ["selector"] = "artistFor", ["args"] = new JObject { ["of"] = "recording", ["role"] = "recommend" } });
            }),
            ArchetypeJson("artist-then-song", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = new JArray(
                    new JObject { ["slot"] = "artist", ["selector"] = "artistAny", ["args"] = new JObject { ["role"] = "cover" } },
                    new JObject { ["slot"] = "song", ["selector"] = "anySong" });
            }),
            ArchetypeJson("album-praise", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = new JArray(
                    new JObject { ["slot"] = "album", ["selector"] = "album" },
                    new JObject { ["slot"] = "artist", ["selector"] = "artistFor", ["args"] = new JObject { ["of"] = "album" } });
            }));
    }
}
