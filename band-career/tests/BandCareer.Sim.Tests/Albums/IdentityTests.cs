using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S3 T45: identities and eras (specs/S3-albums.md "Identities and eras"). The punk songs (k) are loud and raw, the q
    /// songs very quiet, and the m and l songs sit in the middle of everything: three clearly different sounds.
    /// </summary>
    public class IdentityTests
    {
        private static string[] Keys(string prefix, int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => prefix + i).ToArray();

        private static Career NewCareer(Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            tweak?.Invoke(t);
            return new Career(Build(t));
        }

        private static void NoLuck(Tuning t)
        {
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            t.Release.RadioUnpitchedFactor = 0;
        }

        /// <summary>Records an EP or album, puts it out as soon as it can and continues until a Monday has seen it.</summary>
        internal static (CareerState s, int id) Out(Career c, CareerState s, ReleaseKind format, string title, params string[] keys)
        {
            var start = c.StartProject(s, title, format);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var day = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(c.Tuning.Release.MinDaysToRelease);
            var fin = c.FinalizeProject(s, start.Value.Id, day);
            s = fin.State;
            for (int i = 0; i < 10 && !Seen(s, fin.Value.Id); i++) s = c.Continue(s).State;
            Assert.That(Seen(s, fin.Value.Id), Is.True, title + " is out and placed");
            return (s, fin.Value.Id);
        }

        private static bool Seen(CareerState s, int releaseId) =>
            s.Identity.Eras.Any(e => e.Releases.Contains(releaseId) || e.Departures.Contains(releaseId)) || s.Identity.Pending.Contains(releaseId);

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        private static Dictionary<string, double> SongSound(Career c, string key) =>
            AttributeIds.ToDictionary(a => a, a => c.World.Songs.Profile(Song(key))[a]);

        private static double Distance(IReadOnlyDictionary<string, double> a, IReadOnlyDictionary<string, double> b) =>
            Math.Sqrt(a.Keys.Where(b.ContainsKey).Average(k => (a[k] - b[k]) * (a[k] - b[k])));

        [Test]
        public void OneAcousticEpBetweenTwoSimilarAlbumsDoesntStartAnEraTwoAlbumsInANewSoundDo()
        {
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 16).Concat(Keys("q", 1, 4)).Concat(Keys("m", 1, 8)).Concat(Keys("l", 1, 8)).ToArray());
            int a1, ep, a2, m1, m2;
            (s, a1) = Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            (s, ep) = Out(c, s, ReleaseKind.EP, "Quiet Turn", Keys("q", 1, 4));
            Assert.That(s.Identity.Pending, Is.EqualTo(new[] { ep }), "waiting to see if the change holds");
            (s, a2) = Out(c, s, ReleaseKind.Album, "Loud Two", Keys("k", 9, 16));

            Assert.That(s.Identity.Eras, Has.Count.EqualTo(1));
            Assert.That(s.Identity.Eras[0].Releases, Is.EqualTo(new[] { a1, a2 }));
            Assert.That(s.Identity.Eras[0].Departures, Is.EqualTo(new[] { ep }), "the EP was a temporary departure");
            Assert.That(s.Identity.Pending, Is.Empty);

            (s, m1) = Out(c, s, ReleaseKind.Album, "Middle One", Keys("m", 1, 8));
            Assert.That(s.Identity.Eras, Has.Count.EqualTo(1), "one album in a new sound is not an era yet");
            Assert.That(s.Identity.Pending, Is.EqualTo(new[] { m1 }));
            var before = s;
            (s, m2) = Out(c, s, ReleaseKind.Album, "Middle Two", Keys("l", 1, 8));

            Assert.That(s.Identity.Eras, Has.Count.EqualTo(2), "two albums in a sustained new sound start an era");
            var era = s.Identity.Eras[1];
            Assert.That(era.Releases, Is.EqualTo(new[] { m1, m2 }), "recognised in hindsight: the first record of the change joins it");
            Assert.That(era.Start, Is.EqualTo(s.Releases.Single(r => r.Id == m1).Date));
            Assert.That(s.Identity.Eras[0].End, Is.EqualTo(era.Start));
            Assert.That(era.End, Is.Null);
            Assert.That(era.Name, Does.Contain("Middle One"), "named after its defining record");
            Assert.That(before.Identity.Eras[0].Name, Does.Contain("Loud One"));
        }

        [Test]
        public void AnOddSingleDuringAChangeDoesntUndoIt()
        {
            // T49: a band moving to a new sound puts out an odd single between the two new albums. The single is a one-off;
            // the change keeps waiting and the second album makes it an era.
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 8).Concat(Keys("m", 1, 8)).Concat(Keys("l", 1, 8)).Concat(new[] { "h1" }).ToArray());
            int m1, m2;
            (s, _) = Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            (s, m1) = Out(c, s, ReleaseKind.Album, "Middle One", Keys("m", 1, 8));
            var rec = c.RecordSingle(s, "h1");
            s = rec.State;
            int single = rec.Value.Recordings[0].Id;
            s = c.ScheduleSingle(s, single, null, c.EarliestRelease(s, single)).State;
            for (int i = 0; i < 6; i++) s = c.Continue(s).State;
            Assert.That(s.Identity.Pending, Does.Contain(m1), "the change is still waiting");
            (s, m2) = Out(c, s, ReleaseKind.Album, "Middle Two", Keys("l", 1, 8));
            Assert.That(s.Identity.Eras, Has.Count.EqualTo(2), "two albums in the new sound start an era");
            Assert.That(s.Identity.Eras[1].Releases, Does.Contain(m1).And.Contain(m2));
        }

        [Test]
        public void EarlySinglesDontMakeTheFirstRecordAChange()
        {
            // T49: a band that put out a few singles before its first record was still finding its sound. The first record
            // joins the first era (and from then on the era sounds like its records), so two albums in the band's sound are
            // one era, not a new one.
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 16).Concat(new[] { "s1" }).ToArray());
            var rec = c.RecordSingle(s, "s1");
            s = rec.State;
            int single = rec.Value.Recordings[0].Id;
            s = c.ScheduleSingle(s, single, null, c.EarliestRelease(s, single)).State;
            for (int i = 0; i < 6; i++) s = c.Continue(s).State;
            Assert.That(s.Identity.Eras, Has.Count.EqualTo(1), "the first single starts the first era");
            int a1, a2;
            (s, a1) = Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            Assert.That(s.Identity.Pending, Is.Empty, "the first record isn't a change from a single");
            (s, a2) = Out(c, s, ReleaseKind.Album, "Loud Two", Keys("k", 9, 16));
            Assert.That(s.Identity.Eras, Has.Count.EqualTo(1));
            Assert.That(s.Identity.Eras[0].Releases, Does.Contain(a1).And.Contain(a2));
            Assert.That(s.Identity.Eras[0].Departures, Is.Empty);
        }

        [Test]
        public void ARenamedEraKeepsThePlayersName()
        {
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 16).Concat(Keys("m", 1, 8)).Concat(Keys("l", 1, 8)).ToArray());
            (s, _) = Out(c, s, ReleaseKind.EP, "Garage Tape", Keys("k", 1, 4));
            Assert.Throws<ArgumentException>(() => c.RenameEra(s, s.Identity.Eras[0].Id, "  "));
            s = c.RenameEra(s, s.Identity.Eras[0].Id, "the garage years").State;
            (s, _) = Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 5, 12));
            Assert.That(s.Identity.Eras.Single().Name, Is.EqualTo("the garage years"), "an album joining it doesn't rename it");
            Assert.That(s.Identity.Eras.Single().Renamed, Is.True);

            (s, _) = Out(c, s, ReleaseKind.Album, "Middle One", Keys("m", 1, 8));
            (s, _) = Out(c, s, ReleaseKind.Album, "Middle Two", Keys("l", 1, 8));
            Assert.That(s.Identity.Eras[0].Name, Is.EqualTo("the garage years"));
            Assert.That(s.Identity.Eras[1].Name, Does.Contain("Middle One"), "a new era gets an automatic name");
            Assert.That(s.Identity.Eras[1].Renamed, Is.False);
        }

        [Test]
        public void AFailedExperimentBarelyMovesPublicIdentityAWidelyHeardOneMovesItClearly()
        {
            var c = NewCareer(NoLuck);
            var s = Band(c, Keys("k", 1, 4).Concat(new[] { "s1" }).ToArray());
            s.Fans["punk"] = new SceneFans { Casual = 3000 };
            (s, _) = Out(c, s, ReleaseKind.EP, "Loud Tape", Keys("k", 1, 4));
            s = Weeks(c, s, 8);
            var folk = SongSound(c, "s1");
            double d0 = Distance(s.Identity.Public, folk);
            Assert.That(d0, Is.GreaterThan(2), "known for loud raw songs");

            var rec = c.RecordSingle(s, "s1");
            s = rec.State;
            int id = rec.Value.Recordings[0].Id;
            s = c.ScheduleSingle(s, id, null, c.EarliestRelease(s, id)).State;
            var wide = s;
            for (int i = 0; i < 3; i++) wide = c.Promote(wide, id, PromotionKind.CampaignBig).State;

            s = Weeks(c, s, 14);
            wide = Weeks(c, wide, 14);
            double failed = d0 - Distance(s.Identity.Public, folk);
            double heard = d0 - Distance(wide.Identity.Public, folk);
            TestContext.Out.WriteLine($"public identity moved toward the folk single: failed {failed:0.000}, widely heard {heard:0.000} (from {d0:0.00})");
            Assert.That(failed, Is.LessThan(0.15 * d0), "few people took to it: it barely moves");
            Assert.That(heard, Is.GreaterThan(2 * failed + 0.1), "a widely heard one moves it clearly");
        }

        [Test]
        public void TheCurrentDirectionFollowsTheLatestWorkAtOnceWhilePublicIdentityLags()
        {
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 8).Concat(Keys("m", 1, 8)).ToArray());
            s.Fans["punk"] = new SceneFans { Casual = 3000 };
            (s, _) = Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            s = Weeks(c, s, 8);
            (s, _) = Out(c, s, ReleaseKind.Album, "Middle One", Keys("m", 1, 8));
            var view = c.IdentityOf(s);
            var middle = SongSound(c, "m1");
            Assert.That(Distance(view.Direction, middle), Is.LessThan(0.3), "what the band makes now");
            Assert.That(Distance(view.Public, middle), Is.GreaterThan(1), "what people still know it for");
            Assert.That(view.Gap, Is.GreaterThan(1));
        }

        [Test]
        public void IdentityStateRidesInTheSave()
        {
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 4).ToArray());
            (s, _) = Out(c, s, ReleaseKind.EP, "Loud Tape", Keys("k", 1, 4));
            Assert.That(s.Identity.Public, Is.Not.Empty);
            var back = CareerState.FromJson(s.ToJson());
            Assert.That(back.ToJson(), Is.EqualTo(s.ToJson()));
            Assert.That(s.Clone().ToJson(), Is.EqualTo(s.ToJson()));
        }
    }
}
