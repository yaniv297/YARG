using System;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>T175: achievements.json loads, every fact it names is one the game knows, and earning them changes nothing else.</summary>
    public class AchievementTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static RawSlotResult Take(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        private static CareerState TwoGigs(Career c, bool fullCombo)
        {
            var s = TestWorld.NewBand(c, 7, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => Take(k, 1.0, true))).State;
            s.Funds = 50000;
            foreach (var venue in new[] { "punk-pub", "mixed-club" })
            {
                var o = c.RequestBooking(s, venue, c.BookingDates(s, venue).First());
                s = o.State;
                if (!o.Value.Accepted) continue;
                for (int i = 0; i < 60 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
                var plan = new GigPlan { BookingId = c.GigToday(s).Id };
                var played = new[] { Take("loud", 1.0, fullCombo), Take("hook", 1.0, fullCombo), Take("twisty", 1.0, fullCombo) };
                plan.Slots.AddRange(played.Select(r => new SlotPlan { SongKey = r.SongKey, Mode = SlotMode.Play }));
                s = c.PlayGig(s, plan, played, false).State;
            }

            for (int i = 0; i < 21; i++) s = c.Continue(s).State;
            return s;
        }

        [Test]
        public void TheLiveFileLoadsAndNamesOnlyKnownFacts()
        {
            var all = AchievementData.Parse(Live("achievements.json"));
            Assert.That(all.Count, Is.GreaterThanOrEqualTo(100));
            Assert.That(all.Select(a => a.Id).Distinct().Count(), Is.EqualTo(all.Count));
            var named = all.SelectMany(a => a.Trigger.Facts()).Distinct().ToList();
            Assert.That(named.Where(f => !AchievementFacts.Known.Contains(f)), Is.Empty);
            Assert.That(AchievementFacts.Missing.Where(f => !AchievementFacts.Known.Contains(f)), Is.Empty);
        }

        [Test]
        public void AnUnknownFactIsRefused()
        {
            const string bad = "[{\"id\":\"x\",\"name\":\"X\",\"description\":\"d\",\"category\":\"live\",\"trigger\":{\"fact\":\"made_up\",\"op\":\">=\",\"value\":1}}]";
            Assert.Throws<FormatException>(() => AchievementData.Parse(bad));
        }

        [Test]
        public void GigsEarnTheirAchievementsAndPlayExactlyAsWithout()
        {
            var with = TestWorld.Career();
            with.World.Achievements = AchievementData.Parse(Live("achievements.json"));
            var without = TestWorld.Career();
            without.World.Achievements.Clear();

            var a = TwoGigs(with, true);
            var b = TwoGigs(without, true);
            Assert.That(a.Gigs.Count, Is.GreaterThan(0));
            Assert.That(a.Gigs.All(g => g.FullCombo), Is.True);

            var earned = a.Achievements.Earned.Select(e => e.Id).ToList();
            Assert.That(earned, Does.Contain("first_gig"));
            Assert.That(earned, Does.Contain("first_full_combo_gig"));
            Assert.That(earned, Does.Not.Contain("hundred_gigs"));
            Assert.That(b.Achievements.Earned, Is.Empty);

            var ja = JObject.Parse(a.ToJson());
            var jb = JObject.Parse(b.ToJson());
            ja.Remove("Achievements");
            jb.Remove("Achievements");
            Assert.That(JToken.DeepEquals(ja, jb), Is.True, "earning achievements changed the career");
        }

        [Test]
        public void AMissedNoteIsNoFullComboGig()
        {
            var c = TestWorld.Career();
            var s = TwoGigs(c, false);
            Assert.That(s.Gigs.Any(g => g.FullCombo), Is.False);
        }
    }
}
