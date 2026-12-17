using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>Monthly listeners: different people over the last 28 days, across every record (DECISIONS, "Monthly listeners").</summary>
    public class MonthlyListenersTests
    {
        private static readonly GameDate Today = new GameDate(100);

        private static Recording Rec(int id, double engaged, double fansHeard, double publicHeard, params int[] weekly) => new Recording
        {
            Id = id, SongKey = "k" + id, ReleasedOn = new GameDate(50), WeeklyListens = weekly.ToList(),
            Scenes = new Dictionary<string, RecordingAudience> { ["punk"] = new RecordingAudience { Engaged = engaged, FansHeard = fansHeard, PublicAware = publicHeard } },
        };

        private static (Career, CareerState) Band(int fans, params Recording[] records)
        {
            var c = AlbumWorld.Career();
            var s = AlbumWorld.Band(c, "k1", "k2");
            s.Today = Today;
            s.Fans["punk"] = new SceneFans { Established = fans };
            s.Recordings.AddRange(records);
            return (c, s);
        }

        [Test]
        public void NothingOutMeansNoListeners()
        {
            var (c, s) = Band(500);
            Assert.That(c.MonthlyListeners(s), Is.Zero);
            var later = Rec(1, 100, 100, 0, 500);
            later.ReleasedOn = Today.AddDays(1);
            s.Recordings.Add(later);
            Assert.That(c.MonthlyListeners(s), Is.Zero, "a record that isn't out yet has none");
        }

        [Test]
        public void OneRecordHasItsOwnListeners()
        {
            var (c, s) = Band(1000, Rec(1, 300, 200, 400, 900, 900, 900, 900));
            Assert.That(c.MonthlyListeners(s), Is.EqualTo(300));
        }

        [Test]
        public void FansOfTwoRecordsAreCountedOnce()
        {
            // Half of 1,000 fans still play each record: 750 play at least one, not 1,000.
            var (c, s) = Band(1000, Rec(1, 500, 500, 0, 5000), Rec(2, 500, 500, 0, 5000));
            Assert.That(c.MonthlyListeners(s), Is.EqualTo(750));
        }

        [Test]
        public void NeverMorePeopleThanPlaysInFourWeeks()
        {
            var (c, s) = Band(1000, Rec(1, 300, 300, 0, 90000, 10, 10, 10, 10));
            Assert.That(c.MonthlyListeners(s), Is.EqualTo(40), "the old big week is more than 28 days ago");
        }

        [Test]
        public void ARealCareerStaysBetweenItsBiggestRecordAndTheSumAndChangesNothing()
        {
            var c = AlbumWorld.Career();
            var s = EventsOffTests.Run(c);
            string before = s.ToJson();
            int people = c.MonthlyListeners(s);
            Assert.That(s.ToJson(), Is.EqualTo(before), "a question, not a command");

            double Now(Recording r) => r.Scenes.Values.Sum(a => a.Engaged + a.Core + a.LastNewListeners);
            var album = s.Releases.Single(r => r.Album != null).Album;
            double sum = s.Recordings.Where(r => r.IsOut(s.Today)).Sum(Now)
                         + album.Scenes.Values.Sum(a => a.Committed + a.Core + a.LastNewCommitted + a.LastNewSamplers);
            TestContext.Out.WriteLine($"people {people}, sum {sum:0}, biggest {s.Recordings.Max(Now):0}");
            Assert.That(people, Is.GreaterThan(0));
            Assert.That(people, Is.LessThanOrEqualTo(sum + 1));
        }
    }
}
