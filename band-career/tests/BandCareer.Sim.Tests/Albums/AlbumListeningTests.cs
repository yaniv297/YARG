using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S3 T42: the weekly album model (specs/S3-albums.md "Whole-album appeal", "The weekly album model", "Track exposure
    /// and favourites"). Code-default tuning unless a test switches something off to isolate a rule.
    /// </summary>
    public class AlbumListeningTests
    {
        private static string[] Keys(string prefix, int n) => Enumerable.Range(1, n).Select(i => prefix + i).ToArray();

        private static Career NewCareer(Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            tweak?.Invoke(t);
            return new Career(Build(t));
        }

        /// <summary>No hidden album resonance or noise: two records with the same tracks have the same appeal.</summary>
        private static void Plain(Tuning t)
        {
            t.Album.Resonance = new ResonanceTuning { Small = 0, Medium = 0, Large = 0 };
            t.Album.AppealNoise = 0;
        }

        private static void NoLuck(Tuning t)
        {
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            t.Release.RadioUnpitchedFactor = 0;
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        /// <summary>Records the songs (in this order), puts them on the tracklist in <paramref name="order"/> and finalises.</summary>
        private static (CareerState s, Release album) Album(Career c, CareerState s, string[] recordOrder, string[] order, int extraDays = 0)
        {
            var start = c.StartProject(s, "Test Record", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, recordOrder);
            foreach (var k in order) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var day = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(c.Tuning.Release.MinDaysToRelease + extraDays);
            var fin = c.FinalizeProject(s, start.Value.Id, day);
            return (fin.State, fin.Value);
        }

        private static Release Rel(CareerState s, int id) => s.Releases.Single(r => r.Id == id);

        /// <summary>Continues until the album's first Monday has been worked out.</summary>
        private static CareerState FirstAlbumWeek(Career c, CareerState s, int releaseId)
        {
            for (int i = 0; i < 20 && Rel(s, releaseId).Album.WeeklyListens.Count == 0; i++) s = c.Continue(s).State;
            Assert.That(Rel(s, releaseId).Album.WeeklyListens.Count, Is.EqualTo(1));
            return s;
        }

        /// <summary>Contacts an EP or album handed a track (T142: samplers' talk about a song also waits in Pending, so not that).</summary>
        private static double Contacts(CareerState s, string key) =>
            s.Recordings.Single(r => r.SongKey == key).Scenes.Values.Sum(a => a.PendingFromAlbum + a.PendingFans);

        private static double Engaged(CareerState s, string key) =>
            s.Recordings.Single(r => r.SongKey == key).Scenes.Values.Sum(a => a.Engaged + a.Core);

        // ---- FANS T88: how deep new album fans start ----

        [Test]
        public void AnAudienceThatAdoresARecordStartsDeeperThanOneThatOnlyLikesIt()
        {
            // The same record; only how attached its listeners get differs (attachment base). More album fans than usual,
            // since only how deep they start is under test, not how many.
            (double deep, int won) Run(double attachBase)
            {
                var c = NewCareer(t => { Plain(t); NoLuck(t); t.Release.ResonanceSpread = 0.2; t.Album.FanConv = 1.0; t.Release.AttachBase = attachBase; });
                var keys = Keys("x", 5).Concat(Keys("m", 3)).ToArray();
                var band = Band(c, keys);
                foreach (var sc in c.World.Scenes) band.Fans[sc.Id] = new SceneFans { Casual = 20000 };
                var (s, album) = Album(c, band, keys, keys);
                s.Funds = 10000;
                s = c.PromoteAlbum(s, album.Id, PromotionKind.CampaignBig).State;
                int deepBefore = s.Fans.Values.Sum(f => f.AllDevoted + f.AllEstablished);
                s = Weeks(c, s, 40);
                int won = Rel(s, album.Id).Album.FansWon; // the album's own fans (fans won through its tracks start casual, like a single's)
                int deep = s.Fans.Values.Sum(f => f.AllDevoted + f.AllEstablished) - deepBefore;
                return (won > 0 ? deep / (double) won : 0, won);
            }

            var adored = Run(0.9);
            var liked = Run(0.35);
            TestContext.WriteLine($"adored {adored.won} won, {adored.deep:0.00} deep; liked {liked.won} won, {liked.deep:0.00} deep");
            Assert.That(adored.won, Is.GreaterThan(10));
            Assert.That(liked.won, Is.GreaterThan(10));
            Assert.That(adored.deep, Is.GreaterThan(liked.deep + 0.1), "the more an audience takes to a record, the deeper its new fans start");
        }

        // ---- samplers and committed listeners ----

        [Test]
        public void AStrongerOpenerKeepsMoreSamplers()
        {
            // Same eight tracks; only the first two swap. k1 suits the punk fans, q1 doesn't (song luck turned down so fit decides).
            var c = NewCareer(t =>
            {
                Plain(t);
                NoLuck(t);
                t.Release.ResonanceSpread = 0.2;
            });
            string[] rest = Keys("m", 6);
            string[] recorded = new[] { "k1", "q1" }.Concat(rest).ToArray();
            var strong = Album(c, Band(c, recorded), recorded, new[] { "k1", "q1" }.Concat(rest).ToArray());
            var weak = Album(c, Band(c, recorded), recorded, new[] { "q1", "k1" }.Concat(rest).ToArray());
            var a = FirstAlbumWeek(c, strong.s, strong.album.Id);
            var b = FirstAlbumWeek(c, weak.s, weak.album.Id);

            Assert.That(c.AlbumAppeal(a, strong.album.Id, "punk").Total, Is.EqualTo(c.AlbumAppeal(b, weak.album.Id, "punk").Total).Within(0.005),
                "the same tracks: the same whole-record appeal");
            // The committed hear every track either way; what's left of the later tracks' contacts is samplers who carried on.
            double Samplers(CareerState x, int id)
            {
                double committed = Rel(x, id).Album.Scenes.Values.Sum(au => au.LastNewCommitted);
                return rest.Sum(k => Contacts(x, k)) - rest.Length * committed;
            }

            double newSamplersA = Rel(a, strong.album.Id).Album.Scenes.Values.Sum(au => au.LastNewSamplers);
            double newSamplersB = Rel(b, weak.album.Id).Album.Scenes.Values.Sum(au => au.LastNewSamplers);
            Assert.That(newSamplersA, Is.EqualTo(newSamplersB).Within(1e-6), "as many people sampled each");
            Assert.That(Samplers(a, strong.album.Id), Is.GreaterThan(1.5 * Samplers(b, weak.album.Id)),
                "more samplers carry on past a strong opener and hear the later tracks");
        }

        [Test]
        public void CommittedListenersHearEveryTrackAndSamplersStopEarly()
        {
            // With nobody carrying on past the opener, only committed listeners reach tracks two to eight.
            var c = NewCareer(t =>
            {
                NoLuck(t);
                t.Album.OpenerHold = new HoldRange { Min = 0, Max = 0 };
            });
            var keys = Keys("k", 8);
            var (s, album) = Album(c, Band(c, keys), keys, keys);
            s = FirstAlbumWeek(c, s, album.Id);
            var aud = Rel(s, album.Id).Album.Scenes.Values.ToList();
            double committed = aud.Sum(x => x.LastNewCommitted), samplers = aud.Sum(x => x.LastNewSamplers);
            Assert.That(committed, Is.GreaterThan(10));
            Assert.That(samplers, Is.GreaterThan(5)); // enough to see them stop early (8.4 with release.likeMid 0.29)
            Assert.That(Contacts(s, "k1"), Is.EqualTo(committed + samplers).Within(1e-6), "everyone starts at the top");
            foreach (var k in keys.Skip(1)) Assert.That(Contacts(s, k), Is.EqualTo(committed).Within(1e-6), k + ": the committed hear every track");
            Assert.That(Rel(s, album.Id).Album.WeeklyListens[0], Is.GreaterThan(0));
        }

        [Test]
        public void AQuietInterludeLowersAlbumAppealLessThanItsSingleAppealWouldSuggest()
        {
            var c = NewCareer(Plain);
            string[] loud = Keys("k", 8);
            string[] withInterlude = loud.Take(4).Concat(new[] { "q1" }).Concat(loud.Skip(4)).ToArray();
            var band = Band(c, withInterlude);
            var (s1, plain) = Album(c, band, loud, loud);
            var (s2, interlude) = Album(c, band, withInterlude, withInterlude);

            double without = c.AlbumAppeal(s1, plain.Id, "punk").Total;
            double with = c.AlbumAppeal(s2, interlude.Id, "punk").Total;
            var tracks = c.AlbumAppeal(s2, interlude.Id, "punk").TrackAppeal;
            double q = tracks[4];
            double loudMean = tracks.Where((x, i) => i != 4).Average();
            Assert.That(q, Is.LessThan(loudMean - 0.1), "the interlude on its own is a much weaker single for punk ears");

            double averageDrop = loudMean - tracks.Average();
            Assert.That(without - with, Is.LessThan(averageDrop / 4), "the record isn't the average of its tracks");
        }

        [Test]
        public void ALaterTrackCanEndWithMoreEngagedListenersThanTheAlbumsSingles()
        {
            // Two medium advance singles; track nine is the one the punk crowd loves. Song luck is turned down so fit decides.
            var c = NewCareer(t =>
            {
                NoLuck(t);
                t.Release.ResonanceSpread = 0.2;
            });
            var order = Keys("m", 8).Concat(new[] { "k1" }).ToArray();
            var s = Band(c, order);
            s.Fans["punk"] = new SceneFans { Casual = 5000 };
            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, order);
            foreach (var k in order) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var firstFriday = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14).OnOrAfter(DayOfWeek.Friday);
            s = c.ScheduleSingle(s, RecId(s, "m1"), null, firstFriday).State;
            s = c.ScheduleSingle(s, RecId(s, "m2"), null, firstFriday.AddDays(28)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, firstFriday.AddDays(56));
            s = Weeks(c, fin.State, 60);

            double nine = Engaged(s, "k1");
            Assert.That(nine, Is.GreaterThan(Engaged(s, "m1")));
            Assert.That(nine, Is.GreaterThan(Engaged(s, "m2")));
            var album = Rel(s, fin.Value.Id).Album;
            Assert.That(album.SurpriseFavourite, Is.EqualTo(RecId(s, "k1")), "flagged a surprise favourite");
            Assert.That(album.SurpriseOn, Is.Not.Null);
        }

        [Test]
        public void ASurpriseFavouriteIsClearlyAheadOfTheSinglesAndFoundInTheRecordsFirstMonths()
        {
            // T49: a track that only edges past the singles isn't a surprise, nor is one that overtakes them once the singles
            // have faded years on. Engaged listeners are set by hand; one Monday decides.
            var c = NewCareer(NoLuck);
            var order = Keys("m", 8).ToArray();
            var s = Band(c, order);
            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, order);
            foreach (var k in order) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var firstFriday = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14).OnOrAfter(DayOfWeek.Friday);
            s = c.ScheduleSingle(s, RecId(s, "m1"), null, firstFriday).State;
            var fin = c.FinalizeProject(s, start.Value.Id, firstFriday.AddDays(28));
            s = fin.State;
            for (int i = 0; i < 30 && Rel(s, fin.Value.Id).Album.WeeklyListens.Count < 2; i++) s = c.Continue(s).State;
            Assert.That(Rel(s, fin.Value.Id).Album.WeeklyListens, Has.Count.EqualTo(2), "two weeks out");

            CareerState With(CareerState from, double single, double track, int weeksOn)
            {
                var x = from.Clone();
                int weeks = x.Releases.Single(r => r.Id == fin.Value.Id).Album.WeeklyListens.Count;
                for (int i = 0; i < 400 && x.Releases.Single(r => r.Id == fin.Value.Id).Album.WeeklyListens.Count < weeks + weeksOn; i++) x = c.Continue(x).State;
                foreach (var r in x.Recordings) r.Scenes.Clear();
                x.Releases.Single(r => r.Id == fin.Value.Id).Album.SurpriseFavourite = null;
                x.Recordings.Single(r => r.SongKey == "m1").Scenes["punk"] = new RecordingAudience { Engaged = single, FansHeard = 3 * single };
                x.Recordings.Single(r => r.SongKey == "m5").Scenes["punk"] = new RecordingAudience { Engaged = track, FansHeard = 3 * track };
                int now = x.Releases.Single(r => r.Id == fin.Value.Id).Album.WeeklyListens.Count;
                for (int i = 0; i < 20 && x.Releases.Single(r => r.Id == fin.Value.Id).Album.WeeklyListens.Count == now; i++) x = c.Continue(x).State;
                return x;
            }

            double margin = c.Tuning.Album.SurpriseMargin;
            Assert.That(margin, Is.GreaterThan(1));
            Assert.That(Rel(With(s, 20000, 20000 * margin * 1.2, 0), fin.Value.Id).Album.SurpriseFavourite, Is.EqualTo(RecId(s, "m5")), "clearly ahead, early on");
            Assert.That(Rel(With(s, 20000, 20000 * (1 + (margin - 1) / 2), 0), fin.Value.Id).Album.SurpriseFavourite, Is.Null, "only just ahead");
            Assert.That(Rel(With(s, 20000, 20000 * margin * 1.2, c.Tuning.Album.SurpriseWeeks + 2), fin.Value.Id).Album.SurpriseFavourite, Is.Null, "too late to be a surprise");
        }

        // ---- people, not listens ----

        [Test]
        public void NobodyConvertsTwiceAcrossSinglesAndAlbums()
        {
            const int world = 3000;
            var c = NewCareer(t =>
            {
                foreach (var k in t.Release.WorldSize.Keys.ToList()) t.Release.WorldSize[k] = world;
                t.Release.DefaultWorldSize = world;
                t.Release.Wom = 3;
                t.Album.Wom = 3;
                t.Release.FanConv = 0.5;
                t.Album.FanConv = 0.5;
            });
            var keys = Keys("k", 8);
            var s = Band(c, keys.Concat(new[] { "h1", "h2" }).ToArray());
            s.Fans["punk"] = new SceneFans { Casual = 200 };
            foreach (var k in new[] { "h1", "h2" })
            {
                var r = c.RecordSingle(s, k);
                s = c.ScheduleSingle(r.State, r.Value.Recordings[0].Id, null, c.EarliestRelease(r.State, r.Value.Recordings[0].Id)).State;
                s = c.Promote(s, r.Value.Recordings[0].Id, PromotionKind.CampaignBig).State;
                s = Weeks(c, s, 6);
            }

            var (t2, album) = Album(c, s, keys, keys);
            t2 = c.PromoteAlbum(t2, album.Id, PromotionKind.CampaignBig).State;
            t2 = c.PromoteAlbum(t2, album.Id, PromotionKind.CampaignBig).State;
            t2 = Weeks(c, t2, 40);

            foreach (var sc in c.World.Scenes.Select(x => x.Id))
            {
                // Fans who lapsed over a change of sound (T46) are still people won once.
                int fans = t2.Fans.TryGetValue(sc, out var f) ? f.Everywhere + f.Lapsed + f.ElsewhereLapsed : 0;
                Assert.That(fans, Is.LessThanOrEqualTo(world), "a scene never has more fans than people: " + sc);
                if (Rel(t2, album.Id).Album.Scenes.TryGetValue(sc, out var a))
                    Assert.That(a.FansHeard + a.PublicHeard, Is.LessThanOrEqualTo(world + 1e-6), "aware never exceeds the world: " + sc);
            }

            int won = t2.Recordings.Sum(r => r.FansWon) + t2.Releases.Where(r => r.Album != null).Sum(r => r.Album.FansWon);
            int gained = t2.Fans.Values.Sum(f => f.Everywhere + f.Lapsed + f.ElsewhereLapsed + f.Lost + f.ElsewhereLost) - 200;
            Assert.That(Rel(t2, album.Id).Album.FansWon, Is.GreaterThan(0), "the album won fans of its own");
            Assert.That(gained, Is.EqualTo(won).Within(3), "every fan was counted once, by singles or by the album");
        }

        [Test]
        public void ALaterSingleBringsItsAlbumNewListeners()
        {
            // The same album twelve weeks on; one band puts a track out as a single with a campaign behind it.
            var c = NewCareer(NoLuck);
            var keys = Keys("k", 8);
            var (s, album) = Album(c, Band(c, keys), keys, keys);
            s = Weeks(c, s, 12);
            int k3 = RecId(s, "k3");
            var single = c.ScheduleSingle(s, k3, null, s.Today.AddDays(7).OnOrAfter(DayOfWeek.Friday)).State;
            single = c.Promote(single, k3, PromotionKind.CampaignBig).State;
            Assert.That(single.Promotions.Last().Start, Is.EqualTo(single.Releases.Last().Date), "its campaign starts with the single");
            s = Weeks(c, s, 10);
            single = Weeks(c, single, 10);

            double Heard(CareerState x) => Rel(x, album.Id).Album.Scenes.Values.Sum(a => a.FansHeard + a.PublicHeard);
            double TrackHeard(CareerState x) => x.Recordings.Single(r => r.Id == k3).Scenes.Values.Sum(a => a.FansHeard + a.PublicAware);
            TestContext.Out.WriteLine($"album heard by {Heard(s):0} without, {Heard(single):0} with a later single; the track by {TrackHeard(s):0} / {TrackHeard(single):0}");
            Assert.That(TrackHeard(single), Is.GreaterThan(TrackHeard(s)), "the single reaches people on its own");
            Assert.That(Heard(single), Is.GreaterThan(Heard(s)), "some of them look the album up");
            Assert.That(Rel(single, album.Id).Album.TotalListens, Is.GreaterThan(Rel(s, album.Id).Album.TotalListens));
        }

        [Test]
        public void OnlySingleListenersWhoFoundItElsewhereLookUpTheAlbum()
        {
            // T141: the album's listeners hear its single on the album; they must not come back to the album as "new single
            // listeners looking it up". Someone who found the single another way (here word of mouth) still looks it up.
            var c = NewCareer(NoLuck);
            var keys = Keys("k", 8);
            var s = Band(c, keys);
            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var friday = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14).OnOrAfter(DayOfWeek.Friday);
            s = c.ScheduleSingle(s, RecId(s, "k3"), null, friday).State;
            var fin = c.FinalizeProject(s, start.Value.Id, friday.AddDays(56));
            s = FirstAlbumWeek(c, fin.State, fin.Value.Id);
            s = Weeks(c, s, 3);

            // Next Monday the single meets 20,000 contacts in every scene, all of its unheard fans already having heard it.
            (double spill, double fresh, int plays) Monday(bool fromAlbum)
            {
                var x = s.Clone();
                var rec = x.Recordings.Single(r => r.SongKey == "k3");
                foreach (var sc in c.World.Scenes.Select(z => z.Id))
                {
                    var a = rec.In(sc);
                    a.FansHeard = x.Fans.TryGetValue(sc, out var f) ? f.Everywhere : 0;
                    a.LiveFans = 0;
                    a.Pending = 20000;
                    a.PendingFromAlbum = fromAlbum ? 20000 : 0;
                }

                var o = c.Continue(x, explain: true);
                var album = o.Value.Breakdowns.Single().Parts.Single(p => p.Label == "albums").Parts.Single(p => p.Label == "album " + fin.Value.Id);
                double spill = album.Parts.Where(p => p.Label.StartsWith("scene ")).SelectMany(p => p.Parts).Where(p => p.Label == "exposure")
                    .SelectMany(p => p.Parts).Where(p => p.Label == "single spill").Sum(p => p.Value);
                var after = o.State.Recordings.Single(r => r.SongKey == "k3");
                return (spill, after.Scenes.Values.Sum(a => a.LastNewListeners), after.WeeklyListens.Last());
            }

            var looped = Monday(true);
            var found = Monday(false);
            TestContext.Out.WriteLine($"single spill: {looped.spill:0.0} from album listeners, {found.spill:0.0} from word of mouth; new single listeners {looped.fresh} / {found.fresh}");
            Assert.That(looped.fresh, Is.GreaterThan(1000), "album listeners still hear and play the single");
            Assert.That(looped.plays, Is.EqualTo(found.plays), "the single's plays don't depend on where its listeners came from");
            Assert.That(found.spill, Is.GreaterThan(100), "people who found the single elsewhere look up its album");
            Assert.That(looped.spill, Is.LessThan(found.spill * 0.01), "the album's own listeners are not sent back to it");
        }

        [Test]
        public void PromotionRaisesAlbumReachButNeverLiking()
        {
            var c = NewCareer(NoLuck);
            var keys = Keys("m", 8);
            var (s, album) = Album(c, Band(c, keys), keys, keys);
            var pushed = c.PromoteAlbum(s, album.Id, PromotionKind.CampaignBig).State;
            Assert.That(pushed.Funds, Is.EqualTo(s.Funds - c.Tuning.Album.CampaignBigCost));
            s = Weeks(c, s, 12);
            pushed = Weeks(c, pushed, 12);

            Assert.That(c.AlbumAppeal(pushed, album.Id, "pop").Total, Is.EqualTo(c.AlbumAppeal(s, album.Id, "pop").Total), "a campaign never changes the record");
            double Heard(CareerState x) => Rel(x, album.Id).Album.Scenes.Values.Sum(a => a.PublicHeard);
            double Liking(CareerState x)
            {
                var au = Rel(x, album.Id).Album.Scenes.Values.ToList();
                return au.Sum(a => a.Committed + a.Core) / Math.Max(1, au.Sum(a => a.FansHeard + a.PublicHeard));
            }

            Assert.That(Heard(pushed), Is.GreaterThan(Heard(s) * 1.5), "the campaign reached more people");
            Assert.That(Liking(pushed), Is.LessThanOrEqualTo(Liking(s) + 1e-9), "but nobody likes the record more for it");
        }

        [Test]
        public void AlbumChannelsTakeAnyBudgetButRadioPlaysSongs()
        {
            var c = NewCareer(NoLuck);
            var keys = Keys("m", 8);
            var (s, album) = Album(c, Band(c, keys), keys, keys);
            s.Funds = 10000;
            var some = c.PromoteAlbum(s, album.Id, PromotionKind.Press, 400);
            var more = c.PromoteAlbum(s, album.Id, PromotionKind.Press, 4000);
            Assert.That(some.State.Funds, Is.EqualTo(9600));
            double Heard(CareerState x)
            {
                for (int i = 0; i < 5; i++) x = c.Continue(x).State;
                return x.Releases.Single(r => r.Id == album.Id).Album.Scenes.Values.Sum(v => v.PublicHeard);
            }

            double none = Heard(s), press = Heard(some.State), lots = Heard(more.State);
            Assert.That(press, Is.GreaterThan(none));
            Assert.That(lots, Is.GreaterThan(press));
            Assert.Throws<ArgumentException>(() => c.PromoteAlbum(s, album.Id, PromotionKind.Radio, 400));
        }

        [Test]
        public void AlbumCampaignsAreForEpsAndAlbumsOnly()
        {
            var c = NewCareer();
            var keys = Keys("m", 8);
            var (s, album) = Album(c, Band(c, keys.Concat(new[] { "h1" }).ToArray()), keys, keys);
            var small = c.PromoteAlbum(s, album.Id, PromotionKind.CampaignSmall);
            Assert.That(small.State.Funds, Is.EqualTo(s.Funds - c.Tuning.Album.CampaignSmallCost));
            Assert.That(small.Value.ReleaseId, Is.EqualTo(album.Id));
            Assert.Throws<ArgumentException>(() => c.PromoteAlbum(s, album.Id, PromotionKind.Video));
            var r = c.RecordSingle(s, "h1");
            var single = c.ScheduleSingle(r.State, r.Value.Recordings[0].Id, null, c.EarliestRelease(r.State, r.Value.Recordings[0].Id));
            Assert.Throws<ArgumentException>(() => c.PromoteAlbum(single.State, single.Value.Id, PromotionKind.CampaignSmall));
        }

        [Test]
        public void AlbumFansAreMoreDevotedAndLondonFansGetToKnowItsSongs()
        {
            var c = NewCareer(NoLuck);
            var keys = Keys("k", 8);
            var s = Band(c, keys);
            var (t, album) = Album(c, s, keys, keys);
            t = c.PromoteAlbum(t, album.Id, PromotionKind.CampaignBig).State;
            t = Weeks(c, t, 20);
            var f = t.Fans["punk"];
            Assert.That(Rel(t, album.Id).Album.FansWon, Is.GreaterThan(0));
            Assert.That(f.Devoted + f.ElsewhereDevoted, Is.GreaterThan(0), "some album fans start devoted (singles only make casual fans)");
            var rep = t.Reputation[keys[7]].Scenes["punk"];
            Assert.That(rep.Known, Is.GreaterThan(0), "London fans who heard the album know its last track at gigs");
        }

        [Test]
        public void AdvanceSinglesBuildTheAlbumsAudience()
        {
            var c = NewCareer(NoLuck);
            var keys = Keys("k", 8);
            CareerState Run(bool advance)
            {
                var s = Band(c, keys);
                s.Fans["punk"] = new SceneFans { Casual = 100 };
                var start = c.StartProject(s, "Debut", ReleaseKind.Album);
                s = Record(c, start.State, start.Value.Id, keys);
                foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
                var friday = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14).OnOrAfter(DayOfWeek.Friday);
                if (advance)
                {
                    s = c.ScheduleSingle(s, RecId(s, "k1"), null, friday).State;
                    s = c.Promote(s, RecId(s, "k1"), PromotionKind.CampaignBig).State;
                }

                var fin = c.FinalizeProject(s, start.Value.Id, friday.AddDays(56));
                return Weeks(c, fin.State, 14);
            }

            double Heard(CareerState x) => x.Releases.Single(r => r.Kind == ReleaseKind.Album).Album.Scenes.Values.Sum(a => a.FansHeard + a.PublicHeard);
            Assert.That(Heard(Run(true)), Is.GreaterThan(Heard(Run(false))), "a single's listeners look up the album it's from");
        }

        [Test]
        public void NewFansExploreTheOlderAlbums()
        {
            var c = NewCareer(NoLuck);
            var keys = Keys("k", 8);
            var (s, album) = Album(c, Band(c, keys), keys, keys);
            s = Weeks(c, s, 40);
            double before = Rel(s, album.Id).Album.Scenes.Values.Sum(a => a.FansHeard);
            s.Fans["punk"].Casual += 20000; // as if a later record brought them
            s = Weeks(c, s, 4);
            Assert.That(Rel(s, album.Id).Album.Scenes.Values.Sum(a => a.FansHeard), Is.GreaterThan(before + 1000), "the newcomers go back to the old album");
        }

        // ---- determinism ----

        [Test]
        public void TheSameSaveGivesTheSameAlbumHistory()
        {
            var c = NewCareer();
            var keys = Keys("m", 8);
            List<int> History(ulong seed)
            {
                var s = Band(c, keys);
                s.Seed = seed;
                var (t, album) = Album(c, s, keys, keys);
                return Rel(Weeks(c, t, 20), album.Id).Album.WeeklyListens;
            }

            Assert.That(History(7), Is.EqualTo(History(7)));
            Assert.That(History(7), Is.Not.EqualTo(History(8)));
        }

        [Test]
        public void AnAlbumInTheMakingNeverChangesTheSinglesDraws()
        {
            // Albums draw from their own random streams: a project (recorded, finalised for later) leaves a single's life as it was.
            var c = NewCareer();
            CareerState Single(bool project)
            {
                var s = Band(c, Keys("m", 9));
                var r = c.RecordSingle(s, "m9");
                s = c.ScheduleSingle(r.State, r.Value.Recordings[0].Id, null, c.EarliestRelease(r.State, r.Value.Recordings[0].Id)).State;
                if (project)
                {
                    var keys = Keys("m", 8);
                    var start = c.StartProject(s, "Later", ReleaseKind.Album);
                    s = Record(c, start.State, start.Value.Id, keys);
                    foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
                    s = c.FinalizeProject(s, start.Value.Id, s.Today.AddDays(400)).State;
                }

                return Weeks(c, s, 30);
            }

            var plain = Single(false);
            var withAlbum = Single(true);
            var a = plain.Recordings.Single(r => r.SongKey == "m9");
            var b = withAlbum.Recordings.Single(r => r.SongKey == "m9");
            Assert.That(b.WeeklyListens, Is.EqualTo(a.WeeklyListens));
            Assert.That(b.Sparks, Is.EqualTo(a.Sparks));
            Assert.That(withAlbum.Fans.Values.Sum(f => f.Everywhere), Is.EqualTo(plain.Fans.Values.Sum(f => f.Everywhere)));
        }
    }
}
