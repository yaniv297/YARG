using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S4 T55: every named condition has a true and a false case on a small hand-built state, and all / any / not compose
    /// (specs/S4-events.md "Conditions, subjects and boosters"). Career stage is never stored: the stage conditions read the state.
    /// </summary>
    public class EventConditionTests
    {
        /// <summary>A condition, its arguments, and two edits of a fresh band (day 1000): one makes it true, the other false. Each may return a trigger.</summary>
        public sealed class Case
        {
            public string Name;
            public string Args;
            public Func<CareerState, EventTrigger> True;
            public Func<CareerState, EventTrigger> False;
            public override string ToString() => Name;
        }

        private static EventTrigger None(Action a)
        {
            a();
            return null;
        }

        private static GameDate Day(int d) => new GameDate(d);

        public static IEnumerable<Case> Cases()
        {
            Case C(string name, string args, Func<CareerState, EventTrigger> t, Func<CareerState, EventTrigger> f) =>
                new Case { Name = name, Args = args, True = t, False = f };

            // ---- career stage ----
            yield return C("yearsActive", "{ \"min\": 2 }", s => None(() => s.Today = Day(800)), s => None(() => s.Today = Day(100)));
            yield return C("gigsPlayed", "{ \"min\": 2 }",
                s => None(() => { EventWorld.Gig(s, "punk-pub", Day(10)); EventWorld.Gig(s, "punk-pub", Day(20)); }),
                s => None(() => { EventWorld.Gig(s, "punk-pub", Day(10)); EventWorld.Gig(s, "punk-pub", Day(20)).CutShort = true; }));
            yield return C("releasedAtLeast", "{ \"kind\": \"single\" }",
                s => None(() => EventWorld.Record(s, "loud", Day(400), Day(420))),
                s => None(() => EventWorld.Record(s, "loud", Day(990), Day(1010))));
            yield return C("playedTierAtLeast", "{ \"tier\": 3 }",
                s => None(() => EventWorld.Gig(s, "big-hall", Day(500))), s => None(() => EventWorld.Gig(s, "mixed-club", Day(500))));
            yield return C("fansAtLeast", "{ \"count\": 100, \"scene\": \"punk\", \"where\": \"home\" }",
                s => None(() => s.Fans["punk"] = new SceneFans { Casual = 150 }),
                s => None(() => s.Fans["punk"] = new SceneFans { Casual = 50, ElsewhereCasual = 100 }));

            // ---- songs and records ----
            yield return C("songWith", "{ \"selector\": \"lovedSong\", \"args\": { \"minAttachment\": 0.4, \"minKnown\": 10 } }",
                s => None(() => s.ReputationOf("loud").Scenes["punk"] = new SceneSongMemory { Known = 20, Attachment = 0.6 }),
                s => None(() => s.ReputationOf("loud").Scenes["punk"] = new SceneSongMemory { Known = 20, Attachment = 0.1 }));
            yield return C("has", "{ \"selector\": \"venue\", \"args\": { \"historic\": true, \"iconic\": false } }",
                s => null,
                s => None(() => s.VenueClosures.Add(new VenueClosure { VenueId = "old-hall", From = Day(900), Kind = ClosureKind.Farewell })));
            yield return C("recordingAgeYears", "{ \"min\": 2 }",
                s => None(() => EventWorld.Record(s, "loud", Day(0), Day(20))), s => None(() => EventWorld.Record(s, "loud", Day(600), Day(700))));
            yield return C("unusedRecordingAgeYears", "{ \"min\": 1 }",
                s => None(() => EventWorld.Record(s, "quiet", Day(100))), s => None(() => EventWorld.Record(s, "quiet", Day(100), Day(120))));
            yield return C("bSideOutdidASide", "{}", s => None(() => Single(s, 100, 900)), s => None(() => Single(s, 900, 100)));
            yield return C("albumAgeYears", "{ \"min\": 1, \"max\": 3 }",
                s => None(() => EventWorld.Album(s, Day(250), EventWorld.Record(s, "loud", Day(200)))),
                s => None(() => EventWorld.Album(s, Day(900), EventWorld.Record(s, "loud", Day(850)))));
            yield return C("surpriseFavourite", "{}",
                s => None(() => { var r = EventWorld.Record(s, "loud", Day(200)); EventWorld.Album(s, Day(250), r).Album = new AlbumListening { SurpriseFavourite = r.Id }; }),
                s => None(() => EventWorld.Album(s, Day(250), EventWorld.Record(s, "loud", Day(200))).Album = new AlbumListening()));
            yield return C("reassessed", "{ \"direction\": \"up\" }",
                s => None(() => Reassessment(s, ReassessmentStory.Rose)), s => None(() => Reassessment(s, ReassessmentStory.Fell)));

            // ---- fans and identity ----
            yield return C("devotedAtLeast", "{ \"count\": 30 }",
                s => None(() => s.Fans["folk"] = new SceneFans { Devoted = 40 }),
                s => None(() => s.Fans["folk"] = new SceneFans { Devoted = 20, ElsewhereDevoted = 100 }));
            yield return C("lapsedFansIn", "{ \"scene\": \"folk\", \"min\": 5 }",
                s => None(() => s.Fans["folk"] = new SceneFans { Lapsed = 6 }), s => None(() => s.Fans["punk"] = new SceneFans { Lapsed = 6 }));
            yield return C("eraCount", "{ \"min\": 2 }",
                s => None(() => { s.Identity.Eras.Add(new Era { Id = 1 }); s.Identity.Eras.Add(new Era { Id = 2, RecognisedOn = Day(900) }); }),
                s => None(() => { s.Identity.Eras.Add(new Era { Id = 1 }); s.Identity.Eras.Add(new Era { Id = 2, RecognisedOn = Day(1100) }); }));
            yield return C("directionFarFromPublic", "{ \"min\": 2 }",
                s => None(() => { EventWorld.Gig(s, "punk-pub", Day(990), "loud", "loud"); s.Identity.Public = TestWorld.AttributeIds.ToDictionary(a => a, a => 0.0); }),
                s => None(() => { EventWorld.Gig(s, "punk-pub", Day(990), "middle"); s.Identity.Public = TestWorld.AttributeIds.ToDictionary(a => a, a => 5.0); }));
            yield return C("sungBackTimes", "{ \"min\": 3 }",
                s => None(() => s.ReputationOf("hook").TimesSungBack = 3), s => None(() => s.ReputationOf("hook").TimesSungBack = 2));

            // ---- the world ----
            yield return C("castMember", "{ \"role\": \"curator\", \"curiosity\": [0.6, 1.0] }",
                s => None(() => EventWorld.Person(s, "curator", curiosity: 0.8)),
                s => None(() => { EventWorld.Person(s, "curator", curiosity: 0.3); EventWorld.Person(s, "curator", curiosity: 0.9).AwayUntil = Day(2000); }));
            yield return C("thread", "{ \"family\": \"the-headliner\", \"minSteps\": 1 }",
                s => None(() => s.Threads.Add(new EventThread { Id = 1, Family = "the-headliner", State = ThreadState.Active, Steps = { "support-slot" } })),
                s => None(() => s.Threads.Add(new EventThread { Id = 1, Family = "the-headliner", State = ThreadState.Dormant, Steps = { "support-slot" } })));
            yield return C("publicationChampion", "{}",
                s => None(() => s.Press["zine"] = new PublicationMemory { Champion = true }),
                s => None(() => s.Press["zine"] = new PublicationMemory { Champion = true, SouredOn = Day(900) }));
            yield return C("stationPlaying", "{ \"scene\": \"punk\" }",
                s => None(() => s.Airplay.Add(new Airplay { SceneId = "punk", RecordingId = 1, AddedOn = Day(900) })),
                s => None(() => s.Airplay.Add(new Airplay { SceneId = "punk", RecordingId = 1, AddedOn = Day(900), DroppedOn = Day(950) })));
            yield return C("venueHistory", "{ \"venue\": \"first\", \"minTimes\": 2, \"minYearsSince\": 1 }",
                s => None(() => FirstVenue(s, lastPlayed: 300)), s => None(() => FirstVenue(s, lastPlayed: 900)));
            yield return C("rosterChanged", "{ \"to\": \"returning\" }",
                s => None(() => EventWorld.Roster(s, "david bowie", ArtistState.Returning, s.Today.Year)),
                s => None(() => EventWorld.Roster(s, "david bowie", ArtistState.Returning, s.Today.Year - 1)));

            // ---- the calendar ----
            yield return C("freeDaysWithin", "{ \"days\": 3, \"min\": 2 }",
                s => None(() => Book(s, 1)),
                s => None(() => { Book(s, 1); Book(s, 2); s.StudioSessions.Add(new StudioSession { First = Day(1003), Last = Day(1003) }); }));
            yield return C("bookingWithin", "{ \"days\": 2 }", s => None(() => Book(s, 2)), s => None(() => { Book(s, 5); Book(s, 1).Status = BookingStatus.Cancelled; }));
            yield return C("releaseWithin", "{ \"days\": 14 }",
                s => None(() => EventWorld.Record(s, "loud", Day(990), Day(1010))), s => None(() => EventWorld.Record(s, "loud", Day(990), Day(1020))));
            yield return C("noOpenOfferOf", "{ \"kind\": \"supportSlot\" }",
                s => None(() => s.Offers.Add(new Offer { Id = 1, Kind = "supportSlot", Status = OfferStatus.Expired })),
                s => None(() => s.Offers.Add(new Offer { Id = 1, Kind = "supportSlot", Status = OfferStatus.Open })));

            // ---- the trigger ----
            yield return C("trigger", "{ \"kind\": \"spark\" }",
                s => new EventTrigger { Kind = "spark", Size = "small" }, s => new EventTrigger { Kind = "radio" });
            yield return C("sparkSize", "{ \"min\": \"large\" }",
                s => new EventTrigger { Kind = "spark", Size = "huge" }, s => new EventTrigger { Kind = "spark", Size = "medium" });
            // world part 1: a good night that came from a support offer, against the same night booked by the band itself
            yield return C("triggerGig", "{ \"minReaction\": 0.2, \"offerKind\": \"supportSlot\" }",
                s => OfferGig(s, "supportSlot"), s => OfferGig(s, null));
            yield return C("chance", "{ \"p\": 0.5 }", s => None(() => s.Today = ChanceDay(s, true)), s => None(() => s.Today = ChanceDay(s, false)));
        }

        private static EventTrigger OfferGig(CareerState s, string offerKind)
        {
            var g = EventWorld.Gig(s, "punk-pub", Day(10));
            g.Reaction = 0.5;
            g.BookingId = s.TakeId();
            if (offerKind != null) s.Offers.Add(new Offer { Id = s.TakeId(), Kind = offerKind, Status = OfferStatus.Accepted, BookingId = g.BookingId });
            return new EventTrigger { Kind = "gig", GigId = g.Id };
        }

        /// <summary>The first day from day 1000 whose seeded chance roll (no archetype, no trigger) passes p = 0.5, or fails it.</summary>
        private static GameDate ChanceDay(CareerState s, bool pass)
        {
            for (int d = 1000; ; d++)
                if (Rng.For(s.Seed, "event", "chance", "", "day", 0, d).NextDouble() < 0.5 == pass) return Day(d);
        }

        private static void Single(CareerState s, long aListens, long bListens)
        {
            var a = EventWorld.Record(s, "loud", Day(100), Day(120), listens: aListens);
            var b = EventWorld.Record(s, "quiet", Day(100), null, listens: bListens);
            var rel = s.Releases.Single(r => r.ASide == a.Id);
            rel.BSide = b.Id;
            b.ReleasedOn = rel.Date;
            b.BSide = true;
        }

        private static void Reassessment(CareerState s, ReassessmentStory story)
        {
            var rel = EventWorld.Album(s, Day(10), EventWorld.Record(s, "loud", Day(5)));
            rel.Standing = new AlbumStanding { Reassessments = { new Reassessment { Years = 3, Date = Day(900), Story = story } } };
        }

        private static void FirstVenue(CareerState s, int lastPlayed)
        {
            EventWorld.Gig(s, "punk-pub", Day(50));
            EventWorld.Gig(s, "punk-pub", Day(lastPlayed));
            s.Venues["punk-pub"] = new VenueRelation { TimesPlayed = 2, LastPlayed = Day(lastPlayed) };
        }

        private static Booking Book(CareerState s, int inDays)
        {
            var b = new Booking { Id = s.TakeId(), VenueId = "punk-pub", Date = s.Today.AddDays(inDays), Status = BookingStatus.Booked };
            s.Bookings.Add(b);
            return b;
        }

        private static (World world, CareerState s) Fresh()
        {
            var c = EventWorld.Career();
            return (c.World, EventWorld.Band(c));
        }

        private static ConditionNode Compile(string name, string args, World world) =>
            EventConditions.Named(name, JObject.Parse(args), EventsLoader.ScopeFor(world.Scenes, world.Attributes, world.Tuning, world.Cast));

        [TestCaseSource(nameof(Cases))]
        public void EachConditionHasATrueAndAFalseCase(Case c)
        {
            var (world, t) = Fresh();
            var trigger = c.True(t);
            Assert.That(Compile(c.Name, c.Args, world).Evaluate(new EventContext(world, t, trigger)), Is.True, c.Name + " should be true");

            var (_, f) = Fresh();
            var fTrigger = c.False(f);
            Assert.That(Compile(c.Name, c.Args, world).Evaluate(new EventContext(world, f, fTrigger)), Is.False, c.Name + " should be false");
        }

        [Test]
        public void EveryRegisteredConditionHasACase()
        {
            var covered = Cases().Select(c => c.Name).ToHashSet();
            Assert.That(EventConditions.Names.Where(n => !covered.Contains(n)), Is.Empty, "conditions without a true/false test");
        }

        [Test]
        public void ConditionsOnlyRead()
        {
            foreach (var c in Cases())
            {
                var (world, s) = Fresh();
                var trigger = c.True(s);
                string before = s.ToJson();
                Compile(c.Name, c.Args, world).Evaluate(new EventContext(world, s, trigger));
                Assert.That(s.ToJson(), Is.EqualTo(before), c.Name + " changed the state");
            }
        }

        [Test]
        public void AllAnyAndNotCompose()
        {
            var (world, s) = Fresh();
            s.Today = Day(800); // yearsActive >= 2 is true
            EventWorld.Gig(s, "punk-pub", Day(10)); // gigsPlayed >= 2 is false
            var scope = EventsLoader.ScopeFor(world.Scenes, world.Attributes, world.Tuning, world.Cast);
            bool Eval(string json) => EventConditions.Compile(JObject.Parse(json), scope).Evaluate(new EventContext(world, s));
            const string T = "{ \"yearsActive\": { \"min\": 2 } }", F = "{ \"gigsPlayed\": { \"min\": 2 } }";

            Assert.That(Eval("{ \"all\": [" + T + ", " + T + "] }"), Is.True);
            Assert.That(Eval("{ \"all\": [" + T + ", " + F + "] }"), Is.False);
            Assert.That(Eval("{ \"any\": [" + F + ", " + T + "] }"), Is.True);
            Assert.That(Eval("{ \"any\": [" + F + ", " + F + "] }"), Is.False);
            Assert.That(Eval("{ \"not\": " + F + " }"), Is.True);
            Assert.That(Eval("{ \"not\": " + T + " }"), Is.False);
            Assert.That(Eval("{ \"all\": [ { \"not\": " + F + " }, { \"any\": [" + F + ", { \"not\": { \"not\": " + T + " } }] } ] }"), Is.True);
            Assert.That(Eval("{ \"not\": { \"all\": [ { \"not\": " + F + " }, { \"any\": [" + F + ", { \"not\": { \"not\": " + T + " } }] } ] } }"), Is.False);
            Assert.That(ConditionNode.Always.Evaluate(new EventContext(world, s)), Is.True, "no conditions = always");

            Assert.Throws<EventDataException>(() => EventConditions.Compile(JObject.Parse("{ \"all\": [] }"), scope), "an empty all is a mistake");
            Assert.Throws<EventDataException>(() => EventConditions.Compile(JObject.Parse("{ \"yearsActive\": { \"min\": 1 }, \"gigsPlayed\": { \"min\": 1 } }"), scope),
                "one key per node: two conditions need all");
        }

        [Test]
        public void CareerStageIsNeverStored()
        {
            // "Career stage is not a stored value": no field of the state is a stage; archetypes use the stage conditions.
            var names = typeof(CareerState).GetFields().Select(f => f.Name.ToLowerInvariant());
            Assert.That(names.Where(n => n.Contains("stage")), Is.Empty);
        }
    }
}
