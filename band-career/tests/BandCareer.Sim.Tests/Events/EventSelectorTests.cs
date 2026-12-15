using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S4 T55: subject selectors, boosters and "never the original artist" (specs/S4-events.md "Conditions, subjects and boosters",
    /// "Never the original artist").
    /// </summary>
    public class EventSelectorTests
    {
        private static GameDate Day(int d) => new GameDate(d);

        private static EventCandidate Check(World w, CareerState s, string archetype, ulong seed, EventTrigger trigger = null)
        {
            var rng = Rng.For(seed, "test", archetype);
            return EventEligibility.Check(new EventContext(w, s, trigger), w.Events.Archetype(archetype), ref rng);
        }

        private static IEnumerable<EventCandidate> Picks(World w, CareerState s, string archetype, int seeds = 200, Func<ulong, EventTrigger> trigger = null)
        {
            for (ulong seed = 1; seed <= (ulong) seeds; seed++)
                yield return Check(w, s, archetype, seed, trigger?.Invoke(seed));
        }

        /// <summary>A band that recorded and released these songs (each its own single, a year ago).</summary>
        private static CareerState Released(Career c, IEnumerable<LibrarySong> songs, params string[] artists)
        {
            var list = songs.ToList();
            var s = EventWorld.Band(c, list, artists);
            foreach (var song in list) EventWorld.Record(s, song.Key, Day(600), Day(640));
            return s;
        }

        // ---- boosters ----

        [Test]
        public void ABoosterOnlyMultipliesTheWeightAndNeverMakesAnArchetypeEligible()
        {
            var json = EventWorld.EventsJson(EventWorld.ArchetypeJson("boosted", a =>
            {
                a["weight"] = 2.0;
                a["conditions"] = JObject.Parse("{ \"gigsPlayed\": { \"min\": 3 } }");
                a["boosters"] = JArray.Parse("[ { \"when\": { \"yearsActive\": { \"min\": 1 } }, \"factor\": 3 }, { \"when\": { \"fansAtLeast\": { \"count\": 1000 } }, \"factor\": 5 } ]");
            }));
            var c = EventWorld.Career(json);
            var w = c.World;
            var s = EventWorld.Band(c); // three years in: the first booster is true
            EventWorld.Gig(s, "punk-pub", Day(10));
            s.Fans["punk"] = new SceneFans { Casual = 5000 }; // the second too

            Assert.That(Check(w, s, "boosted", 1), Is.Null, "both boosters true, conditions false: still not eligible");

            for (int i = 0; i < 2; i++) EventWorld.Gig(s, "punk-pub", Day(20 + i));
            var cand = Check(w, s, "boosted", 1);
            Assert.That(cand, Is.Not.Null);
            Assert.That(cand.Weight, Is.EqualTo(2.0 * 3 * 5).Within(1e-9));
            Assert.That(cand.Boosted.Count, Is.EqualTo(2));

            s.Fans.Clear();
            Assert.That(Check(w, s, "boosted", 1).Weight, Is.EqualTo(6).Within(1e-9), "a false booster leaves the weight alone");
        }

        // ---- the roster ----

        [Test]
        public void ArtistSelectorsReadOnlyTheActiveRoster()
        {
            var c = EventWorld.Career();
            var w = c.World;
            var s = Released(c, new[] { TestWorld.Loud, TestWorld.Hook });
            EventWorld.Roster(s, "friendly band", ArtistState.Major);
            EventWorld.Roster(s, "sleeper", ArtistState.Inactive);
            EventWorld.Roster(s, "paul mccartney", ArtistState.Returning);
            // david bowie and the real band exist in real_artists but aren't in this save's roster.

            var seen = new HashSet<string>();
            foreach (var arch in new[] { "recommends", "artist-then-song" })
            foreach (var cand in Picks(w, s, arch))
            {
                Assert.That(cand, Is.Not.Null, arch);
                seen.Add(cand.Subjects["artist"].Id);
            }

            Assert.That(seen, Is.EquivalentTo(new[] { "friendly band", "paul mccartney" }), "only active roster artists, returning ones included");

            // Nobody active: no candidate, so not eligible.
            s.Roster["friendly band"].State = ArtistState.Inactive;
            s.Roster["paul mccartney"].State = ArtistState.Inactive;
            Assert.That(Picks(w, s, "recommends", 20).All(x => x == null), Is.True);

            // A roster key the real-artist file doesn't know is never named either.
            EventWorld.Roster(s, "not in the file", ArtistState.Major);
            Assert.That(Picks(w, s, "artist-then-song", 20).All(x => x == null), Is.True);
        }

        // ---- never the original artist ----

        [Test]
        public void ARealArtistIsNeverPairedWithTheirOwnSongFromThePlayersCatalogue()
        {
            var c = EventWorld.Career();
            var w = c.World;
            // A Bowie song, a song Bowie shares a credit on, two McCartney songs (one credited to Wings only), and two others.
            var songs = new[] { EventWorld.LifeOnMars, EventWorld.UnderPressure, EventWorld.BandOnTheRun, EventWorld.Jet, EventWorld.RealBand, TestWorld.Loud };
            var s = Released(c, songs, "david bowie", "paul mccartney", "the real band", "friendly band");
            var original = new Dictionary<string, string>
            {
                ["lom"] = "david bowie", ["up"] = "david bowie", ["botr"] = "paul mccartney", ["jet"] = "paul mccartney", ["rb"] = "the real band",
            };

            var pairs = new HashSet<(string song, string artist)>();
            foreach (var arch in new[] { "recommends", "artist-then-song" })
            foreach (var cand in Picks(w, s, arch, 400))
            {
                Assert.That(cand, Is.Not.Null, arch);
                var subject = cand.Subjects.ContainsKey("song") ? cand.Subjects["song"] : cand.Subjects["recording"];
                string songKey = OriginalArtist.SongKeysOf(new EventContext(w, s), subject).Single();
                string artist = cand.Subjects["artist"].Id;
                Assert.That(original.TryGetValue(songKey, out var orig) && orig == artist, Is.False, arch + " paired " + artist + " with their own " + songKey);
                pairs.Add((songKey, artist));
            }

            // The rule drops pairings, not artists: Bowie still turns up with songs that aren't his.
            Assert.That(pairs.Any(p => p.artist == "david bowie" && p.song == "botr"), Is.True);
            Assert.That(pairs.Any(p => p.artist == "paul mccartney" && p.song == "lom"), Is.True);
            Assert.That(pairs.Any(p => p.song == "lom"), Is.True);
        }

        [Test]
        public void ARecordWithTheArtistsSongOnItIsNeverPairedWithThem()
        {
            var c = EventWorld.Career();
            var w = c.World;
            var s = EventWorld.Band(c, new[] { TestWorld.Loud, EventWorld.LifeOnMars, TestWorld.Hook }, "david bowie", "friendly band");
            EventWorld.Album(s, Day(500), EventWorld.Record(s, "loud", Day(400)), EventWorld.Record(s, "lom", Day(400)), EventWorld.Record(s, "hook", Day(400)));
            var artists = Picks(w, s, "album-praise").Select(x => x.Subjects["artist"].Id).Distinct().ToList();
            Assert.That(artists, Is.EqualTo(new[] { "friendly band" }), "Bowie is on the record's tracklist, so never with it");
        }

        [Test]
        public void WithNoValidPairingTheArchetypeIsNotEligible()
        {
            var c = EventWorld.Career();
            var w = c.World;
            // The only songs are Bowie's and McCartney's; the only active artists are Bowie and McCartney.
            var s = Released(c, new[] { EventWorld.LifeOnMars, EventWorld.UnderPressure }, "david bowie");
            Assert.That(Picks(w, s, "recommends", 50).All(x => x == null), Is.True, "every candidate artist is the original artist");
            Assert.That(Picks(w, s, "artist-then-song", 50).All(x => x == null), Is.True);

            // McCartney joins the roster: the pairing exists, so it's eligible every time, whichever slot comes first.
            EventWorld.Roster(s, "paul mccartney", ArtistState.Established);
            foreach (var arch in new[] { "recommends", "artist-then-song" })
            {
                var all = Picks(w, s, arch, 100).ToList();
                Assert.That(all.All(x => x != null), Is.True, arch + ": a valid pairing exists, so a pick must find it (earlier picks are retried)");
                Assert.That(all.All(x => x.Subjects["artist"].Id == "paul mccartney"), Is.True);
            }
        }

        [Test]
        public void TheOriginalArtistMatchReadsNormalisedNamesAliasesAndSharedCredits()
        {
            var bowie = EventWorld.Artist("david bowie", "David Bowie");
            var macca = EventWorld.Artist("paul mccartney", "Paul McCartney", "wings", "paul mccartney wings");
            var beatles = EventWorld.Artist("the beatles", "The Beatles");
            Assert.That(OriginalArtist.Is(bowie, "David Bowie"), Is.True);
            Assert.That(OriginalArtist.Is(bowie, "DAVID BOWIE."), Is.True, "normalised like song keys");
            Assert.That(OriginalArtist.Is(bowie, "Queen & David Bowie"), Is.True, "a shared credit counts");
            Assert.That(OriginalArtist.Is(bowie, "David Bowie feat. Somebody"), Is.True);
            Assert.That(OriginalArtist.Is(macca, "Wings"), Is.True, "an alias");
            Assert.That(OriginalArtist.Is(macca, "Paul McCartney & Wings"), Is.True);
            Assert.That(OriginalArtist.Is(beatles, "Beatles"), Is.True, "with or without the leading 'the'");
            Assert.That(OriginalArtist.Is(beatles, "The Beatles"), Is.True);
            Assert.That(OriginalArtist.Is(bowie, "The Shouters"), Is.False);
            Assert.That(OriginalArtist.Is(macca, "Paul Simon"), Is.False);
            Assert.That(OriginalArtist.Is(bowie, null), Is.False);
        }

        // ---- media ----

        [Test]
        public void TheMediaSelectorNeverGivesARealNameToANegativeArchetypeOrADilemma()
        {
            JObject Arch(string id, string tone, bool dilemma) => EventWorld.ArchetypeJson(id, a =>
            {
                a["tone"] = tone;
                if (dilemma)
                {
                    a["format"] = "decision";
                    a["dilemma"] = true;
                    a["options"] = JArray.Parse("[ { \"id\": \"a\", \"label\": \"A\" }, { \"id\": \"b\", \"label\": \"B\" } ]");
                }

                a["subjects"] = JArray.Parse("[ { \"slot\": \"show\", \"selector\": \"media\" } ]");
            });
            var c = EventWorld.Career(EventWorld.EventsJson(Arch("good", "positive", false), Arch("plain", "neutral", false), Arch("bad", "negative", false),
                Arch("dilemma", "neutral", true)));
            var w = c.World;
            var s = EventWorld.Band(c);
            bool Real(EventCandidate x) => w.Events.MediaItem(x.Subjects["show"].Id).Real;

            foreach (var arch in new[] { "bad", "dilemma" })
            {
                var picks = Picks(w, s, arch, 300).ToList();
                Assert.That(picks.All(x => x != null && !Real(x)), Is.True, arch + " got a real name");
            }

            foreach (var arch in new[] { "good", "plain" })
            {
                var picks = Picks(w, s, arch, 300).ToList();
                Assert.That(picks.Any(Real), Is.True, arch + " can name a real production");
                Assert.That(picks.Any(x => !Real(x)), Is.True, arch + " can name a made-up one too");
            }

            // Only real media in the list: a complication has nothing to pick, so it isn't eligible.
            var onlyReal = new JArray(EventWorld.TestMedia().Where(m => (bool) m["real"]));
            var c2 = EventWorld.Career(EventWorld.EventsJson(onlyReal, Arch("bad", "negative", false)));
            Assert.That(Picks(c2.World, EventWorld.Band(c2), "bad", 50).All(x => x == null), Is.True);
        }

        [Test]
        public void TheLiveMediaFollowsTheSparkSizeAndScene()
        {
            // tv-drama-sync needs a large spark; its show comes from the media list that fits the spark's size and scene.
            var world = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), Live("events.json"), Live("cast.json"), null);
            var c = new Career(world);
            var s = c.CreateBand("Sync", 1, new GameDate(0), Enumerable.Empty<LibrarySong>());
            s.Today = Day(900);
            var rec = EventWorld.Record(s, "some-song", Day(300), Day(320));
            var small = Check(world, s, "tv-drama-sync", 1, new EventTrigger { Kind = "spark", Size = "small", RecordingId = rec.Id, SceneId = "punk" });
            Assert.That(small, Is.Null, "a small spark is never a TV sync");
            foreach (ulong seed in Enumerable.Range(1, 60).Select(i => (ulong) i))
            {
                var cand = Check(world, s, "tv-drama-sync", seed, new EventTrigger { Kind = "spark", Size = "huge", RecordingId = rec.Id, SceneId = "punk" });
                Assert.That(cand, Is.Not.Null);
                var show = world.Events.MediaItem(cand.Subjects["show"].Id);
                Assert.That(show.Kind, Is.EqualTo("tv"));
                Assert.That(show.Scenes.Count == 0 || show.Scenes.Contains("punk"), Is.True, show.Id);
                Assert.That(show.Sizes.Count == 0 || show.Sizes.Contains("huge"), Is.True, show.Id);
                Assert.That(cand.Subjects["recording"].Id, Is.EqualTo(rec.Id.ToString()));
            }
        }

        private static string Live(string name) => System.IO.File.ReadAllText(System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        // ---- picking ----

        [Test]
        public void SelectorsLeanAwayFromRecentSubjects()
        {
            var json = EventWorld.EventsJson(EventWorld.ArchetypeJson("any-song", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = JArray.Parse("[ { \"slot\": \"song\", \"selector\": \"anySong\" } ]");
            }));
            var c = EventWorld.Career(json);
            var w = c.World;
            var s = EventWorld.Band(c, new[] { TestWorld.Loud, TestWorld.Quiet });
            int Loud() => Picks(w, s, "any-song", 400).Count(x => x.Subjects["song"].Id == "loud");
            int even = Loud();
            Assert.That(even, Is.InRange(150, 250), "two songs, even odds");

            s.EventLog.Add(new EventRecord { Id = 1, Archetype = "x", Date = Day(900), Subjects = { ["song"] = new EventSubject(SubjectKind.Song, "loud") } });
            int recent = Loud();
            Assert.That(recent, Is.LessThan(even * 0.5), "a song used by an event this year is picked less (factor " + w.Tuning.Events.RecentSubjectFactor + ")");
            Assert.That(recent, Is.GreaterThan(0), "less, not never");

            s.EventLog[0].Date = Day(1000 - w.Tuning.Events.RecentSubjectDays - 1);
            Assert.That(Loud(), Is.InRange(150, 250), "long enough ago, it's back to even");
        }

        [Test]
        public void TheSameSeedPicksTheSameSubjectsAndPickingNeverChangesTheState()
        {
            var c = EventWorld.Career();
            var w = c.World;
            var s = Released(c, new[] { TestWorld.Loud, TestWorld.Hook, TestWorld.Quiet, EventWorld.LifeOnMars }, "david bowie", "friendly band", "paul mccartney");
            string before = s.ToJson();
            var a = Picks(w, s, "recommends", 50).Select(x => string.Join(",", x.Subjects.Values)).ToList();
            var b = Picks(w, s, "recommends", 50).Select(x => string.Join(",", x.Subjects.Values)).ToList();
            Assert.That(b, Is.EqualTo(a));
            Assert.That(a.Distinct().Count(), Is.GreaterThan(3), "different seeds give different picks");
            Assert.That(s.ToJson(), Is.EqualTo(before));
        }

        [Test]
        public void SelectorsFindWhatTheyShould()
        {
            var c = EventWorld.Career();
            var w = c.World;
            var s = EventWorld.Band(c);
            var ctx = new EventContext(w, s, new EventTrigger { Kind = "spark", SceneId = "folk" });
            var scope = EventsLoader.ScopeFor(w.Scenes, w.Attributes, w.Tuning, w.Cast);
            List<string> Ids(string selector, string args = "{}", Dictionary<string, EventSubject> chosen = null) =>
                EventSelectors.Compile(selector, JObject.Parse(args), scope)(ctx, chosen ?? new Dictionary<string, EventSubject>())
                    .Where(x => x.Weight > 0).Select(x => x.Subject.Id).ToList();

            // venues: marks, tiers, history, closures; places by kind
            Assert.That(Ids("venue", "{ \"historic\": true }"), Is.EquivalentTo(new[] { "old-hall", "famous-hall" }));
            Assert.That(Ids("venue", "{ \"historic\": true, \"iconic\": false }"), Is.EqualTo(new[] { "old-hall" }));
            Assert.That(Ids("venue", "{ \"minTier\": 4 }"), Is.EqualTo(new[] { "famous-hall" }), "1500 seats is tier 4");
            EventWorld.Gig(s, "mixed-club", Day(50));
            s.Venues["mixed-club"] = new VenueRelation { TimesPlayed = 1 };
            ctx = new EventContext(w, s, ctx.Trigger);
            Assert.That(Ids("venue", "{ \"aboveBest\": 1 }"), Is.EquivalentTo(new[] { "big-hall", "old-hall" }), "a tier above the biggest played (tier 2)");
            Assert.That(Ids("venue", "{ \"played\": true }"), Is.EqualTo(new[] { "mixed-club" }));
            Assert.That(Ids("firstVenue"), Is.EqualTo(new[] { "mixed-club" }));
            s.VenueClosures.Add(new VenueClosure { VenueId = "mixed-club", From = Day(990), ReopensOn = Day(1100), Kind = ClosureKind.Temporary });
            ctx = new EventContext(w, s, ctx.Trigger);
            Assert.That(Ids("firstVenue"), Is.Empty, "closed for now");
            s.VenueClosures[0].ReopensOn = Day(1000);
            ctx = new EventContext(w, s, ctx.Trigger);
            Assert.That(Ids("firstVenue"), Is.EqualTo(new[] { "mixed-club" }), "reopened today");
            Assert.That(Ids("place", "{ \"kind\": [\"church\"] }"), Is.EqualTo(new[] { "test-church" }));

            // people: existing ones matching, or a new one of the role
            Assert.That(Ids("castBy", "{ \"role\": \"promoter\" }"), Is.EqualTo(new[] { "new:promoter" }));
            Assert.That(Ids("castBy", "{ \"role\": \"promoter\", \"allowNew\": false }"), Is.Empty);
            var p = EventWorld.Person(s, "promoter", curiosity: 0.9, warmth: 0.5);
            Assert.That(Ids("castBy", "{ \"role\": \"promoter\" }"), Is.EqualTo(new[] { p.Id.ToString() }));
            Assert.That(Ids("castBy", "{ \"role\": \"promoter\", \"curiosity\": [0, 0.5], \"allowNew\": false }"), Is.Empty);

            // scenes, publications
            s.Fans["punk"] = new SceneFans { Casual = 10 };
            Assert.That(Ids("scene", "{ \"withFans\": true }"), Is.EqualTo(new[] { "punk" }));
            Assert.That(Ids("scene", "{ \"withFans\": false }"), Is.EquivalentTo(new[] { "folk", "pop" }));
            Assert.That(Ids("triggerScene"), Is.EqualTo(new[] { "folk" }));
            s.Press["zine"] = new PublicationMemory { Champion = true };
            s.Press["mag"] = new PublicationMemory { Champion = false };
            Assert.That(Ids("championPublication"), Is.EqualTo(new[] { "zine" }));
            s.ClosedOutlets.Add(new ClosedOutlet { Kind = "publication", Id = "zine", On = Day(999) });
            Assert.That(Ids("championPublication"), Is.Empty, "a closed publication is never picked");

            // songs and recordings
            s.ReputationOf("quiet").Scenes["folk"] = new SceneSongMemory { Known = 30, Attachment = 0.6 };
            s.ReputationOf("hook").Scenes["pop"] = new SceneSongMemory { Known = 30, Attachment = 0.1 };
            Assert.That(Ids("lovedSong"), Is.EqualTo(new[] { "quiet" }));
            var quiet = EventWorld.Record(s, "quiet", Day(100), Day(120), popularity: 5);
            var hook = EventWorld.Record(s, "hook", Day(100), Day(120), popularity: 70);
            s.ReputationOf("hook").Scenes["pop"].Attachment = 0.6;
            Assert.That(Ids("overlookedSong"), Is.EqualTo(new[] { "quiet" }), "hook is loved too, but everybody knows it");
            Assert.That(Ids("leastKnownRecording"), Is.EqualTo(new[] { quiet.Id.ToString() }));
            Assert.That(Ids("oldRecording", "{ \"minYears\": 2 }"), Is.EquivalentTo(new[] { quiet.Id.ToString(), hook.Id.ToString() }));
            var unused = EventWorld.Record(s, "twisty", Day(200));
            Assert.That(Ids("unusedRecording"), Is.EqualTo(new[] { unused.Id.ToString() }));
            Assert.That(Ids("songMost", "{ \"attributes\": { \"intimacy\": 1, \"energy\": -1 }, \"top\": 1 }"), Is.EqualTo(new[] { "quiet" }), "the most intimate, least energetic");
            Assert.That(Ids("songMost", "{ \"attributes\": { \"complexity\": 1 }, \"top\": 1 }"), Is.EqualTo(new[] { "twisty" }));
            s.ReputationOf("loud").TimesPlayedLive = 5;
            s.ReputationOf("loud").BestReaction = 0.6;
            Assert.That(Ids("liveFavourite", "{ \"recorded\": false }"), Is.EqualTo(new[] { "loud" }), "loved live, never recorded");
            EventWorld.Gig(s, "punk-pub", Day(100), "loud");
            Assert.That(Ids("songUnplayedFor", "{ \"minYears\": 2 }"), Is.EqualTo(new[] { "loud" }));

            // a B-side that outdid its A-side
            var a = EventWorld.Record(s, "middle", Day(300), Day(320), listens: 100);
            var b = EventWorld.Record(s, "loud", Day(300), null, listens: 900);
            s.Releases.Single(r => r.ASide == a.Id).BSide = b.Id;
            b.ReleasedOn = Day(320);
            b.BSide = true;
            Assert.That(Ids("bSideRecording", "{ \"outdid\": true }"), Is.EqualTo(new[] { b.Id.ToString() }));

            // records
            var album = EventWorld.Album(s, Day(400), EventWorld.Record(s, "middle", Day(390)));
            Assert.That(Ids("album", "{ \"minYears\": 1 }"), Is.EqualTo(new[] { album.Id.ToString() }));
            Assert.That(Ids("album", "{ \"kind\": \"ep\" }"), Is.Empty);
        }
    }
}
