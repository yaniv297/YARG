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
