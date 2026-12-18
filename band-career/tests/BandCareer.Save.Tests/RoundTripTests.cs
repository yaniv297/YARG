using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Save.Tests
{
    public class RoundTripTests : SaveTestBase
    {
        [Test]
        public void ARichCareerSavesAndLoadsUnchanged()
        {
            var rich = RichState();
            Assert.That(rich.Gigs, Is.Not.Empty);
            Assert.That(rich.Releases, Is.Not.Empty);
            Assert.That(rich.Recordings.Any(r => r.WeeklyListens.Count > 0), Is.True);
            Assert.That(rich.Reputation, Is.Not.Empty);

            string path;
            using (var save = Library().Create(rich))
            {
                path = save.Path;
                Assert.That(Json(save.State), Is.EqualTo(Json(rich)));
            }

            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(Json(rich)));
                Assert.That(again.Revision, Is.EqualTo(1));
                // Every inbox message is in the history too.
                Assert.That(again.Messages().Select(m => (int) m.MessageId), Is.EquivalentTo(rich.Inbox.Select(m => m.Id)));
            }
        }

        [Test]
        public void TheRecordsAdditionsSaveAndLoad()
        {
            // T52: studio days, usual takes, message links, moments, peak popularity and sung-back history live in the state JSON.
            var c = Career;
            var s = RichState();
            s = c.DrawUsualTakes(s, new[] { "twisty" }).State;
            var rec = s.Recordings.First();
            rec.Moments.Add(new RecordingMoment { Week = 2, Date = new GameDate(30), Kind = RecordingMomentKind.SungBack, GigId = 5 });
            var rep = s.ReputationOf("loud");
            rep.SungBackOn = new GameDate(40);
            rep.SungBackGig = 9;
            rep.TimesSungBack = 3;
            Assert.That(s.StudioSessions, Is.Not.Empty);
            Assert.That(s.UsualTakes.ContainsKey("twisty"), Is.True);
            Assert.That(s.Inbox.Any(m => m.RecordingId.HasValue), Is.True);
            Assert.That(rec.PeakPopularity, Is.GreaterThan(0));

            string path;
            using (var save = Library().Create(s)) path = save.Path;
            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(Json(s)));
                var back = again.State;
                Assert.That(back.StudioSessions.Select(x => (x.First, x.Last)), Is.EqualTo(s.StudioSessions.Select(x => (x.First, x.Last))));
                Assert.That(back.UsualTakes["twisty"].Percent, Is.EqualTo(s.UsualTakes["twisty"].Percent));
                Assert.That(back.Recordings.First().Moments.Last().Kind, Is.EqualTo(RecordingMomentKind.SungBack));
                Assert.That(back.Recordings.First().Moments.Count, Is.EqualTo(rec.Moments.Count));
                Assert.That(back.Reputation["loud"].TimesSungBack, Is.EqualTo(3));
                Assert.That(back.Reputation["loud"].SungBackGig, Is.EqualTo(9));
            }
        }

        [Test]
        public void TheLedgerAndCommitmentsSaveAndLoad()
        {
            // MONEY T127.
            var s = RichState();
            s.Ledger.Add(new LedgerEntry { Id = 900, Date = new GameDate(10), Kind = LedgerKinds.GigFee, Amount = 180, BookingId = 7 });
            s.Commitments.Add(new Commitment { Id = 901, Date = new GameDate(11), Kind = LedgerKinds.GigCosts, Amount = 90, BookingId = 8 });
            s.NextMoneyId = 902;
            // T128: the deal agreed at booking.
            s.Bookings.Add(new Booking { Id = 8, VenueId = "mixed-club", Date = new GameDate(400), Deal = new VenueDeal { Kind = DealKinds.Door, Share = 0.25, Ticket = 16, Costs = 2020 } });
            // The shorter set asked for at booking.
            s.Bookings.Add(new Booking { Id = 905, VenueId = "punk-pub", Date = new GameDate(410), SetMinutes = 20 });
            // T129: what a release has earned; one from an older save has nothing yet.
            s.Releases.Add(new Release { Id = 903, Title = "Earner", Income = new ReleaseIncome { Streaming = 40, Sales = 61, StreamingOwed = 0.4, SalesOwed = 3, Copies = 9.5, LastCopies = 0.5, Owners = 9 } });
            s.Releases.Add(new Release { Id = 904, Title = "Older save" });
            string path;
            using (var save = Library().Create(s)) path = save.Path;
            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(Json(s)));
                Assert.That(again.State.Releases.Single(r => r.Id == 903).Income.Total, Is.EqualTo(101));
                Assert.That(again.State.Releases.Single(r => r.Id == 904).Income, Is.Null);
                Assert.That(again.State.Commitments.Single().BookingId, Is.EqualTo(8));
                Assert.That(again.State.Bookings.Single(b => b.Id == 8).Deal.Costs, Is.EqualTo(2020));
                Assert.That(again.State.Bookings.Single(b => b.Id == 905).SetMinutes, Is.EqualTo(20));
                Assert.That(again.State.Bookings.Single(b => b.Id == 8).SetMinutes, Is.Null);
            }
        }

        [Test]
        public void TheFanTiersSaveAndLoad()
        {
            // FANS-devotion T87: three tiers, engaged and dormant, alienated, lost and overlapping era attachment.
            var s = RichState();
            s.Fans["folk"] = new SceneFans
            {
                Casual = 12, Established = 7, Devoted = 3, CasualDormant = 4, EstablishedDormant = 2, DevotedDormant = 1,
                ElsewhereCasual = 40, ElsewhereEstablished = 9, ElsewhereDevoted = 5, ElsewhereCasualDormant = 6,
                ElsewhereEstablishedDormant = 3, ElsewhereDevotedDormant = 2, Lapsed = 8, ElsewhereLapsed = 11, Lost = 20, ElsewhereLost = 33,
                EraAttachment = new System.Collections.Generic.Dictionary<int, int> { [1] = 30, [2] = 25 },
            };
            string path;
            using (var save = Library().Create(s)) path = save.Path;
            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(Json(s)));
                Assert.That(again.State.Fans["folk"].EraAttachment[2], Is.EqualTo(25));
                Assert.That(again.State.Fans["folk"].Everywhere, Is.EqualTo(s.Fans["folk"].Everywhere));
            }
        }

        [Test]
        public void TheAlbumAdditionsSaveAndLoad()
        {
            // S3 (T38/T42/T43/T47): album projects and listening, standing, press memory, identity (eras with when they were recognised),
            // lapsed fans and album messages' links ride in the state JSON.
            var s = RichState();
            var rec = s.Recordings.First();
            int albumId = s.Releases.Max(r => r.Id) + 1;
            s.Projects.Add(new AlbumProject
            {
                Id = 1, Title = "First Record", Format = ReleaseKind.Album, StartedOn = new GameDate(3), Recordings = { rec.Id }, Tracks = { rec.Id },
                AdvanceSingles = { rec.Id }, Status = ProjectStatus.Released, ReleaseDate = new GameDate(60), ReleaseId = albumId,
            });
            var listening = new AlbumListening { WeeklyListens = { 120, 340 }, TotalListens = 460, PeakListens = 340, PeakWeek = 2, FansWon = 7, SurpriseFavourite = rec.Id, SurpriseOn = new GameDate(74) };
            listening.Scenes["punk"] = new AlbumAudience { FansHeard = 40.5, PublicHeard = 200, Samplers = 90, Committed = 30, Core = 5, Pending = 12.25, LastListens = 340, LastNewCommitted = 3, LastNewSamplers = 8, CommittedEver = 41.5 };
            s.Releases.Add(new Release
            {
                Id = albumId, Kind = ReleaseKind.Album, Title = "First Record", Date = new GameDate(60), Tracks = { rec.Id }, Album = listening,
                Standing = new AlbumStanding
                {
                    Reception = 0.62, Retrospective = 0.7, Checkpoints = { 3 }, Baseline = 20.5,
                    Reassessments =
                    {
                        new Reassessment
                        {
                            Years = 3, Date = new GameDate(1200), Before = 0.62, After = 0.7, Caring = 0.1, Attachment = 0.3, Rediscovery = 0.2,
                            Reconsideration = 0.66, Development = 0.5, Story = ReassessmentStory.Rose, PublicationId = "the-crate",
                        },
                    },
                },
            });
            rec.In("punk").PendingFans = 6.5;
            s.Promotions.Add(new Promotion { Id = 99, RecordingId = 0, ReleaseId = albumId, Kind = PromotionKind.CampaignSmall, Start = new GameDate(60), Cost = 300 });
            s.Press["spit-and-sawdust"] = new PublicationMemory
            {
                Reviews = { new PressReview { ReleaseId = albumId, Date = new GameDate(60), Verdict = 0.88, Line = "Good fun from start to finish." } },
                Champion = true, ChampionSince = new GameDate(60), LastImpression = 0.88,
            };
            s.Press["sunday-ledger"] = new PublicationMemory { Passed = { albumId }, SouredOn = new GameDate(70) };
            s.Identity.Public["energy"] = 0.7;
            s.Identity.Eras.Add(new Era
            {
                Id = 99, Start = new GameDate(60), Releases = { albumId }, Departures = { rec.Id + 1000 }, Name = "the loud years", Renamed = true,
                RecognisedOn = new GameDate(400),
            });
            // T47: album news links its record (and a track when it's about one).
            s.Inbox.Add(new Message { Id = 5000, Date = new GameDate(74), Kind = "album", Title = "Song is the one", Body = "b", ReleaseId = albumId, RecordingId = rec.Id });
            s.Identity.Pending.Clear();
            s.Identity.Pending.Add(albumId + 1000);
            s.FansIn("punk").Lapsed = 14;
            s.FansIn("punk").ElsewhereLapsed = 3;

            string path;
            using (var save = Library().Create(s)) path = save.Path;
            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(Json(s)));
                var back = again.State;
                var album = back.Releases.Single(r => r.Id == albumId);
                Assert.That(album.Album.Scenes["punk"].Pending, Is.EqualTo(12.25));
                Assert.That(album.Album.SurpriseFavourite, Is.EqualTo(rec.Id));
                Assert.That(album.Standing.Reception, Is.EqualTo(0.62));
                Assert.That(album.Standing.Baseline, Is.EqualTo(20.5));
                Assert.That(album.Standing.Reassessments.Single().Story, Is.EqualTo(ReassessmentStory.Rose));
                Assert.That(album.Standing.Reassessments.Single().PublicationId, Is.EqualTo("the-crate"));
                Assert.That(album.Album.Scenes["punk"].CommittedEver, Is.EqualTo(41.5));
                Assert.That(back.Projects.Single().ReleaseId, Is.EqualTo(albumId));
                Assert.That(back.Recordings.First().In("punk").PendingFans, Is.EqualTo(6.5));
                Assert.That(back.Promotions.Single(p => p.Id == 99).ReleaseId, Is.EqualTo(albumId));
                Assert.That(back.Press["spit-and-sawdust"].Champion, Is.True);
                Assert.That(back.Press["spit-and-sawdust"].Reviews.Single().Line, Is.EqualTo("Good fun from start to finish."));
                Assert.That(back.Press["sunday-ledger"].Passed, Is.EqualTo(new[] { albumId }));
                Assert.That(back.Identity.Eras.Single(e => e.Id == 99).Name, Is.EqualTo("the loud years"));
                Assert.That(back.Identity.Eras.Single(e => e.Id == 99).RecognisedOn, Is.EqualTo(new GameDate(400)));
                Assert.That(back.Inbox.Single(m => m.Id == 5000).ReleaseId, Is.EqualTo(albumId));
                Assert.That(back.Inbox.Single(m => m.Id == 5000).RecordingId, Is.EqualTo(rec.Id));
                Assert.That(back.Identity.Eras.Single(e => e.Id == 99).Departures, Is.EqualTo(new[] { rec.Id + 1000 }));
                Assert.That(back.Identity.Pending, Is.EqualTo(new[] { albumId + 1000 }));
                Assert.That(back.Identity.Public["energy"], Is.EqualTo(0.7));
                Assert.That(back.Fans["punk"].Lapsed, Is.EqualTo(14));
                Assert.That(back.Fans["punk"].ElsewhereLapsed, Is.EqualTo(3));
            }

            // A save from before S3 (no press, no identity) loads with empty ones.
            var old = StateJson.Read(Band().ToJson().Replace("\"Press\":{}", "\"Press\":null").Replace("\"Identity\":{\"Public\":{},\"Eras\":[],\"Pending\":[]}", "\"Identity\":null"));
            Assert.That(old.Press, Is.Not.Null);
            Assert.That(old.Identity, Is.Not.Null);
            Assert.That(old.Identity.Eras, Is.Not.Null);
            Assert.That(old.Identity.Pending, Is.Not.Null);
            var nullEra = StateJson.Read(Band().ToJson().Replace("\"Eras\":[],\"Pending\":[]", "\"Eras\":[{\"Id\":1,\"Releases\":null,\"Departures\":null}],\"Pending\":null"));
            Assert.That(nullEra.Identity.Pending, Is.Not.Null);
            Assert.That(nullEra.Identity.Eras[0].Departures, Is.Not.Null);
        }

        [Test]
        public void TheEventsAdditionsSaveAndLoad()
        {
            // S4 (T54): the event log, offers, cast, threads, roster, held sparks, closures and the message/booking links ride in the state JSON.
            var s = RichState();
            var crowd = new CrowdSpec { Scenes = { ["punk"] = 0.7, ["folk"] = 0.3 }, Size = 300, FanShare = 0.4, DevotedOnly = true };
            var luck = new EventCircumstances { PersonId = 7001, ArtistKey = "pavement", VenueId = "punk-pub", PlaceId = "test-shop", Crowd = crowd, LuckSeed = 18446744073709551000UL };
            s.EventLog.Add(new EventRecord
            {
                Id = 6001, Archetype = "support-slot", Variant = "plain", Date = new GameDate(80), Format = EventFormat.Opportunity,
                Subjects = { ["venue"] = new EventSubject(SubjectKind.Venue, "big-hall"), ["headliner"] = new EventSubject(SubjectKind.Artist, "pavement") },
                ThreadId = 6100, OfferId = 6200, Answer = "yes", AnsweredOn = new GameDate(82), MessageId = 5001, Digest = true, Circumstances = luck,
                Line = "They want you on first.", History = { "venue" },
            });
            var special = new SpecialGig
            {
                Kind = "supportSlot", PlaceId = "test-shop", Crowd = crowd, SetMinutes = 30, Fee = 150, Costs = 40,
                Request = new SetlistRequest { Kind = "album", SongKeys = { "loud", "quiet" }, ReleaseId = 3 }, Brief = "covers", BriefReleaseId = 3, BriefEraId = 4, OfferId = 6200,
            };
            s.Offers.Add(new Offer
            {
                Id = 6200, EventId = 6001, Archetype = "support-slot", Kind = "supportSlot", PersonId = 7001, ArtistKey = "pavement", Opens = new GameDate(80),
                Closes = new GameDate(90), GigDate = new GameDate(95), Special = special, Idea = new ReleaseIdea { Kind = "liveRecord", RecordingId = 2, ReleaseId = 3 },
                Conflicts = { "booking:12" }, Status = OfferStatus.Accepted, AnsweredOn = new GameDate(82), BookingId = 6300, NoticeDays = 13, Circumstances = luck,
            });
            s.Bookings.Add(new Booking { Id = 6300, VenueId = "big-hall", Date = new GameDate(95), Special = special, Turnout = 0.85 });
            // T56: an event's factor on a release's first week, and a review it pushed back.
            s.Releases.First().FirstWeekReach = 1.4;
            s.NextEventId = CareerState.FirstEventId + 50;
            s.Press["the-crate"] = new PublicationMemory { Delayed = { new DelayedReview { ReleaseId = 3, Until = new GameDate(130), EventId = 6001 } } };
            s.Cast.Add(new CastMember
            {
                Id = 7001, Role = "promoter", Name = "Dana Hollis", Personality = new Personality { Curiosity = 0.8, Risk = 0.3, Influence = 0.5, Loyalty = 0.6, WorkingStyle = 0.2 },
                Step = 1, Career = { new CareerStepRecord { Date = new GameDate(200), Step = 1, Left = false, LinkedId = "big-hall" } }, LinkedKind = "venue", LinkedId = "big-hall",
                Scene = "punk", Size = 3, MetOn = new GameDate(80), StepDay = 200, AwayUntil = new GameDate(300), Events = { 6001 }, Warmth = 0.4, LetDowns = 1,
            });
            s.Threads.Add(new EventThread
            {
                Id = 6100, Family = "the-headliner", People = { 7001 }, Subjects = { new EventSubject(SubjectKind.Artist, "pavement") }, State = ThreadState.Dormant,
                Steps = { "support-slot" }, Events = { 6001 }, StartedOn = new GameDate(80), LastActivity = new GameDate(82),
            });
            s.Roster["pavement"] = new RosterArtist
            {
                Key = "pavement", Name = "Pavement", State = ArtistState.Returning, ChangedYear = 3,
                History = { new ArtistStateChange { Year = 1, State = ArtistState.Inactive }, new ArtistStateChange { Year = 3, State = ArtistState.Returning } },
            };
            s.HeldSparks.Add(new HeldSpark { RecordingId = 2, SceneId = "punk", Size = 0.9, Date = new GameDate(85), OfferId = 6200, EventId = 6001 });
            s.VenueClosures.Add(new VenueClosure { VenueId = "punk-pub", From = new GameDate(100), ReopensOn = new GameDate(160), Kind = ClosureKind.Temporary, Reason = "flood", EventId = 6001 });
            s.ClosedOutlets.Add(new ClosedOutlet { Kind = "publication", Id = "the-crate", On = new GameDate(120), EventId = 6001 });
            s.Inbox.Add(new Message { Id = 5001, Date = new GameDate(80), Kind = "event", Title = "A support slot", Body = "b", EventId = 6001, PersonId = 7001, VenueId = "big-hall" });

            string path;
            using (var save = Library().Create(s)) path = save.Path;
            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(Json(s)));
                var back = again.State;
                Assert.That(back.EventLog.Single().Subjects["headliner"].Id, Is.EqualTo("pavement"));
                Assert.That(back.EventLog.Single().Circumstances.LuckSeed, Is.EqualTo(18446744073709551000UL));
                Assert.That(back.Offers.Single().Special.Request.SongKeys, Is.EqualTo(new[] { "loud", "quiet" }));
                Assert.That(back.Offers.Single().Status, Is.EqualTo(OfferStatus.Accepted));
                Assert.That(back.Bookings.Single(b => b.Id == 6300).Special.Fee, Is.EqualTo(150));
                Assert.That(back.Cast.Single().Personality.Loyalty, Is.EqualTo(0.6));
                Assert.That(back.Threads.Single().State, Is.EqualTo(ThreadState.Dormant));
                Assert.That(back.Roster["pavement"].History.Count, Is.EqualTo(2));
                Assert.That(back.VenueClosures.Single().ReopensOn, Is.EqualTo(new GameDate(160)));
                Assert.That(back.Inbox.Single(m => m.Id == 5001).PersonId, Is.EqualTo(7001));
                Assert.That(back.Inbox.Single(m => m.Id == 5001).VenueId, Is.EqualTo("big-hall"));
                Assert.That(back.EventLog.Single().History, Is.EqualTo(new[] { "venue" }));
                Assert.That(back.EventLog.Single().Line, Is.EqualTo("They want you on first."));
                Assert.That(back.Bookings.Single(b => b.Id == 6300).Turnout, Is.EqualTo(0.85));
                Assert.That(back.Releases.First().FirstWeekReach, Is.EqualTo(1.4));
                Assert.That(back.Press["the-crate"].Delayed.Single().Until, Is.EqualTo(new GameDate(130)));
                Assert.That(back.NextEventId, Is.EqualTo(CareerState.FirstEventId + 50));
            }
        }

        [Test]
        public void ASaveFromBeforeTheEventsLoadsWithThemEmpty()
        {
            var fields = new[] { "EventLog", "Offers", "Cast", "Threads", "Roster", "HeldSparks", "VenueClosures", "ClosedOutlets", "NextEventId" };
            var doc = Newtonsoft.Json.Linq.JObject.Parse(Band().ToJson());
            foreach (var f in fields) doc.Remove(f);
            var json = doc.ToString(Newtonsoft.Json.Formatting.None);
            foreach (var f in fields) Assert.That(json, Does.Not.Contain("\"" + f + "\""));

            var s = StateJson.Read(json);
            Assert.That(s.NextEventId, Is.EqualTo(CareerState.FirstEventId), "an old save starts the events' own ids");
            Assert.That(s.EventLog, Is.Empty);
            Assert.That(s.Offers, Is.Empty);
            Assert.That(s.Cast, Is.Empty);
            Assert.That(s.Threads, Is.Empty);
            Assert.That(s.Roster, Is.Empty);
            Assert.That(s.HeldSparks, Is.Empty);
            Assert.That(s.VenueClosures, Is.Empty);
            Assert.That(s.ClosedOutlets, Is.Empty);

            // Nulls (and null lists inside the new records) come back as empty ones.
            var nulls = Newtonsoft.Json.Linq.JObject.Parse(Band().ToJson());
            foreach (var f in fields.Where(f => f != "NextEventId")) nulls[f] = null;
            nulls["EventLog"] = Newtonsoft.Json.Linq.JArray.Parse("[{\"Id\":1,\"Subjects\":null,\"Circumstances\":null,\"History\":null}]");
            nulls["Press"] = Newtonsoft.Json.Linq.JObject.Parse("{\"zine\":{\"Delayed\":null}}");
            nulls["Offers"] = Newtonsoft.Json.Linq.JArray.Parse("[{\"Id\":2,\"Conflicts\":null,\"Circumstances\":null}]");
            nulls["Cast"] = Newtonsoft.Json.Linq.JArray.Parse("[{\"Id\":3,\"Personality\":null,\"Career\":null,\"Events\":null}]");
            nulls["Threads"] = Newtonsoft.Json.Linq.JArray.Parse("[{\"Id\":4,\"People\":null,\"Subjects\":null,\"Steps\":null,\"Events\":null}]");
            nulls["Roster"] = Newtonsoft.Json.Linq.JObject.Parse("{\"x\":{\"Key\":\"x\",\"History\":null}}");
            var n = StateJson.Read(nulls.ToString(Newtonsoft.Json.Formatting.None));
            Assert.That(n.HeldSparks, Is.Not.Null);
            Assert.That(n.VenueClosures, Is.Not.Null);
            Assert.That(n.ClosedOutlets, Is.Not.Null);
            Assert.That(n.EventLog[0].Subjects, Is.Not.Null);
            Assert.That(n.EventLog[0].Circumstances, Is.Not.Null);
            Assert.That(n.EventLog[0].History, Is.Not.Null);
            Assert.That(n.Press["zine"].Delayed, Is.Not.Null);
            Assert.That(n.Offers[0].Conflicts, Is.Not.Null);
            Assert.That(n.Offers[0].Circumstances, Is.Not.Null);
            Assert.That(n.Cast[0].Personality, Is.Not.Null);
            Assert.That(n.Cast[0].Career, Is.Not.Null);
            Assert.That(n.Cast[0].Events, Is.Not.Null);
            Assert.That(n.Threads[0].People, Is.Not.Null);
            Assert.That(n.Threads[0].Subjects, Is.Not.Null);
            Assert.That(n.Threads[0].Steps, Is.Not.Null);
            Assert.That(n.Threads[0].Events, Is.Not.Null);
            Assert.That(n.Roster["x"].History, Is.Not.Null);
        }

        [Test]
        public void AnOldSaveWithoutTheRecordsAdditionsLoads()
        {
            var json = Band().ToJson().Replace(",\"StudioSessions\":[]", "").Replace(",\"UsualTakes\":{}", "");
            Assert.That(json, Does.Not.Contain("StudioSessions"));
            var s = StateJson.Read(json);
            Assert.That(s.StudioSessions, Is.Empty);
            Assert.That(s.UsualTakes, Is.Empty);
            var nulls = StateJson.Read(Band().ToJson().Replace("\"StudioSessions\":[]", "\"StudioSessions\":null"));
            Assert.That(nulls.StudioSessions, Is.Not.Null);
        }

        [Test]
        public void EveryCommandIsSavedAsItHappens()
        {
            var lib = Library();
            string path;
            CareerState inMemory;
            using (var save = lib.Create(Band()))
            {
                path = save.Path;
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud", "hook", "twisty"));
                Play(save, gigId, "loud", 0.97);
                Play(save, gigId, "hook", 0.91);
                Play(save, gigId, "twisty", 1.0, fc: true);
                var r = save.ResolveGig(Career, gigId);
                Assert.That(r.Status, Is.EqualTo(GigStatus.Resolved));
                save.Run("continue", s => Career.Continue(s));
                inMemory = save.State;
                Assert.That(save.Revision, Is.GreaterThan(3));
            }

            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(Json(inMemory)));
                Assert.That(again.Recovered, Is.Empty);
                Assert.That(again.State.Gigs.Count, Is.EqualTo(1));
                // The history mirrors the state: the gig, its slots' outcomes, its messages.
                var gigRow = again.Gigs().Single();
                Assert.That(gigRow.GigRecordId, Is.EqualTo(again.State.Gigs[0].Id));
                Assert.That(again.Slots(gigRow.Id).Select(s => s.Outcome), Is.All.EqualTo("Performed"));
                Assert.That(again.Messages().Count(m => m.Kind == "gig" && m.GigRecordId == gigRow.GigRecordId), Is.EqualTo(1));
                var report = again.LoadGigResult(gigRow.Id);
                Assert.That(report, Is.Not.Null);
                Assert.That(report.Record.Id, Is.EqualTo(gigRow.GigRecordId));
                Assert.That(report.Slots.Count, Is.EqualTo(3));
            }
        }

        [Test]
        public void TheTablesAreVersioned()
        {
            using (var save = Library().Create(Band()))
            {
                Assert.That(save.Path, Does.EndWith(BandLibrary.Extension));
            }

            var path = Library().List().Single().Path;
            using (var db = new SqliteNetSaveDb(path))
            {
                Assert.That(SaveSchema.VersionOf(db), Is.EqualTo(SaveSchema.Version));
                var row = db.Query<StateRow>("SELECT * FROM State").Single();
                Assert.That(row.Version, Is.EqualTo(CareerState.CurrentVersion));
                Assert.That(row.BandName, Is.EqualTo("Test Band"));
            }
        }
    }
}
