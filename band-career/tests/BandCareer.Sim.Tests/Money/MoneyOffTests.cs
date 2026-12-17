using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// MONEY (12-16, session 2): money buys choices, it never changes who comes, who becomes a fan or who listens. The
    /// EventsOff test career (gigs, a promoted single, an album, a year of Mondays) with every money field stripped must be the
    /// same, byte for byte, as before the money build (T143 promoters, T126/T130 recording levels, T131 promotion channels,
    /// T132 milestones). The run's own choices are the old defaults: a basic studio, the small campaign and a radio pitch.
    /// </summary>
    public class MoneyOffTests
    {
        /// <summary>From band-career-spike e441461 (T142), before session 2 changed anything.</summary>
        private const string BeforeMoneyFingerprint = "b9b3b27f12ca9d86283c5ebc3f9d9ecba63d720f7a503e3a3ce968aa1cd251e8"; // 12-17: a new band's good playing counts double for 6 gigs, fading out by gig 12 (execution.newBandBoost; at 0 the run is the one before, byte for byte). Before that, 12-17: a new band's first 4 gigs are 20-minute sets (tiers.newBandGigs; at 0 the run is the one before, byte for byte).

        /// <summary>Money fields, now and from session 2 on. None of these names is used for anything but money.</summary>
        private static readonly string[] MoneyFields =
        {
            "Funds", "NextMoneyId", "Ledger", "Commitments", "Deal", "PromoSpend", "Income", "Fee", "Costs", "Merch", "Promotions",
            "Studio", "PaidBy", "Producer", "Shortcoming", "RecordingCost", "Milestones",
        };

        internal static string WithoutMoney(CareerState s)
        {
            var doc = JObject.Parse(EventsOffTests.WithoutS4(s));
            Strip(doc);
            // Money news (T132) has its own ids, from the money counter, so it never moves any other message's id.
            if (doc["Inbox"] is JArray inbox)
                foreach (var m in inbox.Where(m => (string) m["Kind"] == "money").ToList()) m.Remove();
            return doc.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static void Strip(JToken t)
        {
            if (t is JObject o)
            {
                foreach (var p in o.Properties().ToList())
                {
                    if (MoneyFields.Contains(p.Name)) p.Remove();
                    else Strip(p.Value);
                }
            }
            else if (t is JArray a)
            {
                foreach (var x in a) Strip(x);
            }
        }

        [Test]
        public void ACareerWithoutItsMoneyIsExactlyWhatItWasBeforeTheMoneyBuild()
        {
            var s = EventsOffTests.Run(AlbumWorld.Career());
            string json = WithoutMoney(s);
            using (var sha = SHA256.Create())
            {
                string hash = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(json)).Select(b => b.ToString("x2")));
                Assert.That(hash, Is.EqualTo(BeforeMoneyFingerprint));
            }
        }
    }
}
