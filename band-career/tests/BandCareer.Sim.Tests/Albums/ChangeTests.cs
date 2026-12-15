using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S3 T46: fans and change (specs/S3-albums.md "Fans, change and the next album"). A punk band known for its loud raw
    /// songs puts out a quiet sad song (s1): far from what its fans know it for.
    /// </summary>
    public class ChangeTests
    {
        private static string[] Keys(string prefix, int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => prefix + i).ToArray();

        private static Career NewCareer(double punkTolerance = 1, Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            t.Release.RadioUnpitchedFactor = 0;
            tweak?.Invoke(t);
            var c = new Career(Build(t));
            c.World.Scene("punk").ChangeTolerance = punkTolerance;
            return c;
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks, List<ListeningEvent> events = null)
        {
            for (int i = 0; i < weeks; i++)
            {
                var o = c.Continue(s);
                events?.AddRange(o.Value.Events);
                s = o.State;
            }

            return s;
        }

        /// <summary>Known for a punk EP among 3000 punk fans, eight weeks on.</summary>
        private static CareerState Known(Career c)
        {
            var s = Band(c, Keys("k", 1, 6).Concat(new[] { "s1", "s2" }).ToArray());
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 2400, Devoted = 600 };
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.EP, "Loud Tape", Keys("k", 1, 4));
            return Weeks(c, s, 8);
        }

        private static (CareerState s, int id) Single(Career c, CareerState s, string key)
        {
            var rec = c.RecordSingle(s, key);
            s = rec.State;
            int id = rec.Value.Recordings[0].Id;
            return (c.ScheduleSingle(s, id, null, c.EarliestRelease(s, id)).State, id);
        }

        private static int Lapsed(CareerState s) => s.Fans.Values.Sum(f => f.Lapsed + f.ElsewhereLapsed);

        [Test]
        public void AReleaseFarFromThePublicIdentityLosesSomeLowToleranceFansAndKeepsTheRest()
        {
            var lapsed = new Dictionary<double, int>();
            foreach (double tolerance in new[] { 0.4, 1.0, 3.0 })
            {
                var c = NewCareer(tolerance);
                var s = Known(c);
                Assert.That(Lapsed(s), Is.EqualTo(0));
                int before = s.Fans["punk"].Everywhere;
                int devoted = s.Fans["punk"].Devoted;
                (s, _) = Single(c, s, "s1");
                s = Weeks(c, s, 8);
                lapsed[tolerance] = Lapsed(s);
                Assert.That(lapsed[tolerance], Is.LessThanOrEqualTo(before * Math.Min(1, c.Tuning.Album.Change.LowShare / tolerance)), "only low-tolerance fans lapse");
                // FANS T91: one divisive release rarely costs devoted fans; they're the most resilient.
                Assert.That(s.Fans["punk"].Devoted + s.Fans["punk"].DevotedDormant, Is.GreaterThanOrEqualTo((int) (0.97 * devoted)), "devoted fans (nearly all) stay over one change");
                Assert.That(s.Fans["punk"].Everywhere, Is.GreaterThan(before / 2), "most fans stay");
            }

            TestContext.Out.WriteLine("lapsed by punk tolerance: " + string.Join(", ", lapsed.Select(kv => kv.Key + " -> " + kv.Value)));
            Assert.That(lapsed[1.0], Is.GreaterThan(0), "a typical scene loses some fans over a change of sound");
            Assert.That(lapsed[0.4], Is.GreaterThan(lapsed[1.0]), "a scene that hates change loses more");
            Assert.That(lapsed[3.0], Is.LessThan(lapsed[1.0]), "a scene that loves it keeps more");

            // More of the same loses nobody.
            var same = NewCareer();
            var t = Known(same);
            (t, _) = Single(same, t, "k5");
            t = Weeks(same, t, 8);
            Assert.That(Lapsed(t), Is.EqualTo(0));
        }

        [Test]
        public void DevotedFansAreTheMostResilientAndOnlySeveralChangesInARowWearThemDown()
        {
            // FANS T91. Known for a punk EP, with six songs far from it ready.
            var c = NewCareer(0.4);
            var s = Band(c, Keys("k", 1, 6).Concat(Keys("s", 1, 6)).ToArray());
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 2400, Devoted = 600 };
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.EP, "Loud Tape", Keys("k", 1, 4));
            s = Weeks(c, s, 8);
            int casual0 = s.Fans["punk"].Casual + s.Fans["punk"].ElsewhereCasual, devoted0 = s.Fans["punk"].AllDevoted;
            (s, _) = Single(c, s, "s1");
            s = Weeks(c, s, 10);
            var f = s.Fans["punk"];
            double casualLost = 1 - (f.Casual + f.ElsewhereCasual + f.CasualDormant + f.ElsewhereCasualDormant) / (double) casual0;
            double devotedLostOnce = 1 - f.AllDevoted / (double) devoted0;
            Assert.That(casualLost, Is.GreaterThan(0), "a scene that hates change loses some casual fans");
            Assert.That(devotedLostOnce, Is.LessThan(casualLost / 3), "devoted fans drift far less than casual ones");

            foreach (var key in new[] { "s2", "s3", "s4", "s5" })
            {
                (s, _) = Single(c, s, key);
                s = Weeks(c, s, 10);
            }

            double devotedLostMany = 1 - s.Fans["punk"].AllDevoted / (double) devoted0;
            TestContext.WriteLine($"casual lost {casualLost:P0}; devoted lost after one change {devotedLostOnce:P1}, after five {devotedLostMany:P1}");
            Assert.That(devotedLostMany, Is.GreaterThan(devotedLostOnce), "sustained change can erode devotion");
            Assert.That(s.Fans["punk"].EraAttachment.Values.All(v => v <= s.Fans["punk"].Everywhere), Is.True, "era counts never exceed the fans there are");
        }

        [Test]
        public void ASongALittleOffTheBandsUsualSoundLosesNobody()
        {
            // T49: one song varies more than a record does; a plain mid-tempo song (m1) from a loud raw band is ordinary
            // variety, not a change of sound. Only a song well away from it (s1, quiet and sad) is felt.
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 4).Concat(new[] { "m1" }).ToArray());
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 2400, Devoted = 600 };
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.EP, "Loud Tape", Keys("k", 1, 4));
            s = Weeks(c, s, 8);
            (s, _) = Single(c, s, "m1");
            s = Weeks(c, s, 8);
            Assert.That(Lapsed(s), Is.EqualTo(0));
        }

        [Test]
        public void AnAlbumInTheBandsSoundLosesNobodyThroughItsOddTracks()
        {
            // T49: an album's tracks are heard as part of the record. Two odd tracks among six in the band's sound are variety
            // on a record that sounds like the band, so nobody drifts away over them.
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 10).Concat(new[] { "e1", "e8" }).ToArray());
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 2400, Devoted = 600 };
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.EP, "Loud Tape", Keys("k", 1, 4));
            s = Weeks(c, s, 8);
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud Record", Keys("k", 5, 10).Concat(new[] { "e1", "e8" }).ToArray());
            s = Weeks(c, s, 12);
            Assert.That(Lapsed(s), Is.EqualTo(0));
        }

        [Test]
        public void LapsedFansCanReturnWithALaterReleaseAndArentCountedAsNewFans()
        {
            var c = NewCareer(0.4);
            var s = Known(c);
            (s, _) = Single(c, s, "s1");
            s = Weeks(c, s, 8);
            int lapsedBefore = Lapsed(s);
            Assert.That(lapsedBefore, Is.GreaterThan(0));

            int fansBefore = s.Fans.Values.Sum(f => f.Everywhere);
            long wonBefore = s.Recordings.Sum(r => (long) r.FansWon) + s.Releases.Where(r => r.Album != null).Sum(r => (long) r.Album.FansWon);
            var events = new List<ListeningEvent>();
            (s, _) = Single(c, s, "k5");
            s = Weeks(c, s, 10, events);
            int returned = events.Where(e => e.Kind == ListeningEventKind.FansReturned).Sum(e => e.Listens);
            int newlyLapsed = events.Where(e => e.Kind == ListeningEventKind.FansLapsed).Sum(e => e.Listens);
            long won = s.Recordings.Sum(r => (long) r.FansWon) + s.Releases.Where(r => r.Album != null).Sum(r => (long) r.Album.FansWon) - wonBefore;

            TestContext.Out.WriteLine($"lapsed {lapsedBefore}, came back {returned}, newly lapsed {newlyLapsed}, won {won}");
            Assert.That(returned, Is.GreaterThan(0), "a later release wins some of them back");
            Assert.That(Lapsed(s), Is.EqualTo(lapsedBefore - returned + newlyLapsed));
            Assert.That(s.Fans.Values.Sum(f => f.Everywhere), Is.EqualTo(fansBefore + won + returned - newlyLapsed), "returning fans are not new fans");
        }

        [Test]
        public void RecentAlbumSongsGoDownALittleBetterLiveForAFewMonths()
        {
            var c = NewCareer(tweak: t => t.Reception.ReactionNoise = 0);
            var s = Band(c, Keys("k", 1, 9));
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 1000 };
            int id;
            (s, id) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            var album = s.Releases.Single(r => r.Id == id);
            album.Album.In("punk").FansHeard = s.Fans["punk"].Everywhere;

            var crowd = new Crowd { VenueId = "punk-pub", Capacity = 500 };
            crowd.Segments.Add(new CrowdSegment { SceneId = "punk", Group = CrowdGroup.Casual, Count = 100 });
            double React(CareerState x, string key) =>
                Reception.React(c.World, x, crowd, new SongPerformance { SongKey = key, Outcome = SlotOutcome.Performed, Percent = 0.9 }, 3).Reaction;

            // The same band with the album long out (the same day, so nothing else differs).
            var old = s.Clone();
            old.Releases.Single(r => r.Id == id).Date = s.Today.AddDays(-30 * (c.Tuning.Album.RecentLiveMonths + 2));

            double warmer = React(s, "k1") - React(old, "k1");
            TestContext.Out.WriteLine($"recent album song live: +{warmer:0.000}");
            Assert.That(warmer, Is.GreaterThan(0), "fans who heard the new album take its songs a little warmer");
            Assert.That(warmer, Is.LessThanOrEqualTo(c.Tuning.Album.RecentLiveBonus + 1e-9), "a little");
            Assert.That(React(s, "k9"), Is.EqualTo(React(old, "k9")), "leaving the album's songs out costs nothing");

            // It fades: halfway through the months, about half.
            var half = s.Clone();
            half.Releases.Single(r => r.Id == id).Date = s.Today.AddDays(-(int) (30.44 * c.Tuning.Album.RecentLiveMonths / 2));
            double halfway = React(half, "k1") - React(old, "k1");
            Assert.That(halfway, Is.GreaterThan(0).And.LessThan(warmer));
        }

        [Test]
        public void ALovedAlbumRaisesAnticipationForTheNext()
        {
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 16));
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 3000 };
            int first;
            (s, first) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            s = Weeks(c, s, 6);

            CareerState With(double committedShare)
            {
                var x = s.Clone();
                foreach (var a in x.Releases.Single(r => r.Id == first).Album.Scenes.Values)
                    a.CommittedEver = committedShare * (a.FansHeard + a.PublicHeard);
                return x;
            }

            double FirstWeekFans(CareerState x)
            {
                int second;
                (x, second) = IdentityTests.Out(c, x, ReleaseKind.Album, "Loud Two", Keys("k", 9, 16));
                return x.Releases.Single(r => r.Id == second).Album.Scenes.Values.Sum(a => a.FansHeard);
            }

            double loved = FirstWeekFans(With(0.8)), shrugged = FirstWeekFans(With(0.05));
            TestContext.Out.WriteLine($"fans trying the next album in its first week: after a loved one {loved:0}, after a shrug {shrugged:0}");
            Assert.That(loved, Is.GreaterThan(shrugged * 1.1), "more of the following tries the next record early");
        }
    }
}
