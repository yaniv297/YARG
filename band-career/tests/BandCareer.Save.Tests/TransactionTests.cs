using System;
using System.IO;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Save.Tests
{
    /// <summary>A command's new state and its history rows commit together or not at all.</summary>
    public class TransactionTests : SaveTestBase
    {
        private FaultyDb _faulty;

        private BandLibrary FaultyLibrary(Func<string, bool> failWhen, bool kill) =>
            Library(p => _faulty = new FaultyDb(new SqliteNetSaveDb(p), failWhen, kill));

        [TestCase(false, TestName = "A failed message write rolls back the command's state")]
        [TestCase(true, TestName = "A kill during the message write leaves the old state")]
        public void ACommandIsAllOrNothing(bool kill)
        {
            string path;
            string before;
            int messagesBefore;
            using (var save = FaultyLibrary(sql => sql.StartsWith("INSERT INTO Message"), kill).Create(Band()))
            {
                path = save.Path;
                before = Json(save.State);
                messagesBefore = save.Messages().Count;
                long revision = save.Revision;

                var venue = "punk-pub";
                var date = Career.BookingDates(save.State, venue).First();
                _faulty.Armed = true;
                Assert.Throws<IOException>(() => save.Run("book", s => Career.RequestBooking(s, venue, date)));
                Assert.That(_faulty.Fired, Is.True);
                // The session keeps the last committed state.
                Assert.That(Json(save.State), Is.EqualTo(before));
                Assert.That(save.Revision, Is.EqualTo(revision));
            }

            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State), Is.EqualTo(before));
                Assert.That(again.Messages().Count, Is.EqualTo(messagesBefore));

                // And the same command then saves state and message together.
                var date = Career.BookingDates(again.State, "punk-pub").First();
                var o = again.Run("book", s => Career.RequestBooking(s, "punk-pub", date));
                Assert.That(again.Messages().Count, Is.EqualTo(messagesBefore + 1));
                Assert.That(again.Messages().Last().MessageId, Is.EqualTo(o.State.Inbox.Last().Id));
            }
        }

        [TestCase("UPDATE GigSlot", false)]
        [TestCase("UPDATE State", true)]
        [TestCase("INSERT INTO Message", true)]
        public void AGigFailingMidWriteIsNotProcessedAndIsResolvedOnceOnReopen(string failingStatement, bool kill)
        {
            string path;
            string before;
            using (var save = FaultyLibrary(sql => sql.StartsWith(failingStatement), kill).Create(Band()))
            {
                path = save.Path;
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud", "hook"));
                Play(save, gigId, "loud");
                Play(save, gigId, "hook");
                before = Json(save.State);

                _faulty.Armed = true;
                Assert.Catch<Exception>(() => save.ResolveGig(Career, gigId));
                Assert.That(Json(save.State), Is.EqualTo(before));
            }

            // Nothing of the gig's result was written: it's still open, so the reopen processes it, once.
            using (var raw = new SqliteNetSaveDb(path))
            {
                Assert.That(raw.Scalar<long>("SELECT COUNT(*) FROM Gig WHERE Processed = 0"), Is.EqualTo(1));
                Assert.That(raw.Scalar<long>("SELECT COUNT(*) FROM GigSlot WHERE Outcome IS NOT NULL"), Is.EqualTo(0));
                Assert.That(raw.Scalar<long>("SELECT COUNT(*) FROM Message WHERE Kind = 'gig'"), Is.EqualTo(0));
            }

            using (var again = Reopen(path))
            {
                Assert.That(Json(again.State) == before, Is.False, "the reopen resolved the gig");
                Assert.That(again.Recovered.Single().Status, Is.EqualTo(GigStatus.Resolved));
                Assert.That(again.Recovered.Single().CutShort, Is.False, "both songs were really played");
                Assert.That(again.State.Gigs.Count, Is.EqualTo(1));
            }

            using (var third = Reopen(path))
            {
                Assert.That(third.Recovered, Is.Empty);
                Assert.That(third.State.Gigs.Count, Is.EqualTo(1));
                Assert.That(third.Messages().Count(m => m.Kind == "gig"), Is.EqualTo(1));
            }
        }

        [Test]
        public void AFailedAttemptWriteLeavesNoHalfResult()
        {
            using (var save = FaultyLibrary(sql => sql.StartsWith("INSERT INTO AttemptResult"), false).Create(Band()))
            {
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud"));
                long attempt = save.StartAttempt(gigId, "loud", 1.0).Value;
                _faulty.Armed = true;
                Assert.Throws<IOException>(() => save.CompleteAttempt(attempt, false, new[] { Player(0.9) }));
                Assert.That(save.Attempts(gigId).Single().Status, Is.EqualTo(AttemptState.Started));
                Assert.That(save.Results(attempt), Is.Empty);
            }
        }

        [Test]
        public void TwoSessionsOnOneFileCantOverwriteEachOther()
        {
            using (var first = Library().Create(Band()))
            using (var second = Library().Open(first.Path, Career))
            {
                first.Run("continue", s => Career.Continue(s));
                Assert.Throws<InvalidOperationException>(() => second.Run("continue", s => Career.Continue(s)));
            }
        }
    }
}
