using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>S3 T40: the album profile (average, variation, development) and its sound in words.</summary>
    public class AlbumProfileTests
    {
        /// <summary>Words that would make a record's sound a fault. Its sound is never one.</summary>
        private static readonly string[] Negative =
        {
            "boring", "dull", "samey", "filler", "weak", "monoton", "bland", "lacks", "lacking", "no identity", "unfocused", "mess",
            "too ", "fault", "problem", "drag", "tedious", "one-note", "all over the place", "confus", "depressing",
        };

        private static void AssertNotNegative(string text)
        {
            foreach (var n in Negative) Assert.That(text.ToLowerInvariant(), Does.Not.Contain(n), "reads as a fault: " + text);
        }

        private static (Career c, CareerState s, int id) Record(params string[] keys)
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, keys.Distinct().ToArray()), ReleaseKind.Album, keys);
            return (c, s, id);
        }

        [Test]
        public void TenMediumSongsFiveQuietAndFiveExplosiveAndABuildAreDifferentRecords()
        {
            var medium = Record(Enumerable.Range(1, 10).Select(i => "m" + i).ToArray());
            var mixed = Record("q1", "x1", "q2", "x2", "q3", "x3", "q4", "x4", "q5", "x5");
            var build = Record(Enumerable.Range(1, 10).Select(i => "b" + i).ToArray());

            var pm = medium.c.AlbumProfileOf(medium.s, medium.id);
            var px = mixed.c.AlbumProfileOf(mixed.s, mixed.id);
            var pb = build.c.AlbumProfileOf(build.s, build.id);

            // The same average energy...
            Assert.That(pm["energy"].Average, Is.EqualTo(5).Within(0.01));
            Assert.That(px["energy"].Average, Is.EqualTo(5).Within(0.5));
            Assert.That(pb["energy"].Average, Is.EqualTo(5).Within(0.01));
            // ...and different variation and development.
            Assert.That(pm["energy"].Variation, Is.EqualTo(0).Within(1e-9));
            Assert.That(px["energy"].Variation, Is.GreaterThan(3.5));
            Assert.That(pb["energy"].Variation, Is.InRange(1.5, 3.5));
            Assert.That(System.Math.Abs(px["energy"].Slope), Is.LessThan(3), "alternating: no real development");
            Assert.That(pb["energy"].Slope, Is.GreaterThan(7));
            Assert.That(pb["energy"].PeakAt, Is.GreaterThan(0.9), "the peak comes at the end");

            var wm = medium.c.AlbumSound(medium.s, medium.id);
            var wx = mixed.c.AlbumSound(mixed.s, mixed.id);
            var wb = build.c.AlbumSound(build.s, build.id);
            Assert.That(wm.Shape, Is.EqualTo(AlbumShape.Steady));
            Assert.That(wx.Shape, Is.EqualTo(AlbumShape.Restless));
            Assert.That(wb.Shape, Is.EqualTo(AlbumShape.Build));
            Assert.That(new[] { wm.Text, wx.Text, wb.Text }.Distinct().Count(), Is.EqualTo(3));
            Assert.That(AlbumWordTemplates.Shape[(int) AlbumShape.Build].Any(wb.Text.Contains), Is.True, wb.Text);
            foreach (var w in new[] { wm, wx, wb }) AssertNotNegative(w.Text);
        }

        [Test]
        public void ASadRecordIsASadRecordAndThatIsNoFault()
        {
            var (c, s, id) = Record("s1", "s2", "s3", "s4", "s5", "s6", "s7", "s8");
            var sound = c.AlbumSound(s, id);
            Assert.That(sound.Moods.First(), Is.EqualTo(AlbumMood.Sad));
            Assert.That(sound.Text.ToLowerInvariant(), Does.Contain("sad"));
            AssertNotNegative(sound.Text);
        }

        [Test]
        public void AnEclecticRecordHasRangeAsItsSound()
        {
            var (c, s, id) = Record("e1", "e2", "e3", "e4", "e5", "e6", "e7", "e8");
            var sound = c.AlbumSound(s, id);
            Assert.That(sound.Shape, Is.EqualTo(AlbumShape.Eclectic));
            Assert.That(AlbumWordTemplates.Shape[(int) AlbumShape.Eclectic].Any(sound.Text.Contains), Is.True, sound.Text);
            AssertNotNegative(sound.Text);
        }

        [Test]
        public void TheOpenerTheSinglesAndTheCloserWeighMore()
        {
            var opener = Record("x1", "q1", "q2", "q3", "q4", "q5", "m1", "m2");
            var middle = Record("q1", "q2", "q3", "x1", "q4", "q5", "m1", "m2");
            double withOpener = opener.c.AlbumProfileOf(opener.s, opener.id)["energy"].Average;
            double inMiddle = middle.c.AlbumProfileOf(middle.s, middle.id)["energy"].Average;
            Assert.That(withOpener, Is.GreaterThan(inMiddle + 0.2));

            // The same track released as a single first weighs like the opener.
            var c = middle.c;
            var s = middle.s;
            int x1 = RecId(s, "x1");
            s = c.ScheduleSingle(s, x1, null, Project(s, middle.id).LastSessionOn.Value.AddDays(14).OnOrAfter(System.DayOfWeek.Friday)).State;
            Assert.That(c.AlbumProfileOf(s, middle.id)["energy"].Average, Is.EqualTo(withOpener).Within(0.15));
        }

        [Test]
        public void TheAverageIsWeightedByTrackLength()
        {
            // A ten-minute complex piece among short simple songs counts for its length.
            var (c, s, id) = Record("k1", "k2", "p1", "k3", "k4");
            var prof = c.AlbumProfileOf(s, id);
            // Minutes 2, 2, 10, 2, 2; the opener and closer weigh 1.5 times their length. Complexity 1, 1, 9, 1, 1.
            double w = 3 + 2 + 10 + 2 + 3;
            double expected = (3 * 1 + 2 * 1 + 10 * 9 + 2 * 1 + 3 * 1) / w;
            Assert.That(prof["complexity"].Average, Is.EqualTo(expected).Within(1e-9));
            Assert.That(prof.Minutes, Is.EqualTo(18).Within(1e-9));
            Assert.That(prof.Tracks, Is.EqualTo(5));
        }

        [Test]
        public void LengthIsPartOfTheSound()
        {
            var punk = Record(Enumerable.Range(1, 16).Select(i => "k" + i).ToArray());
            var prog = Record("p1", "p2", "p3", "p4", "p5");
            var dbl = Record(Enumerable.Range(1, 18).Select(i => "l" + i).ToArray());
            Assert.That(punk.c.AlbumSound(punk.s, punk.id).Length, Is.EqualTo(AlbumLength.ShortSongs));
            Assert.That(prog.c.AlbumSound(prog.s, prog.id).Length, Is.EqualTo(AlbumLength.LongPieces));
            Assert.That(dbl.c.AlbumSound(dbl.s, dbl.id).Length, Is.EqualTo(AlbumLength.Double));
        }

        [Test]
        public void TheSameRecordAlwaysReadsTheSame()
        {
            var a = Record("s1", "s2", "s3", "m1", "m2", "m3", "m4", "m5");
            var b = Record("s1", "s2", "s3", "m1", "m2", "m3", "m4", "m5");
            Assert.That(a.c.AlbumSound(a.s, a.id).Text, Is.EqualTo(b.c.AlbumSound(b.s, b.id).Text));
            Assert.That(a.c.AlbumSound(a.s, a.id).Text, Is.EqualTo(a.c.AlbumSound(CareerState.FromJson(a.s.ToJson()), a.id).Text));
        }

        [Test]
        public void ASecondSadRecordIsWordedDifferentlyFromTheFirst()
        {
            var (c, s, id) = Record("s1", "s2", "s3", "s4", "s5", "s6", "s7", "s8");
            var first = c.AlbumSound(s, id).Text;
            var p = c.StartProject(s, "Second", ReleaseKind.Album);
            s = p.State;
            foreach (var k in new[] { "s8", "s7", "s6", "s5", "s4", "s3", "s2", "s1" }) s = c.AddTrack(s, p.Value.Id, RecId(s, k)).State;
            var second = c.AlbumSound(s, p.Value.Id).Text;
            Assert.That(second, Is.Not.EqualTo(first), "steers away from the band's earlier records' wording");
        }
    }
}
