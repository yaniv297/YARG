using System;
using System.Collections.Generic;

namespace BandCareer.Sim
{
    public sealed partial class CareerState
    {
        /// <summary>
        /// The hand-written deep copy behind Clone(). Every field of every state class is copied; nothing mutable is
        /// shared with the original. Result equals FromJson(ToJson()), including dictionary order.
        /// </summary>
        private CareerState Copy() => new CareerState
        {
            Version = Version,
            BandName = BandName,
            Seed = Seed,
            CityId = CityId,
            StartedOn = StartedOn,
            Today = Today,
            Funds = Funds,
            Buzz = Buzz,
            SimulatedInARow = SimulatedInARow,
            FriendsGigs = FriendsGigs,
            ShirtsMadeOn = ShirtsMadeOn,
            LastGigDate = LastGigDate,
            FirstSellOutDone = FirstSellOutDone,
            FirstSungBackDone = FirstSungBackDone,
            LiveRepDamagedUntil = LiveRepDamagedUntil,
            NextId = NextId, NextEventId = NextEventId, NextMoneyId = NextMoneyId,
            Fans = StateCopy.Dict(Fans, f => f?.Copy()),
            Repertoire = StateCopy.Dict(Repertoire, r => r?.Copy()),
            Bookings = StateCopy.List(Bookings, b => b?.Copy()),
            Venues = StateCopy.Dict(Venues, v => v?.Copy()),
            Reputation = StateCopy.Dict(Reputation, r => r?.Copy()),
            Inbox = StateCopy.List(Inbox, m => m?.Copy()),
            Gigs = StateCopy.List(Gigs, g => g?.Copy()),
            Recordings = StateCopy.List(Recordings, r => r?.Copy()),
            Releases = StateCopy.List(Releases, r => r?.Copy()),
            Promotions = StateCopy.List(Promotions, p => p?.Copy()),
            Videos = StateCopy.List(Videos, v => v?.Copy()),
            MusicWorld = MusicWorld?.Copy(),
            FansAway = StateCopy.Dict(FansAway, d => d == null ? null : new Dictionary<string, double>(d)),
            Airplay = StateCopy.List(Airplay, a => a?.Copy()),
            Projects = StateCopy.List(Projects, p => p?.Copy()),
            Announcements = StateCopy.List(Announcements, a => a?.Copy()),
            TurnedAway = StateCopy.Dict(TurnedAway, x => x),
            TalkFriends = StateCopy.Dict(TalkFriends, x => x),
            TalkCurious = StateCopy.Dict(TalkCurious, x => x),
            Keen = StateCopy.Dict(Keen, x => x),
            Ledger = StateCopy.List(Ledger, x => x?.Copy()),
            Commitments = StateCopy.List(Commitments, x => x?.Copy()),
            Milestones = new System.Collections.Generic.List<string>(Milestones),
            StudioSessions = StateCopy.List(StudioSessions, x => x?.Copy()),
            Tours = StateCopy.List(Tours, x => x?.Copy()),
            RoadOffers = StateCopy.List(RoadOffers, x => x?.Copy()),
            ActAsks = StateCopy.List(ActAsks, x => x?.Copy()),
            LiveStanding = StateCopy.Dict(LiveStanding, x => x),
            FestivalApplications = StateCopy.List(FestivalApplications, x => x?.Copy()),
            FestivalHistory = StateCopy.List(FestivalHistory, x => x?.Copy()),
            UsualTakes = StateCopy.Dict(UsualTakes, x => x?.Copy()),
            Press = StateCopy.Dict(Press, x => x?.Copy()),
            Identity = Identity?.Copy(),
            EventLog = StateCopy.List(EventLog, x => x?.Copy()),
            Offers = StateCopy.List(Offers, x => x?.Copy()),
            Cast = StateCopy.List(Cast, x => x?.Copy()),
            Threads = StateCopy.List(Threads, x => x?.Copy()),
            Roster = StateCopy.Dict(Roster, x => x?.Copy()),
            HeldSparks = StateCopy.List(HeldSparks, x => x?.Copy()),
            VenueClosures = StateCopy.List(VenueClosures, x => x?.Copy()),
            ClosedOutlets = StateCopy.List(ClosedOutlets, x => x?.Copy()),
            Achievements = Achievements?.Copy(),
        };
    }

    /// <summary>Collection helpers for the state deep copy. Strings, enums and GameDate are immutable and copied by value.</summary>
    internal static class StateCopy
    {
        public static List<T> List<T>(List<T> src, Func<T, T> copy)
        {
            if (src == null) return null;
            var res = new List<T>(src.Count);
            foreach (var x in src) res.Add(copy(x));
            return res;
        }

        /// <summary>A fresh dictionary filled in the source's enumeration order, like a JSON round trip.</summary>
        public static Dictionary<string, T> Dict<T>(Dictionary<string, T> src, Func<T, T> copy)
        {
            if (src == null) return null;
            var res = new Dictionary<string, T>(src.Count);
            foreach (var kv in src) res.Add(kv.Key, copy(kv.Value));
            return res;
        }

        /// <summary>LibrarySong lives in World/ (no Copy of its own); it's small, so it's copied too rather than shared.</summary>
        public static LibrarySong Of(LibrarySong s) => s == null
            ? null
            : new LibrarySong { Key = s.Key, Artist = s.Artist, Title = s.Title, Genre = s.Genre, LengthSeconds = s.LengthSeconds };
    }
}
