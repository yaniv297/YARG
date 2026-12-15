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

        private static RepertoireEntry AddToRepertoire(CareerState state, LibrarySong song)
        {
            if (song == null) throw new ArgumentNullException(nameof(song));
            if (state.Repertoire.TryGetValue(song.Key, out var existing)) return existing;
            var entry = new RepertoireEntry { Song = song, AdoptedOn = state.Today };
            state.Repertoire[song.Key] = entry;
            return entry;
        }

        internal VenueDef Venue(string id) => World.City.Venue(id);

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
