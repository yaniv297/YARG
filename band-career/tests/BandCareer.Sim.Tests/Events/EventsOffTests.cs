using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S4 T54: with events.enabled off the Sim behaves exactly as it did before S4 (specs/S4-events.md "The engine": "a switch").
    /// A CareerSim-like run (gigs, a promoted single, an album, a year of Mondays) must give the same state, byte for byte, as the
    /// pre-S4 code did. The fingerprint was taken from the code before T54 changed anything; the S4 fields (empty with events
    /// off) are left out of it.
    /// </summary>
    public class EventsOffTests
    {
        /// <summary>SHA-256 of the run's final state JSON without the S4 fields, from the code before T54 (2026-12-15).</summary>
        private const string PreS4Fingerprint = "59007aea14537c4084d661c8c5b9fedaeb68153e2707077716c0aacc7cfd584e"; // 12-17: a new band's good playing counts double for 6 gigs, fading out by gig 12 (execution.newBandBoost; at 0 the run is the one before, byte for byte). Before that, 12-17: a new band's first 4 gigs are 20-minute sets (tiers.newBandGigs; at 0 the run is the one before, byte for byte). Before that, 12-16 T142: album listeners talk once (the album model), not again per track; with that rule neutralised (record talk only, no sampler song talk, S2 counting album listeners' talk) the run is the T141 one byte for byte. Before that, 12-16 T141: two new recording fields (PendingFromAlbum, LastNewFromAlbum); with them left out the run is identical (its single is not on its album). Before that, 12-16 hits: release word of mouth slows beyond the band's circle (release.womBeyond; with it at 1 the run is the one before); gig word of mouth carries through people who LIKE the record (was: heard). Before that, 12-16: MONEY T128 deals and merch, T129 record income (the same run without its money fields is identical to before); T138 overplaying, T139 strangers expect known songs by venue size (wording left out)

        /// <summary>
        /// The fields S4 adds to the state (and Message.VenueId, below): empty or null with events off. Everything else must be
        /// untouched. T56 added Booking.Turnout, Release.FirstWeekReach and PublicationMemory.Delayed.
        /// </summary>
        private static readonly string[] S4Fields =
        {
            "EventLog", "Offers", "Cast", "Threads", "Roster", "HeldSparks", "VenueClosures", "ClosedOutlets", "Special", "EventId", "PersonId",
            "Turnout", "FirstWeekReach", "Delayed", "NextEventId",
        };

        internal static CareerState Run(Career c)
        {
            var keys = new[] { "k1", "k2", "k3", "k4", "m1", "m2", "m3", "m4", "m5", "m6", "m7", "m8", "m9", "m10" };
            var s = AlbumWorld.Band(c, keys);
            s.Funds = 20000;
            var venues = new[] { "punk-pub", "mixed-club", "pop-bar", "punk-pub", "mixed-club", "big-hall" };
            int gig = 0;
            for (int round = 0; round < 3; round++)
            {
                foreach (var venue in venues)
                {
                    var dates = c.BookingDates(s, venue).ToList();
                    if (dates.Count == 0) continue;
                    var o = c.RequestBooking(s, venue, dates.First());
                    s = o.State;
                    if (!o.Value.Accepted) continue;
                    for (int i = 0; i < 90 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
                    if (c.GigToday(s) == null) continue;
                    var set = keys.Skip(gig % 6).Take(4).ToArray();
                    var played = set.Select((k, i) => AlbumWorld.Take(k, 0.9 + 0.02 * i, i == 3)).ToArray();
                    var plan = new GigPlan { BookingId = c.GigToday(s).Id };
                    plan.Slots.AddRange(set.Select(k => new SlotPlan { SongKey = k, Mode = SlotMode.Play }));
                    s = c.PlayGig(s, plan, played, false).State;
                    gig++;
                }

                if (round == 0)
                {
                    var rec = c.RecordSingle(s, "k1", "k2");
                    s = rec.State;
                    var a = rec.Value.Recordings[0];
                    var b = rec.Value.Recordings[1];
                    s = c.ScheduleSingle(s, a.Id, b.Id, c.EarliestRelease(s, a.Id, b.Id)).State;
                    s = c.Promote(s, a.Id, PromotionKind.RadioPitch).State;
                    s = c.Promote(s, a.Id, PromotionKind.CampaignSmall).State;
                }

                if (round == 1)
                {
                    var (withAlbum, id) = AlbumWorld.Album(c, s, ReleaseKind.Album, "m1", "m2", "m3", "m4", "m5", "m6", "m7", "m8");
                    s = c.FinalizeProject(withAlbum, id, withAlbum.Today.AddDays(35)).State;
                }
            }

            for (int i = 0; i < 52; i++) s = c.Continue(s).State;
            Assert.That(s.Gigs.Count, Is.GreaterThanOrEqualTo(8), "the run plays gigs");
            Assert.That(s.Releases.Count(r => r.Kind == ReleaseKind.Album), Is.EqualTo(1), "the run puts out an album");
            return s;
        }

        internal static string WithoutS4(CareerState s, bool inbox = true)
        {
            var doc = JObject.Parse(s.ToJson());
            Strip(doc, null);
            if (!inbox) doc.Remove("Inbox");
            return doc.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static void Strip(JToken t, string parent)
        {
            if (t is JObject o)
            {
                foreach (var p in o.Properties().ToList())
                {
                    // Wording is left out (2026-12-16): text batches rewrite templates all the time, and this test is about
                    // the game, not the words. Which messages arrive, when and about what still counts.
                    bool wording = (parent == "Inbox" && (p.Name == "Title" || p.Name == "Body")) || (parent == "Reviews" && p.Name == "Line")
                                   || (parent == "Eras" && p.Name == "Name");
                    if (S4Fields.Contains(p.Name) || (p.Name == "VenueId" && parent == "Inbox") || wording) p.Remove();
                    else Strip(p.Value, p.Name);
                }
            }
            else if (t is JArray a)
            {
                foreach (var x in a) Strip(x, parent);
            }
        }

        internal static string Fingerprint(CareerState s)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(WithoutS4(s))).Select(b => b.ToString("x2")));
        }

        [Test]
        public void ACareerRunWithEventsOffIsExactlyWhatItWasBeforeS4()
        {
            var s = Run(AlbumWorld.Career());
            Assert.That(Fingerprint(s), Is.EqualTo(PreS4Fingerprint));
        }

        [Test]
        public void LoadingEventsDataCastAndRealArtistsChangesNothingWhileEventsAreOff()
        {
            var tuning = new Tuning();
            tuning.Events.Enabled = false;
            var plain = AlbumWorld.Build(tuning);
            var cast = EventWorld.LiveCast();
            var events = EventsLoader.Events(EventWorld.TestEvents, EventsLoader.ScopeFor(plain.Scenes, plain.Attributes, tuning, cast));
            var artists = EventsLoader.RealArtists(EventWorld.Fixture("real_artists.fixture.json"));
            var world = new World(plain.Attributes, plain.Scenes, plain.City, tuning, plain.Songs, plain.Publications, events, cast, artists);
            Assert.That(world.Events.Archetypes, Is.Not.Empty);
            Assert.That(world.RealArtists, Is.Not.Empty);

            var s = Run(new Career(world));
            Assert.That(Fingerprint(s), Is.EqualTo(PreS4Fingerprint));
            Assert.That(s.EventLog, Is.Empty);
            Assert.That(s.Offers, Is.Empty);
            Assert.That(s.Cast, Is.Empty);
            Assert.That(s.Roster, Is.Empty);
        }

        [Test]
        public void EventsThatOnlyTalkChangeNothingElseInACareer()
        {
            // Events on, with archetypes whose consequences are words, people and threads only: every hook runs (daily bands, Mondays,
            // sparks, gigs), yet gigs, listening, sparks, radio, fans and money are exactly as with events off.
            var tuning = new Tuning();
            tuning.Events.Enabled = true;
            tuning.Events.Bands.Detail.MeanDays = 3;
            tuning.Events.Bands.Detail.MinGapDays = 1;
            var plain = AlbumWorld.Build(tuning);
            var cast = EventWorld.LiveCast();
            JObject Sim(string id, string trigger, string cons) => EventWorld.Arch(id, cons, "[]", a =>
            {
                a["source"] = "simulation";
                if (trigger != null) a["conditions"] = JObject.Parse("{ \"trigger\": { \"kind\": \"" + trigger + "\" } }");
            });
            var json = EventWorld.EventsJson(
                EventWorld.Arch("hum", "[ { \"digest\": {} }, { \"history\": { \"on\": \"song\" } } ]", "[ { \"slot\": \"song\", \"selector\": \"anySong\" } ]", a => a["band"] = "detail"),
                EventWorld.Arch("chat", "[ { \"meet\": { \"role\": \"promoter\" } }, { \"startThread\": { \"family\": \"the-headliner\" } }, { \"post\": {} } ]", "[]", a => a["band"] = "detail"),
                Sim("story", "spark", "[ { \"deliverSpark\": {} }, { \"post\": {} } ]"),
                Sim("taped", "gig", "[ { \"digest\": {} } ]"),
                Sim("picked", "radio", "[ { \"meet\": { \"role\": \"presenter\" } }, { \"post\": {} } ]"),
                Sim("weekly", null, "[ { \"digest\": {} } ]"));
            var events = EventsLoader.Events(json, EventsLoader.ScopeFor(plain.Scenes, plain.Attributes, tuning, cast));
            var on = Run(new Career(new World(plain.Attributes, plain.Scenes, plain.City, tuning, plain.Songs, plain.Publications, events, cast)));
            var off = Run(AlbumWorld.Career());
            Assert.That(on.EventLog.Select(e => e.Archetype).Distinct(), Is.SupersetOf(new[] { "hum", "chat", "taped", "weekly" }), "the hooks ran");
            Assert.That(WithoutS4(on, false), Is.EqualTo(WithoutS4(off, false)));
            Assert.That(on.Inbox.Where(m => m.Id < CareerState.FirstEventId).Select(m => m.Id), Is.SubsetOf(off.Inbox.Select(m => m.Id)));
        }
    }
}
