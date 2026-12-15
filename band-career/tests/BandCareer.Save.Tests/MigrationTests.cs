using System;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Save.Tests
{
    /// <summary>Older state JSON upgrades and loads.</summary>
    public class MigrationTests : SaveTestBase
    {
        private static readonly string[] S2Fields = { "Recordings", "Releases", "Promotions", "Airplay", "FirstSungBackDone" };

        /// <summary>A v1 save from before S2: the state as it was written then, without the S2 fields.</summary>
        private string PreS2Json(bool explicitNulls = false)
        {
            var s = Band();
            s = Career.RequestBooking(s, "punk-pub", Career.BookingDates(s, "punk-pub").First()).State;
            var doc = StateJson.Parse(s.ToJson());
            foreach (var f in S2Fields)
            {
                if (explicitNulls && f != "FirstSungBackDone") doc[f] = JValue.CreateNull();
                else doc.Remove(f);
            }

            foreach (var fans in ((JObject) doc["Fans"]).Properties().Select(p => (JObject) p.Value))
            {
                fans.Remove("ElsewhereDevoted");
                fans.Remove("ElsewhereCasual");
                // S3 fields came later still.
                fans.Remove("Lapsed");
                fans.Remove("ElsewhereLapsed");
                // FANS-devotion (T87) fields came later again.
                foreach (var f in new[] { "Established", "DevotedDormant", "EstablishedDormant", "CasualDormant", "ElsewhereEstablished",
                             "ElsewhereDevotedDormant", "ElsewhereEstablishedDormant", "ElsewhereCasualDormant", "Lost", "ElsewhereLost", "EraAttachment" })
                    fans.Remove(f);
            }

            doc.Remove("Press");
            doc.Remove("Identity");

            doc["Version"] = 1;
            var json = doc.ToString(Formatting.None);
            Assert.That(json, Does.Not.Contain("Recordings\":[").And.Not.Contain("Elsewhere"));
            return json;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void APreS2SaveLoadsWithTheNewFieldsDefaulted(bool explicitNulls)
        {
            var s = StateJson.Read(PreS2Json(explicitNulls));
            Assert.That(s.Version, Is.EqualTo(CareerState.CurrentVersion));
            Assert.That(s.Recordings, Is.Empty);
            Assert.That(s.Releases, Is.Empty);
            Assert.That(s.Promotions, Is.Empty);
            Assert.That(s.Airplay, Is.Empty);
            Assert.That(s.FirstSungBackDone, Is.False);
            Assert.That(s.Fans["punk"].ElsewhereCasual, Is.EqualTo(0));
            Assert.That(s.Fans["punk"].Casual, Is.EqualTo(3000));
            Assert.That(s.Inbox.Count, Is.EqualTo(1), "the booking answer");
            // And the Sim runs on it: days pass up to the booked gig (Mondays run the S2 listening week over the empty lists).
            s = Career.Continue(s).State;
            Assert.That(s.Today.Day, Is.GreaterThan(0));
            Assert.That(Career.GigToday(s), Is.Not.Null);
        }

        [Test]
        public void APreS2SaveFileOpensAndThePlayGoesOn()
        {
            var lib = Library();
            string path;
            using (var save = lib.Create(Band())) path = save.Path;
            string old = PreS2Json();
            using (var db = new SqliteNetSaveDb(path)) db.Execute("UPDATE State SET Json = ?, Version = 1", old);

            using (var save = lib.Open(path, Career))
            {
                Assert.That(save.State.Recordings, Is.Empty);
                var gig = BookAndGoToGigDay(save);
                long gigId = save.StartGig(Plan(gig, "loud", "hook"));
                Play(save, gigId, "loud");
                Play(save, gigId, "hook");
                Assert.That(save.ResolveGig(Career, gigId).Status, Is.EqualTo(GigStatus.Resolved));
            }

            using (var db = new SqliteNetSaveDb(path))
            {
                var json = db.Scalar<string>("SELECT Json FROM State");
                Assert.That(json, Does.Contain("\"Recordings\":[]"), "the next save writes the current shape");
            }
        }

        [Test]
        public void StepsRunInOrderUpToTheTarget()
        {
            // A made-up future: v2 renamed Funds to Cash, v3 split Buzz into Buzz + Hype.
            var migrations = new StateMigrations(3)
                .Add(1, s => { s["Cash"] = s["Funds"]; s.Remove("Funds"); })
                .Add(2, s => { s["Hype"] = (double) s["Buzz"] / 2; s["Buzz"] = (double) s["Buzz"] / 2; });
            var doc = JObject.Parse("{\"Version\":1,\"Funds\":120,\"Buzz\":0.5}");
            Assert.That(migrations.Upgrade(doc), Is.True);
            Assert.That((int) doc["Version"], Is.EqualTo(3));
            Assert.That((int) doc["Cash"], Is.EqualTo(120));
            Assert.That(doc["Funds"], Is.Null);
            Assert.That((double) doc["Hype"], Is.EqualTo(0.25));

            var v2 = JObject.Parse("{\"Version\":2,\"Cash\":5,\"Buzz\":0.2}");
            migrations.Upgrade(v2);
            Assert.That((double) v2["Hype"], Is.EqualTo(0.1).Within(1e-12));
            Assert.That((int) v2["Cash"], Is.EqualTo(5), "only the steps it needs");

            var current = JObject.Parse("{\"Version\":3}");
            Assert.That(migrations.Upgrade(current), Is.False);
        }

        [Test]
        public void AMissingStepOrANewerSaveIsAnError()
        {
            var gap = new StateMigrations(3).Add(2, s => { });
            Assert.Throws<InvalidOperationException>(() => gap.Upgrade(JObject.Parse("{\"Version\":1}")));
            Assert.Throws<SaveTooNewException>(() => gap.Upgrade(JObject.Parse("{\"Version\":4}")));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StateMigrations(2).Add(2, s => { }));
            Assert.That(StateMigrations.VersionOf(JObject.Parse("{}")), Is.EqualTo(1), "no version = 1");
        }

        [Test]
        public void AMigratedStateLoadsThroughTheRealReader()
        {
            // The game's state at a pretend version 2 whose step fills a field from another one.
            var s = Band();
            var doc = StateJson.Parse(s.ToJson());
            doc["Version"] = 1;
            doc["OldName"] = "Renamed Band";
            doc.Remove("BandName");
            var m = new StateMigrations(2).Add(1, d => { d["BandName"] = d["OldName"]; d.Remove("OldName"); });
            var loaded = StateJson.Read(doc.ToString(Formatting.None), m);
            Assert.That(loaded.BandName, Is.EqualTo("Renamed Band"));
            Assert.That(loaded.Version, Is.EqualTo(2));
            Assert.That(loaded.Repertoire.Count, Is.EqualTo(s.Repertoire.Count));
        }

        [Test]
        public void TheCurrentVersionReadsBackExactly()
        {
            var rich = RichState();
            Assert.That(StateJson.Read(StateJson.Write(rich)).ToJson(), Is.EqualTo(rich.ToJson()));
            // Text that looks like a date stays text.
            var s = Band(name: "2024-01-01T00:00:00");
            var doc = StateJson.Parse(s.ToJson());
            Assert.That((string) doc["BandName"], Is.EqualTo("2024-01-01T00:00:00"));
        }
    }
}
