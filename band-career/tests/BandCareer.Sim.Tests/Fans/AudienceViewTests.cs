using System.Linq;
using System.Text.RegularExpressions;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>FANS-devotion T93: the audience screen's data.</summary>
    public class AudienceViewTests
    {
        private static CareerState Band(Career c)
        {
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Casual = 4321, Established = 1777, Devoted = 1234, CasualDormant = 600, ElsewhereCasual = 2111 };
            s.Fans["pop"] = new SceneFans { Casual = 3456 };
            return s;
        }

        [Test]
        public void TheViewNeverShowsExactCounts()
        {
            var c = TestWorld.Career();
            var s = Band(c);
            var v = c.Audience(s);
            string all = v.Headline + " " + string.Join(" ", v.Lines);
            TestContext.WriteLine(all);
            foreach (int exact in new[] { s.Fans.Values.Sum(f => f.Everywhere), 1234, 1777, 4321 })
                Assert.That(all, Does.Not.Contain(exact.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)).And.Not.Contain(exact.ToString()));
            Assert.That(Regex.Matches(all, @"\d").Count, Is.GreaterThan(0), "rough numbers are shown");
            Assert.That(all, Does.Not.Contain("%"));
            Assert.That(v.CasualTenths + v.RegularTenths + v.DevotedTenths, Is.EqualTo(10));
            Assert.That(v.Lines.Count, Is.InRange(1, 4));
        }

        [Test]
        public void TheWordsFollowTheBandsHistory()
        {
            var c = TestWorld.Career();
            var s = Band(c);
            string before = string.Join(" ", c.Audience(s).Lines);
            s.ReputationOf("loud").Scenes["punk"] = new SceneSongMemory { Known = 3000, Attachment = 0.8, Evidence = 20 };
            var after = c.Audience(s);
            Assert.That(before, Does.Not.Contain("Loud"));
            Assert.That(string.Join(" ", after.Lines), Does.Contain("Loud"), "a song the regulars love shows up");
        }

        [Test]
        public void ABandWithHardlyAnyFansGetsAPlainLine()
        {
            var c = TestWorld.Career();
            var v = c.Audience(TestWorld.NewBand(c));
            Assert.That(v.Headline, Is.EqualTo("Hardly any fans yet"));
            Assert.That(v.Lines, Is.Empty);
        }
    }
}
