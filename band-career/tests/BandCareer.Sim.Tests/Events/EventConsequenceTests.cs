using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using static BandCareer.Sim.Tests.EventWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S4 T56: each named consequence and what it changes (specs/S4-events.md "Consequences", "Venue closures"), through the engine's
    /// own Fire on small hand-built states, plus the guard that no consequence ever removes anything or touches fans.
    /// </summary>
    public class EventConsequenceTests
    {
        private static GameDate Day(int d) => new GameDate(d);

        private static Dictionary<string, EventSubject> Subjects(params (string slot, EventSubject s)[] list) => list.ToDictionary(x => x.slot, x => x.s);

        private static Career One(JObject archetype) => Career(EventsJson(archetype));

        // ---- words ----

        [Test]
        public void PostPutsTheEventsWordsInTheInboxLinkedToItsSubjects()
        {
            var c = One(Arch("a", "[ { \"post\": {} } ]", "[" + VenueSlot + "," + RecordingSlot + "]",
                a => a["variants"] = JArray.Parse("[ { \"id\": \"v\", \"lines\": [ \"They played {recording} at {venue}.\" ] } ]")));
            var s = Band(c);
            var rec = Record(s, "loud", Day(100), Day(120));
            int before = s.Inbox.Count;
            var fx = Fire(c, s, "a", Subjects(("venue", S(SubjectKind.Venue, "punk-pub")), ("recording", S(SubjectKind.Recording, rec.Id))));
            var m = s.Inbox.Last();
            Assert.That(s.Inbox.Count, Is.EqualTo(before + 1));
            Assert.That(m.Kind, Is.EqualTo("event"));
            Assert.That(m.Body, Is.EqualTo("They played Loud at " + c.World.City.Venue("punk-pub").Name + "."));
            Assert.That(m.EventId, Is.EqualTo(fx.Event.Id));
            Assert.That(m.VenueId, Is.EqualTo("punk-pub"));
            Assert.That(m.RecordingId, Is.EqualTo(rec.Id));
            Assert.That(fx.Event.MessageId, Is.EqualTo(m.Id));
            Assert.That(s.EventLog.Single().Line, Is.EqualTo(m.Body));
        }

        [Test]
        public void DigestItemsWaitForMondayAndTheDigestIsOnlySentWithItems()
        {
            var c = One(Arch("a", "[ { \"digest\": {} } ]"));
            var s = Band(c);
            int before = s.Inbox.Count;
            EventEngine.Monday(c, s, new List<ListeningEvent>());
            Assert.That(s.Inbox.Count, Is.EqualTo(before), "no items, no digest");

            var fx = Fire(c, s, "a");
            Assert.That(fx.Event.Digest, Is.True);
            Assert.That(s.Inbox.Count, Is.EqualTo(before), "a digest item posts nothing by itself");
            Fire(c, s, "a");
            EventEngine.Monday(c, s, new List<ListeningEvent>());
            var digest = s.Inbox.Single(m => m.Kind == "digest");
            Assert.That(digest.Title, Is.EqualTo("Around the scene"));
            Assert.That(s.EventLog.All(e => e.MessageId == digest.Id), Is.True, "both items went out in it");
            EventEngine.Monday(c, s, new List<ListeningEvent>());
            Assert.That(s.Inbox.Count(m => m.Kind == "digest"), Is.EqualTo(1), "sent once");
        }

        [Test]
        public void HistoryAddsTheEventToASubjectsHistory()
        {
            var c = One(Arch("a", "[ { \"history\": { \"on\": \"venue\" } } ]", "[" + VenueSlot + "]"));
            var s = Band(c);
            var fx = Fire(c, s, "a", Subjects(("venue", S(SubjectKind.Venue, "punk-pub"))));
            Assert.That(fx.Event.History, Is.EqualTo(new[] { "venue" }));
            Assert.Throws<EventDataException>(() => One(Arch("b", "[ { \"history\": { \"on\": \"song\" } } ]")), "a slot the archetype doesn't pick");
        }

        // ---- offers ----

        private static JObject SupportSlot(string extra = "") => Arch("support", "[ { \"offer\": {} }" + extra + " ]",
            "[" + VenueSlot + ", { \"slot\": \"headliner\", \"selector\": \"artistAny\", \"args\": { \"role\": \"headline\" } } ]", a =>
            {
                a["format"] = "opportunity";
                a["offer"] = JObject.Parse("{ \"kind\": \"supportSlot\", \"venue\": \"venue\", \"headliner\": \"headliner\", \"request\": { \"kind\": \"firstSetlist\" } }");
            });

        private static Dictionary<string, EventSubject> SupportSubjects() =>
            Subjects(("venue", S(SubjectKind.Venue, "big-hall")), ("headliner", S(SubjectKind.Artist, "friendly band")));

        [Test]
        public void OfferOpensWithItsWindowDateRequestAndMessage()
        {
            var c = One(SupportSlot());
            var s = Band(c);
            Gig(s, "punk-pub", Day(10), "loud", "quiet");
            var fx = Fire(c, s, "support", SupportSubjects());
            var o = s.Offers.Single();
            var w = c.Tuning.Events.Windows["supportSlot"];
            Assert.That(o.IsOpen, Is.True);
            Assert.That(o.Kind, Is.EqualTo("supportSlot"));
            Assert.That(o.ArtistKey, Is.EqualTo("friendly band"));
            Assert.That(o.GigDate.Value.Day - s.Today.Day, Is.InRange(w[0], w[1]));
            Assert.That(o.Closes, Is.EqualTo(o.GigDate.Value.AddDays(-1)), "answer by the day before");
            Assert.That(o.Special.Request.SongKeys, Is.EqualTo(new[] { "loud", "quiet" }), "the first setlist ever played");
            Assert.That(o.Conflicts, Is.Empty);
            Assert.That(o.Circumstances.LuckSeed, Is.EqualTo(fx.Event.Circumstances.LuckSeed));
            Assert.That(o.Circumstances.VenueId, Is.EqualTo("big-hall"));
            Assert.That(fx.Event.OfferId, Is.EqualTo(o.Id));
            Assert.That(s.Inbox.Last().Kind, Is.EqualTo("offer"));

            // With every day in the window taken, the gig keeps its date and the clash is listed.
            var t = Band(c);
            for (int d = 1; d <= w[1]; d++) t.Bookings.Add(new Booking { Id = t.TakeId(), VenueId = "punk-pub", Date = t.Today.AddDays(d), Status = BookingStatus.Booked });
            Fire(c, t, "support", SupportSubjects());
            Assert.That(t.Offers.Single().Conflicts.Single(), Does.Contain("a gig at"));
        }

        [Test]
        public void AcceptingASpecialGigBooksItAndAClashIsRefusedInPlainWords()
        {
            var c = One(SupportSlot());
            var s = Band(c);
            Fire(c, s, "support", SupportSubjects());
            var o = s.Offers.Single();
            var clash = s.Clone();
            clash.Bookings.Add(new Booking { Id = clash.TakeId(), VenueId = "punk-pub", Date = o.GigDate.Value, Status = BookingStatus.Booked });
            var refused = c.AnswerOffer(clash, o.Id, Career.Accept);
            Assert.That(refused.Value.Done, Is.False);
            Assert.That(refused.Value.Refusal, Does.Contain(o.GigDate.Value.Spoken(clash.Today)));
            Assert.That(refused.State.Offers.Single().IsOpen, Is.True);

            var ok = c.AnswerOffer(s, o.Id, Career.Accept);
            var b = ok.State.Bookings.Single(x => x.Id == ok.Value.BookingId);
            Assert.That(b.VenueId, Is.EqualTo("big-hall"));
            Assert.That(b.Date, Is.EqualTo(o.GigDate.Value));
            Assert.That(b.Special.Kind, Is.EqualTo("supportSlot"));
            Assert.That(ok.State.Offers.Single().Status, Is.EqualTo(OfferStatus.Accepted));
            Assert.That(ok.State.EventLog.Single().Answer, Is.EqualTo("accepted"));
        }

        [Test]
        public void ALocalBandsInvitationBooksAnOrdinaryGigWithThemOnTheBillAndCancellingIsALetDown()
        {
            var c = One(Arch("invite", "[ { \"offer\": {} } ]", "[" + VenueSlot + ", " + PersonSlot + " ]", a =>
            {
                a["format"] = "opportunity";
                a["offer"] = JObject.Parse("{ \"kind\": \"localSupport\", \"gig\": \"normal\", \"venue\": \"venue\", \"person\": \"person\" }");
            }));
            var s = Band(c);
            var host = Person(s, "promoter");
            host.Role = "fellowBand";
            host.Name = "The Test Locals";
            Fire(c, s, "invite", Subjects(("venue", S(SubjectKind.Venue, "punk-pub")), ("person", S(SubjectKind.Person, host.Id))));
            var o = s.Offers.Single();
            Assert.That(o.Special, Is.Null, "a normal gig offer has no special spec");
            Assert.That(o.PersonId, Is.EqualTo(host.Id));

            var ok = c.AnswerOffer(s, o.Id, Career.Accept);
            var b = ok.State.Bookings.Single(x => x.Id == ok.Value.BookingId);
            Assert.That(b.Special, Is.Null);
            Assert.That(b.Deal, Is.Not.Null, "an ordinary gig carries the venue's usual deal");
            Assert.That(c.AlsoOn(ok.State, b.VenueId, b.Date, Billing.Support), Does.Contain("The Test Locals"));

            var cancelled = c.CancelBooking(ok.State, b.Id).State;
            Assert.That(cancelled.Offers.Single().Status, Is.EqualTo(OfferStatus.Cancelled));
            var p = cancelled.Cast.Single(x => x.Id == host.Id);
            Assert.That(p.LetDowns, Is.EqualTo(1));
            Assert.That(p.Warmth, Is.LessThan(0));
        }

        [Test]
        public void DecliningChangesNothingButTheLog()
        {
            var c = One(SupportSlot());
            var s = Band(c);
            Fire(c, s, "support", SupportSubjects());
            var before = s.Clone();
            var d = c.AnswerOffer(s, s.Offers.Single().Id, Career.Decline).State;
            Assert.That(d.Offers.Single().Status, Is.EqualTo(OfferStatus.Declined));
            Assert.That(d.EventLog.Single().Answer, Is.EqualTo("declined"));
            d.Offers.Single().Status = OfferStatus.Open;
            d.Offers.Single().AnsweredOn = null;
            d.EventLog.Single().Answer = null;
            d.EventLog.Single().AnsweredOn = null;
            Assert.That(d.ToJson(), Is.EqualTo(before.ToJson()));
        }

        [Test]
        public void ReleaseIdeaOpensAnActionForThePlayer()
        {
            var c = One(Arch("idea", "[ { \"releaseIdea\": { \"idea\": \"promoteBSide\" } } ]", "[" + RecordingSlot + "]"));
            var s = Band(c);
            var rec = Record(s, "loud", Day(100), Day(120));
            Fire(c, s, "idea", Subjects(("recording", S(SubjectKind.Recording, rec.Id))));
            var o = s.Offers.Single();
            Assert.That(o.Kind, Is.EqualTo("releaseIdea"));
            Assert.That(o.Idea.Kind, Is.EqualTo("promoteBSide"));
            Assert.That(o.Idea.RecordingId, Is.EqualTo(rec.Id));
            Assert.That(EventOffers.OpenCount(s), Is.EqualTo(0), "the player's own action, not an offer waiting on an answer");
        }

        // ---- sparks ----

        private static JObject HoldArchetype() => Arch("edit", "[ { \"holdSpark\": {} } ]", "[ { \"slot\": \"recording\", \"selector\": \"triggerRecording\" } ]", a =>
        {
            a["source"] = "simulation";
            a["format"] = "decision";
            a["tone"] = "neutral";
            a["conditions"] = JObject.Parse("{ \"trigger\": { \"kind\": \"spark\" } }");
            a["options"] = JArray.Parse("[ { \"id\": \"yes\", \"label\": \"Yes\", \"consequences\": [ { \"deliverSpark\": {} } ] }, { \"id\": \"no\", \"label\": \"No\", \"consequences\": [ { \"dropSpark\": {} } ] } ]");
        });

        [Test]
        public void AHeldSparkAddsNothingUntilAcceptedThenTheSameContactsAndNothingWhenDeclined()
        {
            var c = One(HoldArchetype());
            var s = Band(c);
            var rec = Record(s, "loud", Day(100), Day(120));
            var trigger = new EventTrigger { Kind = "spark", RecordingId = rec.Id, SceneId = "punk", Size = "large", Contacts = 4321.5 };
            var fx = Fire(c, s, "edit", Subjects(("recording", S(SubjectKind.Recording, rec.Id))), trigger);
            Assert.That(fx.HoldSpark, Is.True);
            var held = s.HeldSparks.Single();
            Assert.That(held.Size, Is.EqualTo(4321.5));
            Assert.That(held.OfferId, Is.EqualTo(s.Offers.Single().Id), "a decision opens its own offer");
            Assert.That(rec.In("punk").Pending, Is.EqualTo(0));

            var yes = c.AnswerOffer(s, held.OfferId.Value, "yes").State;
            Assert.That(yes.Recordings.Single(r => r.Id == rec.Id).In("punk").Pending, Is.EqualTo(4321.5), "the spark's own contacts, counted next Monday");
            Assert.That(yes.HeldSparks, Is.Empty);

            var no = c.AnswerOffer(s, held.OfferId.Value, "no").State;
            Assert.That(no.Recordings.Single(r => r.Id == rec.Id).In("punk").Pending, Is.EqualTo(0));
            Assert.That(no.HeldSparks, Is.Empty);

            Assert.Throws<EventDataException>(() => One(Arch("x", "[ { \"holdSpark\": {} } ]")), "only a decision told with a spark can hold one");
        }

        // ---- money ----

        [Test]
        public void CostAndFeeMoveMoneyByAnAmountDrawnOnceFromTheEventsLuck()
        {
            var c = Career(EventsJson(Arch("bill", "[ { \"cost\": { \"min\": 100, \"max\": 300 } } ]"), Arch("paid", "[ { \"fee\": { \"amount\": 75 } } ]"),
                SupportSlot(", { \"fee\": { \"amount\": 120 } }")));
            var s = Band(c);
            int funds = s.Funds;
            var copy = s.Clone();
            Fire(c, s, "bill");
            Assert.That(funds - s.Funds, Is.InRange(100, 300));
            Fire(c, copy, "bill");
            Assert.That(copy.Funds, Is.EqualTo(s.Funds), "the same event, the same bill");
            Fire(c, s, "paid");
            Assert.That(s.Funds, Is.EqualTo(copy.Funds + 75));
            Fire(c, s, "support", SupportSubjects());
            Assert.That(s.Offers.Single().Special.Fee, Is.EqualTo(120), "a special gig's fee is paid when it's played");
            Assert.Throws<EventDataException>(() => One(Arch("y", "[ { \"cost\": { \"min\": 300, \"max\": 100 } } ]")));
            Assert.Throws<EventDataException>(() => One(Arch("y", "[ { \"cost\": {} } ]")));
        }

        // ---- setbacks ----

        [Test]
        public void TurnoutLowersOneGigsAttendanceAndNothingElse()
        {
            var c = One(Arch("rain", "[ { \"turnout\": { \"factor\": 0.5 } } ]"));
            var s = Band(c);
            s.Fans["punk"] = new SceneFans { Casual = 400, Devoted = 60 };
            s.Bookings.Add(new Booking { Id = s.TakeId(), VenueId = "big-hall", Date = s.Today.AddDays(1), Status = BookingStatus.Booked });
            var later = new Booking { Id = s.TakeId(), VenueId = "big-hall", Date = s.Today.AddDays(9), Status = BookingStatus.Booked };
            s.Bookings.Add(later);
            var dry = s.Clone();
            Fire(c, s, "rain");
            Assert.That(s.Bookings[0].Turnout, Is.EqualTo(0.5));
            Assert.That(later.Turnout, Is.Null, "only the next gig within a day");
            var venue = c.World.City.Venue("big-hall");
            var day = s.Today.AddDays(1);
            int wet = Attendance.Compute(c.World, s, venue, day, false).Attendance;
            int fine = Attendance.Compute(c.World, dry, venue, day, false).Attendance;
            Assert.That(wet, Is.LessThan(fine * 0.6));
            Assert.That(Attendance.Compute(c.World, s, venue, day, true).Attendance, Is.EqualTo(Attendance.Compute(c.World, dry, venue, day, true).Attendance), "a surprise: not in the forecast");
        }

        [Test]
        public void CancelNoFaultLeavesNoCooldownCostsOrBuzzLoss()
        {
            var c = One(Arch("closed", "[ { \"cancelNoFault\": { \"days\": 3 } } ]"));
            var s = Band(c);
            s.Buzz = 0.5;
            var b = new Booking { Id = s.TakeId(), VenueId = "mixed-club", Date = s.Today, Status = BookingStatus.Booked };
            s.Bookings.Add(b);
            s.Commitments.Add(new Commitment { Id = 9000, Kind = LedgerKinds.GigCosts, Amount = 90, BookingId = b.Id });
            int funds = s.Funds;
            Fire(c, s, "closed");
            Assert.That(b.Status, Is.EqualTo(BookingStatus.Cancelled));
            Assert.That(s.Commitments, Is.Empty, "the money set aside comes back");
            Assert.That(s.Funds, Is.EqualTo(funds));
            Assert.That(s.Buzz, Is.EqualTo(0.5));
            Assert.That(s.Venues.ContainsKey("mixed-club") && s.Venues["mixed-club"].RefuseUntil.HasValue, Is.False, "no cooldown with the venue");
            var dates = c.BookingDates(s, "mixed-club");
            Assume.That(dates, Is.Not.Empty);
            Assert.That(c.RequestBooking(s, "mixed-club", dates[0]).Value.Reason, Is.Not.EqualTo(BookingRefusal.CancelledOnUs));
        }

        [Test]
        public void MoveStudioSessionPushesASessionStillRunningBack()
        {
            var c = One(Arch("flood", "[ { \"moveStudioSession\": { \"days\": 5 } } ]"));
            var s = Band(c);
            var r1 = Record(s, "loud", s.Today);
            var r2 = Record(s, "quiet", s.Today.AddDays(2));
            r1.ProjectId = r2.ProjectId = 77;
            s.StudioSessions.Add(new StudioSession { First = s.Today, Last = s.Today.AddDays(3), ProjectId = 77 });
            Fire(c, s, "flood");
            Assert.That(s.StudioSessions.Single().Last, Is.EqualTo(s.Today.AddDays(8)));
            Assert.That(r1.RecordedOn, Is.EqualTo(s.Today), "today's take is done");
            Assert.That(r2.RecordedOn, Is.EqualTo(s.Today.AddDays(7)));

            var gig = Band(c);
            gig.StudioSessions.Add(new StudioSession { First = gig.Today, Last = gig.Today.AddDays(3) });
            gig.Bookings.Add(new Booking { Id = gig.TakeId(), VenueId = "punk-pub", Date = gig.Today.AddDays(6), Status = BookingStatus.Booked });
            Fire(c, gig, "flood");
            Assert.That(gig.StudioSessions.Single().Last, Is.EqualTo(gig.Today.AddDays(3)), "never onto a booked gig");
        }

        [Test]
        public void FirstWeekReachMarksTheNextReleaseAndRaisesItsFirstWeek()
        {
            var c = One(Arch("buzz", "[ { \"firstWeekReach\": { \"factor\": 1.8 } } ]"));
            var s = Band(c);
            s.Fans["punk"] = new SceneFans { Casual = 3000, Devoted = 200 };
            var rec = Record(s, "loud", s.Today);
            var rel = new Release { Id = s.TakeId(), Kind = ReleaseKind.Single, Title = "Loud", Date = s.Today.AddDays(3), ASide = rec.Id };
            rec.ReleasedOn = rel.Date;
            rec.FirstReleaseId = rel.Id;
            s.Releases.Add(rel);
            var plain = s.Clone();
            Fire(c, s, "buzz");
            Assert.That(rel.FirstWeekReach, Is.EqualTo(1.8));
            for (int i = 0; i < 2; i++)
            {
                s = c.Continue(s).State;
                plain = c.Continue(plain).State;
            }

            double Heard(CareerState x) => x.Recordings.Single(r => r.Id == rec.Id).In("punk").FansHeard;
            Assert.That(Heard(plain), Is.GreaterThan(0));
            Assert.That(Heard(s), Is.GreaterThan(Heard(plain)), "more of the band's fans play it in its first week");
        }

        [Test]
        public void DelayReviewMovesAPublicationsDecisionLater()
        {
            var c = One(Arch("late", "[ { \"delayReview\": { \"weeks\": 3, \"publication\": \"publication\" } } ]", "[" + PublicationSlot + "]"));
            var s = Band(c);
            var rel = new Release { Id = s.TakeId(), Kind = ReleaseKind.Album, Title = "R", Date = s.Today.AddDays(10) };
            s.Releases.Add(rel);
            Fire(c, s, "late", Subjects(("publication", S(SubjectKind.Publication, "zine"))));
            var d = s.Press["zine"].Delayed.Single();
            Assert.That(d.ReleaseId, Is.EqualTo(rel.Id));
            Assert.That(d.Until, Is.EqualTo(rel.Date.AddDays(21)));
            Assert.Throws<EventDataException>(() => One(Arch("y", "[ { \"delayReview\": { \"weeks\": 12 } } ]")));
        }

        [Test]
        public void ADelayedPublicationDecidesOnItsDateNotInReleaseWeek()
        {
            var t = new Tuning();
            var c = new Career(AlbumWorld.Build(t, AlbumWorld.Publications()));
            var keys = Enumerable.Range(1, 8).Select(i => "m" + i).ToArray();
            var s = AlbumWorld.Band(c, keys);
            s.Seed = 3;
            s.Fans.Clear();
            foreach (var sc in c.World.Scenes) s.Fans[sc.Id] = new SceneFans { Casual = 30000 };
            var start = c.StartProject(s, "Test Record", ReleaseKind.Album);
            s = AlbumWorld.Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, AlbumWorld.RecId(s, k)).State;
            var day = AlbumWorld.Project(s, start.Value.Id).LastSessionOn.Value.AddDays(c.Tuning.Release.MinDaysToRelease);
            var fin = c.FinalizeProject(s, start.Value.Id, day);
            s = fin.State;
            var plain = s.Clone();
            for (int i = 0; i < 8; i++) plain = c.Continue(plain).State;
            var early = plain.Press.Where(kv => kv.Value.Reviews.Any(r => r.ReleaseId == fin.Value.Id && !r.Late && r.Date.Day - fin.Value.Date.Day < 7)).Select(kv => kv.Key).ToList();
            Assume.That(early, Is.Not.Empty, "a known band's album is reviewed in release week");
            string pub = early[0];

            s.Press[pub] = new PublicationMemory { Delayed = { new DelayedReview { ReleaseId = fin.Value.Id, Until = fin.Value.Date.AddDays(21) } } };
            for (int i = 0; i < 8; i++) s = c.Continue(s).State;
            var mem = s.Press[pub];
            Assert.That(mem.Delayed, Is.Empty);
            var review = mem.Reviews.SingleOrDefault(r => r.ReleaseId == fin.Value.Id);
            bool passed = mem.Passed.Contains(fin.Value.Id);
            Assert.That(review != null || passed, Is.True, "it decided");
            if (review != null) Assert.That(review.Date.Day - fin.Value.Date.Day, Is.GreaterThanOrEqualTo(21), "weeks later");
            foreach (var other in early.Skip(1))
                Assert.That(s.Press[other].Reviews.Any(r => r.ReleaseId == fin.Value.Id), Is.True, other + " is unaffected");
        }

        // ---- people and threads ----

        [Test]
        public void MeetCreatesSomeoneOfTheRoleOrAddsTheEventToSomeoneKnown()
        {
            var c = Career(EventsJson(Arch("intro", "[ { \"meet\": { \"role\": \"curator\" } } ]", "[" + PlaceSlot + "]"),
                Arch("again", "[ { \"meet\": { \"person\": \"person\" } } ]", "[" + PersonSlot + "]")));
            var s = Band(c);
            var fx = Fire(c, s, "intro", Subjects(("place", S(SubjectKind.Place, "test-church"))));
            var p = s.Cast.Single();
            var role = c.World.Cast.Role("curator");
            Assert.That(p.Role, Is.EqualTo("curator"));
            Assert.That(p.Name.Split(' ').Length, Is.EqualTo(2));
            Assert.That(c.World.Cast.Names.First, Does.Contain(p.Name.Split(' ')[0]));
            Assert.That(p.Personality.Curiosity, Is.InRange(role.Personality["curiosity"][0], role.Personality["curiosity"][1]));
            Assert.That(p.LinkedKind, Is.EqualTo("place"));
            Assert.That(p.LinkedId, Is.EqualTo("test-church"));
            Assert.That(p.Events, Is.EqualTo(new[] { fx.Event.Id }));
            Assert.That(p.MetOn, Is.EqualTo(s.Today));

            var known = Person(s, "promoter");
            var fx2 = Fire(c, s, "again", Subjects(("person", S(SubjectKind.Person, known.Id))));
            Assert.That(s.Cast.Count, Is.EqualTo(2));
            Assert.That(known.Events, Is.EqualTo(new[] { fx2.Event.Id }));

            // A "new:" subject becomes a new person before anything else runs.
            var fx3 = Fire(c, s, "again", Subjects(("person", S(SubjectKind.Person, "new:promoter"))));
            var made = s.Cast.Last();
            Assert.That(made.Role, Is.EqualTo("promoter"));
            Assert.That(fx3.Event.Subjects["person"].Id, Is.EqualTo(made.Id.ToString()));
            Assert.That(fx3.Event.Circumstances.PersonId, Is.EqualTo(made.Id));
        }

        [Test]
        public void WarmthAndCareerStepsMoveWithinTheirLimits()
        {
            var c = Career(EventsJson(Arch("glad", "[ { \"warmth\": { \"person\": \"person\", \"by\": 0.7 } } ]", "[" + PersonSlot + "]"),
                Arch("up", "[ { \"careerStep\": { \"person\": \"person\" } } ]", "[" + PersonSlot + "]")));
            var s = Band(c);
            var p = Person(s, "promoter", warmth: 0.5);
            var who = Subjects(("person", S(SubjectKind.Person, p.Id)));
            Fire(c, s, "glad", who);
            Assert.That(p.Warmth, Is.EqualTo(1));
            int top = c.World.Cast.Role("promoter").Ladder.Count - 1;
            for (int i = 0; i < top + 3; i++) Fire(c, s, "up", who);
            Assert.That(p.Step, Is.EqualTo(top), "never past the top of the ladder");
            Assert.That(p.Career.Select(x => x.Step), Is.EqualTo(Enumerable.Range(1, top)));
            Assert.Throws<EventDataException>(() => One(Arch("y", "[ { \"warmth\": { \"by\": 0.1 } } ]")), "nobody to warm to");
        }

        [Test]
        public void ThreadsStartAdvanceAndComplete()
        {
            var c = Career(EventsJson(
                Arch("first", "[ { \"startThread\": { \"family\": \"the-headliner\" } } ]", "[" + PersonSlot + "]"),
                Arch("next", "[ { \"advanceThread\": { \"family\": \"the-headliner\" } } ]", "[" + PersonSlot + "]"),
                Arch("last", "[ { \"completeThread\": { \"family\": \"the-headliner\" } } ]", "[" + PersonSlot + "]")));
            var s = Band(c);
            var p = Person(s, "promoter");
            var who = Subjects(("person", S(SubjectKind.Person, p.Id)));
            var a = Fire(c, s, "first", who);
            s.Today = s.Today.AddDays(40);
            var b = Fire(c, s, "next", who);
            var t = s.Threads.Single();
            Assert.That(t.People, Is.EqualTo(new[] { p.Id }));
            Assert.That(t.Steps, Is.EqualTo(new[] { "first", "next" }));
            Assert.That(t.Events, Is.EqualTo(new[] { a.Event.Id, b.Event.Id }));
            Assert.That(t.LastActivity, Is.EqualTo(s.Today));
            Assert.That(b.Event.ThreadId, Is.EqualTo(t.Id));
            Fire(c, s, "last", who);
            Assert.That(t.State, Is.EqualTo(ThreadState.Completed));
            Fire(c, s, "next", who);
            Assert.That(s.Threads.Count, Is.EqualTo(2), "a completed thread stays as it is; a new one starts");
            Assert.Throws<EventDataException>(() => One(Arch("y", "[ { \"startThread\": {} } ]")), "no family");
        }

        // ---- the world ----

        private static Career Closing() => Career(EventsJson(
            Arch("works", "[ { \"closeVenue\": { \"kind\": \"temporary\", \"minDays\": 20, \"maxDays\": 40, \"reason\": \"building work\" } } ]", "[" + VenueSlot + "]"),
            Arch("farewell", "[ { \"closeVenue\": { \"kind\": \"farewell\" } } ]", "[" + VenueSlot + "]"),
            Arch("gone", "[ { \"closeVenue\": { \"kind\": \"permanent\" } } ]", "[" + VenueSlot + "]")));

        private static Dictionary<string, EventSubject> At(string venue) => Subjects(("venue", S(SubjectKind.Venue, venue)));

        [Test]
        public void ATemporaryClosureCancelsWhatsInItsStretchAndReopensOnItsDate()
        {
            var c = Closing();
            var s = Band(c);
            var inside = new Booking { Id = s.TakeId(), VenueId = "mixed-club", Date = s.Today.AddDays(5), Status = BookingStatus.Booked };
            var after = new Booking { Id = s.TakeId(), VenueId = "mixed-club", Date = s.Today.AddDays(60), Status = BookingStatus.Booked };
            s.Bookings.AddRange(new[] { inside, after });
            int funds = s.Funds;
            Fire(c, s, "works", At("mixed-club"));
            var closure = s.VenueClosures.Single();
            Assert.That(closure.Kind, Is.EqualTo(ClosureKind.Temporary));
            Assert.That(closure.ReopensOn.Value.Day - s.Today.Day, Is.InRange(20, 40));
            Assert.That(inside.Status, Is.EqualTo(BookingStatus.Cancelled));
            Assert.That(after.Status, Is.EqualTo(BookingStatus.Booked));
            Assert.That(s.Funds, Is.EqualTo(funds));
            Assert.That(s.Venues.ContainsKey("mixed-club"), Is.False, "no cooldown");

            Assert.That(new EventContext(c.World, s).VenueOpen("mixed-club"), Is.False);
            var reopen = s.Clone();
            reopen.Today = closure.ReopensOn.Value;
            Assert.That(new EventContext(c.World, reopen).VenueOpen("mixed-club"), Is.True, "open again on its date");
            reopen.Today = closure.ReopensOn.Value.AddDays(-10);
            var dates = c.BookingDates(reopen, "mixed-club");
            Assert.That(dates.All(d => d >= closure.ReopensOn.Value), Is.True, "no dates while it's closed");
            Assert.That(dates, Is.Not.Empty, "dates again from the day it reopens");
        }

        [Test]
        public void AFarewellNightClosesAHistoricVenueForGoodAfterTheNight()
        {
            var c = Career(EventsJson(Arch("farewell-night", "[ { \"offer\": {} }, { \"closeVenue\": { \"kind\": \"farewell\" } } ]", "[" + VenueSlot + "]", a =>
            {
                a["format"] = "opportunity";
                a["offer"] = JObject.Parse("{ \"kind\": \"farewellNight\", \"venue\": \"venue\" }");
            })));
            var s = Band(c);
            Fire(c, s, "farewell-night", At("old-hall"));
            var night = s.Offers.Single().GigDate.Value;
            var closure = s.VenueClosures.Single();
            Assert.That(closure.Kind, Is.EqualTo(ClosureKind.Farewell));
            Assert.That(closure.ReopensOn, Is.Null);
            Assert.That(closure.From, Is.EqualTo(night.AddDays(1)), "it closes the day after its last night");
            var accepted = c.AnswerOffer(s, s.Offers.Single().Id, Career.Accept).State;
            Assert.That(accepted.Bookings.Single(b => b.Status == BookingStatus.Booked).Date, Is.EqualTo(night), "the farewell night itself still happens");

            // Only a historic venue holds a farewell night.
            var t = Band(c);
            Fire(c, t, "farewell-night", At("mixed-club"));
            Assert.That(t.VenueClosures, Is.Empty);
        }

        [Test]
        public void AnIconicVenueAndACitysLastVenueOfItsSizeNeverCloseForGood()
        {
            var c = Closing();
            var s = Band(c);
            Fire(c, s, "gone", At("famous-hall"));
            Fire(c, s, "farewell", At("famous-hall"));
            Assert.That(s.VenueClosures, Is.Empty, "iconic: preserved");

            Fire(c, s, "works", At("famous-hall"));
            Assert.That(s.VenueClosures.Single().ReopensOn.HasValue, Is.True, "an iconic venue can still close for a while");

            // big-hall and old-hall share a tier (3): one can go, never both.
            Assume.That(c.World.City.Venue("big-hall").Tier, Is.EqualTo(c.World.City.Venue("old-hall").Tier));
            var t = Band(c);
            Fire(c, t, "gone", At("big-hall"));
            Assert.That(VenueClosures.ClosedForGood(t, "big-hall"), Is.True);
            Fire(c, t, "farewell", At("old-hall"));
            Assert.That(VenueClosures.ClosedForGood(t, "old-hall"), Is.False, "the city's last open venue of its size");
            foreach (var tier in c.World.City.Venues.GroupBy(v => v.Tier))
                Assert.That(tier.Any(v => !VenueClosures.ClosedForGood(t, v.Id)), Is.True, "tier " + tier.Key + " still has a venue");
        }

        [Test]
        public void ClosePublicationAndEndShowOnlyEverCloseMadeUpOnes()
        {
            var c = Career(EventsJson(Arch("folds", "[ { \"closePublication\": {} } ]", "[" + PublicationSlot + "]"),
                Arch("axed", "[ { \"endShow\": {} } ]", "[" + ShowSlot + "]")));
            var s = Band(c);
            Fire(c, s, "folds", Subjects(("publication", S(SubjectKind.Publication, "zine"))));
            Assert.That(s.ClosedOutlets.Single().Kind, Is.EqualTo("publication"));
            Assert.That(new EventContext(c.World, s).OutletClosed("publication", "zine"), Is.True);
            Fire(c, s, "axed", Subjects(("show", S(SubjectKind.Media, "real-show"))));
            Assert.That(s.ClosedOutlets.Count, Is.EqualTo(1), "a real production never ends in a save");
            Fire(c, s, "axed", Subjects(("show", S(SubjectKind.Media, "fake-show"))));
            Assert.That(s.ClosedOutlets.Last().Id, Is.EqualTo("fake-show"));
        }

        // ---- the guard ----

        /// <summary>One archetype per consequence, with the subjects it needs (the guard runs every one).</summary>
        private static readonly Dictionary<string, (string json, string subjects)> Every = new Dictionary<string, (string, string)>
        {
            ["post"] = ("{ \"post\": {} }", ""),
            ["digest"] = ("{ \"digest\": {} }", ""),
            ["history"] = ("{ \"history\": { \"on\": \"recording\" } }", RecordingSlot),
            ["offer"] = (null, null),
            ["specialGig"] = (null, null),
            ["releaseIdea"] = ("{ \"releaseIdea\": { \"idea\": \"releaseUnused\" } }", RecordingSlot),
            ["deliverSpark"] = (null, null),
            ["holdSpark"] = (null, null),
            ["dropSpark"] = (null, null),
            ["exposure"] = ("{ \"exposure\": { \"min\": 10, \"max\": 30 } }", RecordingSlot),
            ["cost"] = ("{ \"cost\": { \"amount\": 5000 } }", ""),
            ["fee"] = ("{ \"fee\": { \"amount\": 50 } }", ""),
            ["turnout"] = ("{ \"turnout\": { \"factor\": 0.2, \"days\": 30 } }", ""),
            ["cancelNoFault"] = ("{ \"cancelNoFault\": { \"days\": 30 } }", ""),
            ["moveStudioSession"] = ("{ \"moveStudioSession\": { \"days\": 9 } }", ""),
            ["firstWeekReach"] = ("{ \"firstWeekReach\": { \"factor\": 0.3, \"days\": 365 } }", ""),
            ["delayReview"] = ("{ \"delayReview\": { \"weeks\": 4 } }", ""),
            ["meet"] = ("{ \"meet\": { \"role\": \"critic\" } }", ""),
            ["warmth"] = ("{ \"warmth\": { \"by\": -1 } }", PersonSlot),
            ["careerStep"] = ("{ \"careerStep\": {} }", PersonSlot),
            ["startThread"] = ("{ \"startThread\": { \"family\": \"the-sync\" } }", PersonSlot),
            ["advanceThread"] = ("{ \"advanceThread\": { \"family\": \"the-sync\" } }", PersonSlot),
            ["completeThread"] = ("{ \"completeThread\": { \"family\": \"the-sync\" } }", PersonSlot),
            ["closeVenue"] = ("{ \"closeVenue\": { \"kind\": \"permanent\" } }", VenueSlot),
            ["closePublication"] = ("{ \"closePublication\": {} }", PublicationSlot),
            ["endShow"] = ("{ \"endShow\": {} }", ShowSlot),
        };

        [Test]
        public void NoConsequenceEverRemovesARecordingMasteryASongAReleaseFanHistoryOrAGig()
        {
            Assert.That(Every.Keys, Is.EquivalentTo(EventConsequences.Names), "every consequence is in the guard");
            var archetypes = Every.Where(kv => kv.Value.json != null)
                .Select(kv => Arch("g-" + kv.Key, "[" + kv.Value.json + "]", "[" + kv.Value.subjects + "]")).ToList();
            archetypes.Add(SupportSlot(", { \"specialGig\": {} }"));
            archetypes.Add(HoldArchetype());
            var c = Career(EventsJson(archetypes.ToArray()));

            var s = Band(c, new[] { TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook });
            foreach (var e in s.Repertoire.Values) e.MasteryPoints = 40;
            s.Fans["punk"] = new SceneFans { Devoted = 30, Casual = 400, Lapsed = 12 };
            var rec = Record(s, "loud", Day(400), Day(420), popularity: 30, listens: 5000);
            var rec2 = Record(s, "quiet", Day(500));
            var album = Album(s, s.Today.AddDays(10), rec2);
            Gig(s, "punk-pub", Day(300), "loud");
            Gig(s, "mixed-club", Day(350), "loud", "quiet");
            s.Bookings.Add(new Booking { Id = s.TakeId(), VenueId = "punk-pub", Date = s.Today.AddDays(2), Status = BookingStatus.Booked });
            s.StudioSessions.Add(new StudioSession { First = s.Today, Last = s.Today.AddDays(2) });
            var person = Person(s, "promoter");
            var before = s.Clone();

            var subjects = Subjects(("recording", S(SubjectKind.Recording, rec.Id)), ("person", S(SubjectKind.Person, person.Id)), ("venue", S(SubjectKind.Venue, "punk-pub")),
                ("publication", S(SubjectKind.Publication, "zine")), ("show", S(SubjectKind.Media, "fake-show")), ("headliner", S(SubjectKind.Artist, "friendly band")));
            foreach (var a in c.World.Events.Archetypes)
            {
                var mine = a.Subjects.ToDictionary(x => x.Slot, x => subjects[x.Slot]);
                var trigger = a.Id == "edit" ? new EventTrigger { Kind = "spark", RecordingId = rec.Id, SceneId = "punk", Size = "medium", Contacts = 100 } : null;
                var fx = Fire(c, s, a.Id, mine, trigger);
                foreach (var o in s.Offers.Where(o => o.IsOpen && o.EventId == fx.Event.Id).ToList())
                    s = c.AnswerOffer(s, o.Id, a.Format == EventFormat.Decision ? a.Options[0].Id : Career.Accept).State;
            }

            Assert.That(s.EventLog.Count, Is.EqualTo(c.World.Events.Archetypes.Count));
            Assert.That(s.Recordings.Select(r => r.Id), Is.SupersetOf(before.Recordings.Select(r => r.Id)));
            Assert.That(s.Releases.Select(r => r.Id), Is.SupersetOf(before.Releases.Select(r => r.Id)));
            Assert.That(s.Gigs.Select(g => g.Id), Is.SupersetOf(before.Gigs.Select(g => g.Id)));
            Assert.That(s.Repertoire.Keys, Is.SupersetOf(before.Repertoire.Keys));
            foreach (var kv in before.Repertoire)
                Assert.That(s.Repertoire[kv.Key].MasteryPoints, Is.GreaterThanOrEqualTo(kv.Value.MasteryPoints), kv.Key);
            Assert.That(JObject.FromObject(s.Fans).ToString(), Is.EqualTo(JObject.FromObject(before.Fans).ToString()), "fans are never given or taken by an event");
            Assert.That(s.Inbox.Select(m => m.Id), Is.SupersetOf(before.Inbox.Select(m => m.Id)));
        }
    }
}
