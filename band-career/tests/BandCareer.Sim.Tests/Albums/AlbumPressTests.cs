using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>S3 T43: publications and reviews (specs/S3-albums.md "Publications and reviews"), with AlbumWorld's five test publications.</summary>
    public class AlbumPressTests
    {
        private static string[] Keys(string prefix, int n) => Enumerable.Range(1, n).Select(i => prefix + i).ToArray();

        private static Career NewCareer(Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            tweak?.Invoke(t);
            return new Career(Build(t, Publications()));
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        /// <summary>A band with these fans in every scene (0 = an unknown band), seeded.</summary>
        private static CareerState Known(Career c, ulong seed, int fansPerScene, params string[] keys)
        {
            var s = Band(c, keys);
            s.Seed = seed;
            s.Fans.Clear();
            if (fansPerScene > 0)
                foreach (var sc in c.World.Scenes)
                    s.Fans[sc.Id] = new SceneFans { Casual = fansPerScene };
            return s;
        }

        private static (CareerState s, Release album) Record(Career c, CareerState s, params string[] keys)
        {
            var start = c.StartProject(s, "Test Record", ReleaseKind.Album);
            s = AlbumWorld.Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var day = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(c.Tuning.Release.MinDaysToRelease);
            var fin = c.FinalizeProject(s, start.Value.Id, day);
            return (fin.State, fin.Value);
        }

        /// <summary>Records and releases an album, then plays on for some weeks.</summary>
        private static (CareerState s, Release album) Out(Career c, CareerState s, int weeks, params string[] keys)
        {
            var (t, album) = Record(c, s, keys);
            return (Weeks(c, t, weeks), album);
        }

        // ---- critical attention ----

        [Test]
        public void AnObscureBandsDebutCanGetNoReviewsAndAKnownBandsAlbumGetsSeveral()
        {
            var c = NewCareer();
            var keys = Keys("m", 8);
            int unreviewed = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var (s, album) = Out(c, Known(c, seed, 0, keys), 6, keys);
                if (c.Reviews(s, album.Id).Attention == 0) unreviewed++;
            }

            Assert.That(unreviewed, Is.GreaterThan(0), "an obscure debut can come and go without a single review");

            for (ulong seed = 1; seed <= 5; seed++)
            {
                var (s, album) = Out(c, Known(c, seed, 30000, keys), 6, keys);
                Assert.That(c.Reviews(s, album.Id).Attention, Is.GreaterThanOrEqualTo(3), "a band people know gets reviewed widely, seed " + seed);
            }
        }

        [Test]
        public void TwoPublicationsCanDisagreeOnOneRecord()
        {
            var c = NewCareer();
            var keys = Keys("k", 8);
            double widest = 0;
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var (s, album) = Out(c, Known(c, seed, 30000, keys), 4, keys);
                var reviews = c.Reviews(s, album.Id).Reviews;
                var zine = reviews.FirstOrDefault(r => r.PublicationId == "punk-zine");
                var journal = reviews.FirstOrDefault(r => r.PublicationId == "folk-journal");
                if (zine != null && journal != null) widest = Math.Max(widest, zine.Verdict - journal.Verdict);
            }

            Assert.That(widest, Is.GreaterThan(0.3), "the punk zine and the folk journal hear a loud punk record very differently");
        }

        [Test]
        public void APublicationWithSeveralScenesEarsHearsEachTrackWithAllOfThem()
        {
            // T49: a magazine that listens with pop, punk and folk ears is one listener. A record of three punk, three sad and
            // two happy songs isn't the best of three records to it: each song is weighed by all its ears at once. Taste only,
            // the records' resonance held at zero.
            var c = NewCareer(t => t.Album.Resonance.Small = t.Album.Resonance.Medium = t.Album.Resonance.Large = 0);
            var mixed = Keys("k", 3).Concat(Keys("s", 3)).Concat(Keys("h", 2)).ToArray();
            var band = Known(c, 1, 3000, Keys("k", 8).Concat(Keys("s", 8)).Concat(Keys("h", 8)).Distinct().ToArray());
            double Taste(string pub, params string[] keys)
            {
                var (st, rel) = Record(c, band, keys);
                return c.ReviewChance(st, rel.Id, pub).Taste;
            }

            double best = new[] { Taste("big-mag", Keys("k", 8)), Taste("big-mag", Keys("s", 8)), Taste("big-mag", Keys("h", 8)) }.Max();
            double mix = Taste("big-mag", mixed);
            TestContext.Out.WriteLine($"big magazine: best whole record {best:0.000}, mixed record {mix:0.000}");
            Assert.That(mix, Is.LessThan(best + 0.05), "no better than the record that suits it best");

            // A one-scene publication still hears the songs for its ears, and likes its own kind of record better.
            Assert.That(Taste("folk-journal", mixed), Is.LessThan(Taste("folk-journal", Keys("s", 8))));
        }

        [Test]
        public void AttentionAndAcclaimAreKeptApart()
        {
            var c = NewCareer();
            var keys = Keys("k", 8);
            var (s, album) = Out(c, Known(c, 3, 30000, keys), 4, keys);
            var press = c.Reviews(s, album.Id);
            Assert.That(press.Attention, Is.EqualTo(press.Reviews.Count));
            Assert.That(press.Acclaim, Is.Not.Null);
            Assert.That(s.Releases.Single(r => r.Id == album.Id).Standing.Reception, Is.EqualTo(press.Acclaim), "the original reception is the acclaim");

            var (quiet, unknown) = Out(c, Known(c, 3, 0, keys), 4, keys);
            var none = c.Reviews(quiet, unknown.Id);
            if (none.Attention == 0) Assert.That(none.Acclaim, Is.Null, "no reviews: no acclaim either way, not a bad one");
        }

        [Test]
        public void AChampionIsLikelierToReviewTheNextRecord()
        {
            var c = NewCareer();
            var keys = Keys("k", 8);
            var (s, album) = Record(c, Known(c, 5, 300, keys), keys);
            var plain = c.ReviewChance(s, album.Id, "big-mag");
            var champ = s.Clone();
            champ.Press["big-mag"] = new PublicationMemory { Champion = true, ChampionSince = champ.Today, LastImpression = 0.9 };
            Assert.That(c.ReviewChance(champ, album.Id, "big-mag").Chance, Is.GreaterThan(plain.Chance + 0.05));

            // And in play: whoever champions the debut reviews the follow-up more often than a publication that didn't.
            int championReviews = 0, champions = 0;
            for (ulong seed = 1; seed <= 15; seed++)
            {
                var band = Known(c, seed, 400, keys.Concat(Keys("l", 8)).ToArray());
                var (t, first) = Out(c, band, 8, keys);
                var champs = t.Press.Where(kv => kv.Value.Champion).Select(kv => kv.Key).ToList();
                if (champs.Count == 0) continue;
                var (pre, second) = Record(c, t, Keys("l", 8));
                var u = Weeks(c, pre, 8);
                foreach (var id in champs)
                {
                    champions++;
                    if (u.Press[id].Reviews.Any(r => r.ReleaseId == second.Id)) championReviews++;
                    Assert.That(c.ReviewChance(pre, second.Id, id).Chance, Is.GreaterThan(c.ReviewChance(Forget(pre, id), second.Id, id).Chance));
                }
            }

            Assert.That(champions, Is.GreaterThan(0), "someone championed an early record");
            Assert.That(championReviews, Is.GreaterThan(0));
        }

        private static CareerState Forget(CareerState s, string pub)
        {
            var x = s.Clone();
            x.Press.Remove(pub);
            return x;
        }

        // ---- acclaim ----

        [Test]
        public void AGreatPunkPopOrFolkRecordCanGetTopReviews()
        {
            // Song luck turned down: these are records each scene's own press should love.
            var c = NewCareer(t => t.Release.ResonanceSpread = 0.3);
            foreach (var (pub, keys) in new[] { ("punk-zine", Keys("k", 8)), ("pop-site", Keys("h", 8)), ("folk-journal", Keys("s", 8)) })
            {
                double best = 0;
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    var (s, album) = Out(c, Known(c, seed, 30000, keys), 4, keys);
                    var r = c.Reviews(s, album.Id).Reviews.FirstOrDefault(x => x.PublicationId == pub);
                    if (r != null) best = Math.Max(best, r.Verdict);
                }

                Assert.That(best, Is.GreaterThanOrEqualTo(c.Tuning.Album.Press.Bands[0]), pub + " can rave about a great record in its scene");
            }
        }

        [Test]
        public void ReviewsReadAsWordsAndVary()
        {
            var c = NewCareer();
            var keys = Keys("k", 8);
            var lines = new List<string>();
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var (s, album) = Out(c, Known(c, seed, 30000, keys), 4, keys);
                var press = c.Reviews(s, album.Id);
                foreach (var r in press.Reviews)
                {
                    Assert.That(r.Line, Is.Not.Empty);
                    Assert.That(r.Line, Does.Not.Contain("{"), "every placeholder is filled");
                    Assert.That(r.Name, Is.Not.Empty);
                    Assert.That(Enum.IsDefined(typeof(VerdictBand), r.Band), Is.True);
                }

                Assert.That(press.Reviews.Select(r => r.Line).Distinct().Count(), Is.EqualTo(press.Reviews.Count), "no two reviews of one record share a line");
                lines.AddRange(press.Reviews.Select(r => r.Line));
            }

            Assert.That(lines.Distinct().Count(), Is.GreaterThan(lines.Count / 2), "lines vary across records");
        }

        [Test]
        public void APublicationUsesItsOwnLinesFirstAndNoOtherPublicationBorrowsThem()
        {
            // Two fan-style publications share the fan pool; only the zine has lines of its own.
            var pubs = Publications();
            var zine = pubs.First(p => p.Id == "punk-zine");
            foreach (var b in Enum.GetNames(typeof(VerdictBand)))
                zine.Lines[b.ToLowerInvariant()] = new[] { "Zine says {record} is " + b.ToLowerInvariant() + ".", "Zine again: {song} on " + b.ToLowerInvariant() + " form." };
            var c = new Career(Build(new Tuning(), pubs));
            var keys = Keys("k", 8);
            int own = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var (s, album) = Out(c, Known(c, seed, 30000, keys), 4, keys);
                foreach (var r in c.Reviews(s, album.Id).Reviews)
                {
                    if (r.PublicationId == "punk-zine" && r.Line.StartsWith("Zine")) own++;
                    if (r.PublicationId != "punk-zine") Assert.That(r.Line, Does.Not.StartWith("Zine"), r.PublicationId + " borrowed the zine's line");
                }
            }

            Assert.That(own, Is.GreaterThan(0), "the zine reviewed in its own voice");
        }

        // ---- memory ----

        [Test]
        public void AChampionCanSourWhenTheBandMovesAwayFromWhatItLoved()
        {
            var c = NewCareer();
            int soured = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                // The punk zine loved the band; now a quiet, sad record.
                var s = Known(c, seed, 30000, Keys("s", 8));
                s.Press["punk-zine"] = new PublicationMemory { Champion = true, ChampionSince = s.Today, LastImpression = 0.9 };
                var (t, album) = Out(c, s, 4, Keys("s", 8));
                var mem = t.Press["punk-zine"];
                var review = mem.Reviews.FirstOrDefault(r => r.ReleaseId == album.Id);
                if (review == null || review.Verdict >= c.Tuning.Album.Press.SourBelow) continue;
                Assert.That(mem.Champion, Is.False);
                Assert.That(mem.SouredOn, Is.Not.Null);
                soured++;
            }

            Assert.That(soured, Is.GreaterThan(0), "a champion went off the band");
        }

        [Test]
        public void APublicationThatIgnoredTheBandCanDiscoverItLate()
        {
            var c = NewCareer(t => t.Release.ResonanceSpread = 0.3);
            int late = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                // A known band; the punk zine passed on its first record and never reviewed it.
                var s = Known(c, seed, 30000, Keys("k", 8));
                s.Press["punk-zine"] = new PublicationMemory { Passed = { 999 } };
                var (t, album) = Out(c, s, 4, Keys("k", 8));
                var mem = t.Press["punk-zine"];
                var review = mem.Reviews.FirstOrDefault(r => r.ReleaseId == album.Id);
                if (review == null || review.Verdict < c.Tuning.Album.Press.ChampionVerdict) continue;
                Assert.That(mem.Champion, Is.True, "its first review of the band, and it loves the record: it champions them now");
                late++;
            }

            Assert.That(late, Is.GreaterThan(0));
        }

        [Test]
        public void ARecordThatKeepsGrowingCanGetLateReviews()
        {
            var c = NewCareer(t => t.Album.Press.LateFactor = 3);
            int lateReviews = 0;
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var keys = Keys("k", 8);
                var (s, album) = Record(c, Known(c, seed, 2000, keys), keys);
                s = c.PromoteAlbum(s, album.Id, PromotionKind.CampaignBig).State;
                s = Weeks(c, s, 16);
                foreach (var mem in s.Press.Values)
                foreach (var r in mem.Reviews.Where(r => r.ReleaseId == album.Id && r.Late))
                {
                    lateReviews++;
                    Assert.That(r.Date.Day - album.Date.Day, Is.LessThanOrEqualTo(7 * (c.Tuning.Album.Press.LateWeeks + 1)));
                }
            }

            Assert.That(lateReviews, Is.GreaterThan(0));
        }

        // ---- reviews as exposure ----

        [Test]
        public void ReviewsBringListenersButNeverLiking()
        {
            var keys = Keys("k", 8);
            var press = NewCareer();
            var silent = NewCareer(t => t.Album.Press.MaxChance = 0);
            var (a, albumA) = Out(press, Known(press, 4, 30000, keys), 6, keys);
            var (b, albumB) = Out(silent, Known(silent, 4, 30000, keys), 6, keys);
            Assert.That(press.Reviews(a, albumA.Id).Attention, Is.GreaterThan(0));
            Assert.That(silent.Reviews(b, albumB.Id).Attention, Is.Zero);
            double Public(CareerState x, int id) => x.Releases.Single(r => r.Id == id).Album.Scenes.Values.Sum(au => au.PublicHeard);
            Assert.That(Public(a, albumA.Id), Is.GreaterThan(Public(b, albumB.Id)), "readers try the record");
            Assert.That(press.AlbumAppeal(a, albumA.Id, "punk").Total, Is.EqualTo(silent.AlbumAppeal(b, albumB.Id, "punk").Total), "a review never changes the record");
        }

        [Test]
        public void TheSameSaveGetsTheSameReviews()
        {
            var c = NewCareer();
            var keys = Keys("k", 8);
            List<string> Lines(ulong seed)
            {
                var (s, album) = Out(c, Known(c, seed, 30000, keys), 4, keys);
                return c.Reviews(s, album.Id).Reviews.Select(r => r.PublicationId + ": " + r.Line).ToList();
            }

            Assert.That(Lines(2), Is.EqualTo(Lines(2)));
        }
    }
}
