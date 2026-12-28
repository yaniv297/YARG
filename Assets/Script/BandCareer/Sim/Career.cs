using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// The simulation's single public face. Commands take a state, never change it, and return the new
    /// state plus what happened. Nothing here reads files or a clock. Each area of the rules lives in its
    /// own partial file (Calendar, Repertoire, Booking, Gig...).
    /// </summary>
    public sealed partial class Career
    {
        public World World { get; }
        public Tuning Tuning => World.Tuning;

        public Career(World world)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
        }

        /// <summary>
        /// A new band in the world's city on <paramref name="start"/>, with friends and family but no scene fans,
        /// and its starting songs adopted.
        /// </summary>
        public CareerState CreateBand(string name, ulong seed, GameDate start, IEnumerable<LibrarySong> startingSongs)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("a band needs a name", nameof(name));
            var state = new CareerState
            {
                BandName = name.Trim(),
                Seed = seed,
                CityId = World.City.Id,
                StartedOn = start,
                Today = start,
            };
            Money.Record(state, LedgerKinds.Start, Tuning.Start.Funds); // MONEY T127
            foreach (var song in startingSongs ?? Enumerable.Empty<LibrarySong>())
            {
                AddToRepertoire(state, song);
            }

            return state;
        }

        /// <summary>Adds a library song to the repertoire. No limit; adopting a song twice changes nothing.</summary>
        public Outcome<RepertoireEntry> Adopt(CareerState state, LibrarySong song)
        {
            var next = state.Clone();
            var entry = AddToRepertoire(next, song);
            return new Outcome<RepertoireEntry>(next, entry);
        }

        /// <summary>
        /// A song the band took on but never touched: not rehearsed, played, simulated or recorded. Such a song can be let go
        /// again, as if it had never been taken on.
        /// </summary>
        public static bool Untouched(CareerState state, string songKey) =>
            state.Repertoire.TryGetValue(songKey, out var e) && e.MasteryPoints == 0 && e.Recent.Count == 0 && e.TimesPlayed == 0
            && e.TimesSimulated == 0 && !e.Debuted && e.BestPercent <= 0 && state.Recordings.All(r => r.SongKey != songKey);

        /// <summary>Lets go of an untouched song (see Untouched). Anything else stays: the band's history keeps it.</summary>
        public Outcome<bool> Drop(CareerState state, string songKey)
        {
            if (!Untouched(state, songKey)) throw new ArgumentException("only a song the band never touched can be let go", nameof(songKey));
            var next = state.Clone();
            next.Repertoire.Remove(songKey);
            return new Outcome<bool>(next, true);
        }

        private static RepertoireEntry AddToRepertoire(CareerState state, LibrarySong song)
        {
            if (song == null) throw new ArgumentNullException(nameof(song));
            if (state.Repertoire.TryGetValue(song.Key, out var existing)) return existing;
            var entry = new RepertoireEntry { Song = song, AdoptedOn = state.Today };
            state.Repertoire[song.Key] = entry;
            return entry;
        }

        internal VenueDef Venue(string id) => World.City.Venue(id);

        /// <summary>Fans of this scene who live in other cities.</summary>
        public static double AwayFans(CareerState s, string sceneId) =>
            s.FansAway?.Values.Sum(d => d != null && d.TryGetValue(sceneId, out var n) ? n : 0) ?? 0;

        public static double FansIn(CareerState s, string cityId, string sceneId) =>
            s.FansAway != null && s.FansAway.TryGetValue(cityId, out var d) && d.TryGetValue(sceneId, out var n) ? n : 0;

        /// <summary>
        /// T171: the band's fans in a city as the world there sees them: those it won playing there, and its share of the fans
        /// its records won away from home (never placed anywhere), by the city's share of the scene's listeners in the world.
        /// So a record that travels opens doors abroad before the band has set foot there. Home: the fans won there.
        /// </summary>
        /// <remarks>
        /// T174: those of them living in the home country (SceneFans.HomeShare: domestic campaigns, the home stations, word of
        /// mouth from home) are spread over the home country's other cities instead, by their share of its listeners.
        /// </remarks>
        public double FansKnownIn(CareerState s, CityDef city, string sceneId)
        {
            double met = FansIn(s, city.Id, sceneId);
            if (city.Id == World.City.Id || !s.Fans.TryGetValue(sceneId, out var f) || f == null) return met;
            double aud = city.SceneAudience.TryGetValue(sceneId, out var a) ? a : 0;
            double share = aud / Math.Max(1, Listening.WorldSize(Tuning.Release, sceneId));
            double home = Math.Max(0, Math.Min(1, f.HomeShare));
            double atHome = 0;
            if (home > 0 && !World.Abroad(city))
            {
                double country = HomeAudience(sceneId);
                if (country > 0) atHome = f.ElsewhereTotal * home * aud / country;
            }

            return met + f.ElsewhereTotal * (1 - home) * share + atHome;
        }

        private Dictionary<string, double> _homeAudience;

        /// <summary>T174: listeners of a scene in the home country's cities other than the home city.</summary>
        private double HomeAudience(string sceneId)
        {
            var d = _homeAudience ??= new Dictionary<string, double>();
            lock (d)
            {
                if (d.TryGetValue(sceneId, out var n)) return n;
                n = World.City.Elsewhere.Where(c => !World.Abroad(c)).Sum(c => c.SceneAudience.TryGetValue(sceneId, out var x) ? x : 0);
                d[sceneId] = n;
                return n;
            }
        }

        /// <summary>T171: FansKnownIn over the scenes.</summary>
        public double FansKnownIn(CareerState s, CityDef city) => World.Scenes.Sum(x => FansKnownIn(s, city, x.Id));

        internal SongProfile Profile(CareerState state, string songKey)
        {
            if (state.Repertoire.TryGetValue(songKey, out var entry)) return World.Songs.Profile(entry.Song);
            return World.Songs.Profile(songKey);
        }

        /// <param name="id">The message id; the band's next id when null (S4 messages bring their own, from the events counter).</param>
        internal Message Post(CareerState state, string kind, string title, string body, int? gigId = null, int? recordingId = null, int? releaseId = null,
            int? id = null)
        {
            var m = new Message
            {
                Id = id ?? state.TakeId(), Date = state.Today, Kind = kind, Title = title, Body = body, GigId = gigId, RecordingId = recordingId,
                ReleaseId = releaseId,
            };
            state.Inbox.Add(m);
            return m;
        }
    }
}
