using System;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Save.Tests
{
    /// <summary>
    /// S1-rules §4.3 / UI_RESPONSE §6: attempts are recorded as they happen, a gig is processed exactly once, and a
    /// gig a crash left behind is processed the next time the band opens.
    /// </summary>
    public class GigRecoveryTests : SaveTestBase
    {
        [Test]
        public void AProcessedGigIsNeverProcessedAgain()
        {
            string path;
            string after;
            using (var save = Library().Create(Band()))
            {
                path = save.Path;
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud", "hook"));
                Play(save, gigId, "loud");
                Play(save, gigId, "hook");
                Assert.That(save.ResolveGig(Career, gigId).Status, Is.EqualTo(GigStatus.Resolved));
                after = Json(save.State);
                Assert.That(save.ResolveGig(Career, gigId), Is.Null, "a second call does nothing");
                Assert.That(save.Recover(Career), Is.Empty);
                Assert.That(Json(save.State), Is.EqualTo(after));
            }

            // "Crash" right after processing: the next session finds nothing to do.
            for (int i = 0; i < 2; i++)
            {
                using (var again = Reopen(path))
                {
                    Assert.That(again.Recovered, Is.Empty);
                    Assert.That(Json(again.State), Is.EqualTo(after));
                    Assert.That(again.State.Gigs.Count, Is.EqualTo(1));
                    Assert.That(again.Messages().Count(m => m.Kind == "gig"), Is.EqualTo(1));
                    Assert.That(again.ResolveGig(Career, again.Gigs().Single().Id), Is.Null);
                }
            }
        }

        [Test]
        public void KilledMidGigKeepsWhatWasReallyPlayedAndProcessesOnce()
        {
            string path;
            int fundsBefore;
            int masteryBefore;
            using (var save = Library().Create(Band()))
            {
                path = save.Path;
                var gig = BookAndGoToGigDay(save);
                fundsBefore = save.State.Funds;
                masteryBefore = save.State.Repertoire["loud"].MasteryPoints;
                long gigId = save.StartGig(Plan(gig, "loud", "hook", "twisty"));
                Play(save, gigId, "loud", 1.0, fc: true);
                save.StartAttempt(gigId, "hook", 1.0); // the game dies during song 2
                Assert.That(save.Gigs().Single().Processed, Is.False);
                Assert.That(Career.GigToday(save.State), Is.Not.Null, "nothing in the state moved yet");
            }

            Assert.That(Library().List().Single().Status, Is.EqualTo(BandSaveStatus.GigToRecover));

            using (var again = Reopen(path))
            {
                var r = again.Recovered.Single();
                Assert.That(r.Status, Is.EqualTo(GigStatus.Resolved));
                Assert.That(r.CutShort, Is.True);
                Assert.That(r.Result.Slots.Select(s => s.Performance.Outcome),
                    Is.EqualTo(new[] { SlotOutcome.Performed, SlotOutcome.NotReached, SlotOutcome.NotReached }));
                Assert.That(r.Result.GatePassed, Is.False, "a cut-short gig earns no fee");
                Assert.That(again.State.Funds, Is.EqualTo(fundsBefore - r.Result.Costs));
                Assert.That(again.State.Repertoire["loud"].MasteryPoints, Is.GreaterThan(masteryBefore), "the song really played keeps its mastery");
                Assert.That(again.State.Repertoire["loud"].Debuted, Is.True);
                var gigId = again.Gigs().Single().Id;
                Assert.That(again.Attempts(gigId).Select(a => a.Status), Is.EqualTo(new[] { AttemptState.Completed, AttemptState.Abandoned }));
                Assert.That(again.Slots(gigId).Select(s => s.Outcome), Is.EqualTo(new[] { "Performed", "NotReached", "NotReached" }));
                Assert.That(Career.GigToday(again.State), Is.Null, "the booking was played");
            }

            using (var third = Reopen(path))
            {
                Assert.That(third.Recovered, Is.Empty);
                Assert.That(third.State.Gigs.Count, Is.EqualTo(1));
                Assert.That(Library().List().Single().Status, Is.EqualTo(BandSaveStatus.Ready));
            }
        }

        [Test]
        public void KilledAfterTheLastSongButBeforeProcessingIsAFullGig()
        {
            string path;
            using (var save = Library().Create(Band()))
            {
                path = save.Path;
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud", "hook"));
                Play(save, gigId, "loud");
                Play(save, gigId, "hook");
            }

            using (var again = Reopen(path))
            {
                var r = again.Recovered.Single();
                Assert.That(r.CutShort, Is.False);
                Assert.That(r.Result.GatePassed, Is.True);
                Assert.That(r.Result.Fee, Is.GreaterThan(0));
            }
        }

        [Test]
        public void ARestartCountsTheLastAttempt()
        {
            using (var save = Library().Create(Band()))
            {
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud"));
                long first = save.StartAttempt(gigId, "loud", 1.0).Value;
                save.MarkFailed(first);
                long second = Play(save, gigId, "loud", 0.88); // restarted, no fail this time
                Assert.That(save.Attempts(gigId).Select(a => a.Status), Is.EqualTo(new[] { AttemptState.Abandoned, AttemptState.Completed }));
                Assert.That(save.CompleteAttempt(first, false, new[] { Player(1.0, true) }), Is.False, "the old attempt is closed");

                var r = save.ResolveGig(Career, gigId);
                Assert.That(r.Result.Slots.Single().Performance.Outcome, Is.EqualTo(SlotOutcome.Performed));
                Assert.That(r.Result.Slots.Single().Performance.Percent, Is.EqualTo(0.88));
                Assert.That(second, Is.GreaterThan(first));
            }
        }

        [Test]
        public void TheEndOfASongIsRecordedOnce()
        {
            using (var save = Library().Create(Band()))
            {
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud"));
                long attempt = Play(save, gigId, "loud");
                Assert.That(save.CompleteAttempt(attempt, false, new[] { Player(0.99) }), Is.False);
                Assert.That(save.Results(attempt).Count, Is.EqualTo(1));
                Assert.That(save.MarkFailed(attempt), Is.False, "a finished attempt can't fail");
            }
        }

        [Test]
        public void SkipsFailsSlowdownsAndBots()
        {
            using (var save = Library().Create(Band()))
            {
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud", "hook", "twisty", "middle", "quiet"));

                save.StartAttempt(gigId, "loud", 1.0); // left by moving on: skipped
                long hook = save.StartAttempt(gigId, "hook", 1.0).Value;
                Assert.That(save.SkipAttempt(hook), Is.True); // skipped from pause
                long twisty = save.StartAttempt(gigId, "twisty", 1.0).Value;
                save.MarkFailed(twisty);
                save.CompleteAttempt(twisty, false, new[] { Player(0.7) }); // failed, carried on with no-fail
                Play(save, gigId, "middle", 0.99, speed: 0.9);
                long quiet = save.StartAttempt(gigId, "quiet", 1.0).Value;
                save.CompleteAttempt(quiet, false, new[] { Player(1.0, true, bot: true) });

                var r = save.ResolveGig(Career, gigId);
                Assert.That(r.CutShort, Is.False);
                Assert.That(r.Result.Slots.Select(s => s.Performance.Outcome), Is.EqualTo(new[]
                {
                    SlotOutcome.Skipped, SlotOutcome.Skipped, SlotOutcome.Rough, SlotOutcome.Slowed, SlotOutcome.Slowed,
                }));
                Assert.That(r.Result.Slots.Last().MasteryGained, Is.EqualTo(0), "bots never count");
            }
        }

        [Test]
        public void TheBestHumanResultCounts()
        {
            using (var save = Library().Create(Band()))
            {
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud"));
                long a = save.StartAttempt(gigId, "loud", 1.0).Value;
                save.CompleteAttempt(a, false, new[] { Player(0.80, name: "a"), Player(0.93, name: "b"), Player(1.0, true, bot: true, name: "bot") });
                var r = save.ResolveGig(Career, gigId);
                Assert.That(r.Result.Slots.Single().Performance.Percent, Is.EqualTo(0.93));
                Assert.That(r.Result.Slots.Single().Performance.FullCombo, Is.False);
            }
        }

        [Test]
        public void AGigWithNoSongStartedIsDiscardedAndCanBeStartedAgain()
        {
            string path;
            using (var save = Library().Create(Band()))
            {
                path = save.Path;
                var gig = BookAndGoToGigDay(save);
                save.StartGig(Plan(gig, "loud", "hook")); // backed out of difficulty select, or crashed loading
            }

            using (var again = Reopen(path))
            {
                Assert.That(again.Recovered.Single().Status, Is.EqualTo(GigStatus.Discarded));
                Assert.That(again.State.Gigs, Is.Empty);
                var booking = Career.GigToday(again.State);
                Assert.That(booking, Is.Not.Null, "the booking is still on");
                long gigId = again.StartGig(Plan(booking, "loud"));
                Play(again, gigId, "loud");
                Assert.That(again.ResolveGig(Career, gigId).Status, Is.EqualTo(GigStatus.Resolved));
            }
        }

        [Test]
        public void AGigTheSimRefusesIsVoidAndTheBandStillOpens()
        {
            string path;
            string afterCancel;
            using (var save = Library().Create(Band()))
            {
                path = save.Path;
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud"));
                Play(save, gigId, "loud");
                save.Run("cancel", s => Career.CancelBooking(s, gig.Id)); // shouldn't happen, but if it does...
                afterCancel = Json(save.State);
            }

            using (var again = Reopen(path))
            {
                var r = again.Recovered.Single();
                Assert.That(r.Status, Is.EqualTo(GigStatus.Void));
                Assert.That(r.Error, Is.Not.Empty);
                Assert.That(Json(again.State), Is.EqualTo(afterCancel));
                Assert.That(again.Gigs().Single().Error, Is.EqualTo(r.Error));
            }

            using (var third = Reopen(path))
            {
                Assert.That(third.Recovered, Is.Empty);
            }
        }

        [Test]
        public void OnlyOneGigAtATimeAndOnlyOnItsDay()
        {
            using (var save = Library().Create(Band()))
            {
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud"));
                Assert.Throws<InvalidOperationException>(() => save.StartGig(Plan(gig, "hook")));
                Assert.That(save.StartAttempt(gigId, "quiet", 1.0), Is.Null, "not in the set");
                Play(save, gigId, "loud");
                save.ResolveGig(Career, gigId);
                Assert.Throws<InvalidOperationException>(() => save.StartGig(Plan(gig, "hook")), "already played");
                Assert.That(save.StartAttempt(gigId, "loud", 1.0), Is.Null, "the gig is processed");
            }
        }

        [Test]
        public void SimSlotsArePartOfThePlan()
        {
            using (var save = Library().Create(Band()))
            {
                // Make "middle" eligible: mastered and debuted.
                var gig1 = BookAndGoToGigDay(save);
                long g1 = save.StartGig(Plan(gig1, "middle", "loud"));
                Play(save, g1, "middle", 1.0, fc: true);
                Play(save, g1, "loud");
                save.ResolveGig(Career, g1);
                Assert.That(save.State.Repertoire["middle"].Debuted, Is.True);

                var gig2 = BookAndGoToGigDay(save);
                var plan = Plan(gig2, "loud", "hook");
                plan.Slots.Add(new SlotPlan { SongKey = "middle", Mode = SlotMode.Sim });
                long g2 = save.StartGig(plan);
                Assert.That(save.StartAttempt(g2, "middle", 1.0), Is.Null, "SIM slots aren't played");
                Play(save, g2, "loud");
                Play(save, g2, "hook");
                var r = save.ResolveGig(Career, g2);
                Assert.That(r.CutShort, Is.False);
                Assert.That(r.Result.Slots.Last().Performance.Outcome, Is.EqualTo(SlotOutcome.Simulated));
            }
        }
    }
}
