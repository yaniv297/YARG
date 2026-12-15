using System.IO;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Save.Tests
{
    /// <summary>"Your bands": several bands, one file each, opened independently.</summary>
    public class LibraryTests : SaveTestBase
    {
        [Test]
        public void SeveralBandsAreListedWithNameDateAndStatus()
        {
            var lib = Library();
            Assert.That(lib.List(), Is.Empty);

            string a, b, c;
            using (var s = lib.Create(Band(1, "The Firsts"))) a = s.Path;
            using (var s = lib.Create(Band(2, "Second Band!")))
            {
                b = s.Path;
                for (int i = 0; i < 3; i++) s.Run("continue", x => Career.Continue(x));
            }

            using (var s = lib.Create(Band(3, "The Firsts"))) c = s.Path; // same name, its own file

            var list = lib.List();
            Assert.That(list.Count, Is.EqualTo(3));
            Assert.That(list.Select(x => x.Path), Is.Unique);
            Assert.That(list.Select(x => x.BandName), Is.EqualTo(new[] { "The Firsts", "Second Band!", "The Firsts" }), "most recently saved first");
            Assert.That(list.All(x => x.Status == BandSaveStatus.Ready), Is.True);
            var second = list.Single(x => x.Path == b);
            Assert.That(second.Today.Value.Day, Is.EqualTo(21), "three weeks of Continue");
            Assert.That(second.Funds, Is.EqualTo(50000 + 3 * Career.Tuning.Money.DayJobsPerWeek), "three Mondays of day jobs (MONEY T127)");
            Assert.That(Path.GetFileName(b), Does.StartWith("second-band-"));
            Assert.That(Directory.GetFiles(Folder).Where(f => !f.EndsWith(BandLibrary.Extension)), Is.Empty, "no temp files left");
        }

        [Test]
        public void CreatingOrPlayingABandNeverTouchesAnother()
        {
            var lib = Library();
            string a, b;
            using (var s = lib.Create(Band(1, "A"))) a = s.Path;
            using (var s = lib.Create(Band(2, "B"))) b = s.Path;
            var aBytes = Bytes(a);
            var bBytes = Bytes(b);

            string c;
            using (var s = lib.Create(Band(3, "C")))
            {
                c = s.Path;
                var gig = BookAndGoToGigDay(s);
                long gigId = s.StartGig(Plan(gig, "loud"));
                Play(s, gigId, "loud");
                s.ResolveGig(Career, gigId);
            }

            Assert.That(Bytes(a), Is.EqualTo(aBytes));
            Assert.That(Bytes(b), Is.EqualTo(bBytes));

            // Two bands open at once, each with its own state.
            using (var sa = lib.Open(a, Career))
            using (var sc = lib.Open(c, Career))
            {
                Assert.That(sa.State.BandName, Is.EqualTo("A"));
                Assert.That(sc.State.BandName, Is.EqualTo("C"));
                Assert.That(sa.State.Gigs, Is.Empty);
                Assert.That(sc.State.Gigs.Count, Is.EqualTo(1));
                sa.Run("continue", x => Career.Continue(x));
                Assert.That(sc.State.Today.Day, Is.Not.EqualTo(sa.State.Today.Day));
            }

            Assert.That(Bytes(b), Is.EqualTo(bBytes));
        }

        [Test]
        public void ABrokenOrNewerFileIsListedButNeverChanged()
        {
            var lib = Library();
            using (lib.Create(Band(1, "Good"))) { }
            string junk = Path.Combine(Folder, "junk" + BandLibrary.Extension);
            File.WriteAllText(junk, "this is not a database, just some text that is long enough to have a header");

            string newer;
            using (var s = lib.Create(Band(2, "From The Future"))) newer = s.Path;
            using (var db = new SqliteNetSaveDb(newer)) db.Execute("PRAGMA user_version = 99");
            var newerBytes = Bytes(newer);

            var list = lib.List();
            Assert.That(list.Single(x => x.Path == junk).Status, Is.EqualTo(BandSaveStatus.Damaged));
            Assert.That(list.Single(x => x.Path == newer).Status, Is.EqualTo(BandSaveStatus.TooNew));
            Assert.That(list.Single(x => x.BandName == "Good").Status, Is.EqualTo(BandSaveStatus.Ready));

            Assert.Throws<SaveTooNewException>(() => lib.Open(newer, Career));
            Assert.That(Bytes(newer), Is.EqualTo(newerBytes));
        }

        [Test]
        public void ACareerSavedByANewerBuildIsNotOpened()
        {
            var lib = Library();
            string path;
            using (var s = lib.Create(Band())) path = s.Path;
            using (var db = new SqliteNetSaveDb(path))
            {
                var json = StateJson.Parse(db.Scalar<string>("SELECT Json FROM State"));
                json["Version"] = CareerState.CurrentVersion + 1;
                db.Execute("UPDATE State SET Json = ?, Version = ?", json.ToString(Newtonsoft.Json.Formatting.None), CareerState.CurrentVersion + 1);
            }

            Assert.That(lib.List().Single().Status, Is.EqualTo(BandSaveStatus.TooNew));
            Assert.Throws<SaveTooNewException>(() => lib.Open(path, Career));
        }

        [Test]
        public void FileNamesAreSafe()
        {
            Assert.That(BandLibrary.Slug("The Beatles"), Is.EqualTo("the-beatles"));
            Assert.That(BandLibrary.Slug("  AC/DC  "), Is.EqualTo("ac-dc"));
            Assert.That(BandLibrary.Slug("Sigur Rós"), Is.EqualTo("sigur-r-s"));
            Assert.That(BandLibrary.Slug("../.."), Is.EqualTo("band"));
            Assert.That(BandLibrary.Slug(new string('x', 100)).Length, Is.EqualTo(40));
        }
    }
}
