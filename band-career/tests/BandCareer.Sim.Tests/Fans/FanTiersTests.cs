using System.Collections.Generic;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>FANS-devotion T87: three tiers, engaged and dormant, alienated and lost, overlapping era attachment.</summary>
    public class FanTiersTests
    {
        private static SceneFans Sample() => new SceneFans
        {
            Casual = 100, Established = 40, Devoted = 10, CasualDormant = 30, EstablishedDormant = 8, DevotedDormant = 2,
            ElsewhereCasual = 500, ElsewhereEstablished = 120, ElsewhereDevoted = 25,
            ElsewhereCasualDormant = 90, ElsewhereEstablishedDormant = 20, ElsewhereDevotedDormant = 5,
            Lapsed = 15, ElsewhereLapsed = 40, Lost = 70, ElsewhereLost = 300,
            EraAttachment = new Dictionary<int, int> { [1] = 600, [2] = 500 },
        };

        [Test]
        public void TotalsCountEveryTierEngagedAndDormantButNotAlienatedOrLost()
        {
            var f = Sample();
            Assert.That(f.Total, Is.EqualTo(100 + 40 + 10 + 30 + 8 + 2), "London: the ones who can come to gigs");
            Assert.That(f.ElsewhereTotal, Is.EqualTo(500 + 120 + 25 + 90 + 20 + 5));
            Assert.That(f.Everywhere, Is.EqualTo(f.Total + f.ElsewhereTotal));
            Assert.That(f.AllDevoted, Is.EqualTo(10 + 2 + 25 + 5));
            Assert.That(f.AllEstablished, Is.EqualTo(40 + 8 + 120 + 20));
            Assert.That(f.AllDormant, Is.EqualTo(30 + 8 + 2 + 90 + 20 + 5));
        }

        [Test]
        public void OverlappingEraCountsNeverInflateTheNumberOfFans()
        {
            var f = Sample();
            int before = f.Everywhere;
            f.EraAttachment[3] = 900; // more fans love the new era than a single total would allow if they were added up
            Assert.That(f.Everywhere, Is.EqualTo(before));
        }

        [Test]
        public void TheOldTwoTierFieldsStillMeanLondonsEngagedCasualAndDevotedFans()
        {
            var f = new SceneFans { Casual = 300, Devoted = 30 };
            Assert.That(f.Total, Is.EqualTo(330));
            Assert.That(f.Everywhere, Is.EqualTo(330));
        }
    }
}
