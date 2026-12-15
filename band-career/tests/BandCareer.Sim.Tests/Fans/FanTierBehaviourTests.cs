using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>FANS-devotion T90: what each tier does with records (listening, deep cuts, word of mouth).</summary>
    public class FanTierBehaviourTests
    {
        private static RawSlotResult Take(string key) => new RawSlotResult { SongKey = key, BestHumanPercent = 1.0, BestHumanFullCombo = true };

        private static Career NewCareer() =>
            TestWorld.Career(new Tuning { Release = { SparkBase = 0, RadioAddPitched = 0, RadioUnpitchedFactor = 0 } });

        private static (CareerState s, int rec) Released(Career c, SceneFans fans, string key = "loud")
        {
            var s = TestWorld.NewBand(c, 42, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(Take)).State;
            s.Funds = 5000;
            s.Fans["punk"] = fans;
            var r = c.RecordSingle(s, key, null);
            s = r.State;
            var a = r.Value.Recordings[0];
            s = c.ScheduleSingle(s, a.Id, null, c.EarliestRelease(s, a.Id, null)).State;
            return (s, a.Id);
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        private static Recording Rec(CareerState s, int id) => s.Recordings.Single(r => r.Id == id);

        [Test]
        public void DevotedFansHearANewSingleSoonerThanCasualOnes()
        {
            var c = NewCareer();
            var (devoted, a) = Released(c, new SceneFans { Devoted = 1000 });
            var (casual, b) = Released(c, new SceneFans { Casual = 1000 });
            devoted = Weeks(c, devoted, 3);
            casual = Weeks(c, casual, 3);
            Assert.That(Rec(devoted, a).Scenes["punk"].FansHeard, Is.GreaterThan(1.3 * Rec(casual, b).Scenes["punk"].FansHeard));
        }

        [Test]
        public void ADevotedFollowingSpreadsTheWordFurther()
        {
            var c = NewCareer();
            var (devoted, a) = Released(c, new SceneFans { Devoted = 1000 });
            var (casual, b) = Released(c, new SceneFans { Casual = 1000 });
            devoted = Weeks(c, devoted, 8);
            casual = Weeks(c, casual, 8);
            double reach(CareerState x, int id) => Rec(x, id).Scenes.Values.Sum(v => v.PublicAware);
            Assert.That(reach(devoted, a), Is.GreaterThan(reach(casual, b)), "devoted fans talk about it more");
        }

        [Test]
        public void SpilledWordOfMouthFavoursCompatibleScenesButReachesTheOthers()
        {
            var c = NewCareer();
            var (s, a) = Released(c, new SceneFans { Devoted = 3000 }); // a loud punk song
            s = Weeks(c, s, 10);
            var rec = Rec(s, a);
            double Aware(string sc) => rec.Scenes.TryGetValue(sc, out var v) ? v.PublicAware : 0;
            double appealPop = Listening.Appeal(c.World, s, rec, "pop"), appealFolk = Listening.Appeal(c.World, s, rec, "folk");
            TestContext.WriteLine($"pop {Aware("pop"):0} (appeal {appealPop:0.00}), folk {Aware("folk"):0} (appeal {appealFolk:0.00})");
            string better = appealPop >= appealFolk ? "pop" : "folk", worse = better == "pop" ? "folk" : "pop";
            Assert.That(Aware(better), Is.GreaterThan(Aware(worse)), "the more compatible scene hears more of it");
            Assert.That(Aware(worse), Is.GreaterThan(0), "but crossovers stay possible");
        }
    }
}
