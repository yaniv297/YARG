using System;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// T142: one person's talk counts once. Someone who hears an EP or album talks once, in the album model: about the record,
    /// as strongly as the best thing on it moved them, or (a sampler who stopped early) about the song they liked best. They
    /// don't talk again about every track they heard on it.
    /// </summary>
    public class TalkOnceTests
    {
        private static string[] Keys(string prefix, int n) => Enumerable.Range(1, n).Select(i => prefix + i).ToArray();

        private static Release Rel(CareerState s, int id) => s.Releases.Single(r => r.Id == id);

        private static Breakdown Part(Breakdown b, string label) =>
            b.Parts.FirstOrDefault(p => p.Label == label) ?? throw new AssertionException("no '" + label + "' under '" + b.Label + "':\n" + b);

        private static (Career c, CareerState s, int id) Released(Action<Tuning> tweak, Func<Career, CareerState, CareerState> band)
        {
            var t = new Tuning();
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            t.Release.RadioUnpitchedFactor = 0;
            tweak?.Invoke(t);
            var c = new Career(Build(t));
            var keys = Keys("k", 8);
            var s = band(c, Band(c, keys));
            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14));
            return (c, fin.State, fin.Value.Id);
        }

        [Test]
        public void AlbumListenersDontTalkAgainAboutEverySongTheyHeard()
        {
            // The same 20,000 contacts reach a track (not a single) in every scene: once as the album's listeners hearing it on
            // the record, once as people who found the song by word of mouth. Only the second group talks about the song.
            var (c, s, id) = Released(null, (_, x) => x);
            for (int i = 0; i < 20 && Rel(s, id).Album.WeeklyListens.Count < 4; i++) s = c.Continue(s).State;

            (double talk, int fresh, int plays) Monday(double contacts, bool fromAlbum)
            {
                var x = s.Clone();
                var rec = x.Recordings.Single(r => r.SongKey == "k3");
                foreach (var sc in c.World.Scenes.Select(z => z.Id))
                {
                    var a = rec.In(sc);
                    a.FansHeard = x.Fans.TryGetValue(sc, out var f) ? f.Everywhere : 0;
                    a.LiveFans = 0;
                    a.Pending = contacts;
                    a.PendingFromAlbum = fromAlbum ? contacts : 0;
                }

                var after = c.Continue(x).State.Recordings.Single(r => r.SongKey == "k3");
                // Next week's contacts for the song: its own listeners' talk, plus whatever the album's samplers said about it
                // (the same in both runs: the album saw the same week).
                return (after.Scenes.Values.Sum(a => a.Pending), after.Scenes.Values.Sum(a => a.LastNewListeners), after.WeeklyListens.Last());
            }

            var none = Monday(0, false);
            var album = Monday(20000, true);
            var found = Monday(20000, false);
            TestContext.Out.WriteLine($"talk about the song next week: {none.talk:0} with nobody new, {album.talk:0} with album listeners, {found.talk:0} with people who found it; new listeners {album.fresh} / {found.fresh}");
            Assert.That(album.fresh, Is.EqualTo(found.fresh), "the album's listeners still hear the song");
            Assert.That(album.plays, Is.EqualTo(found.plays), "and play it");
            Assert.That(found.talk - album.talk, Is.GreaterThan(500), "people who found the song elsewhere talk about it");
            Assert.That(album.talk, Is.LessThanOrEqualTo(none.talk + 1e-6), "the album's listeners add no talk about the song: they talked once, in the album model");
        }

        [Test]
        public void EachNewAlbumListenerTalksOnceAtFullStrength()
        {
            // A big band of casual fans (tier talk 1) puts out an album; on its release Monday each scene's talk must lie between
            // "every whole-record listener talks about the record" and "every one talks as strongly as the strongest reason on
            // it", and samplers' talk about songs at most once each. Before T142 each listener also talked about every track.
            var (c, s, id) = Released(null, (cc, x) =>
            {
                x.Fans.Clear();
                foreach (var sc in cc.World.Scenes) x.Fans[sc.Id] = new SceneFans { Casual = 30000 };
                return x;
            });
            Breakdown monday = null;
            for (int i = 0; i < 20 && monday == null; i++)
            {
                var o = c.Continue(s, explain: true);
                if (Rel(o.State, id).Album.WeeklyListens.Count == 1) monday = o.Value.Breakdowns.Single(b => b.Note == o.State.Today.ToString());
                s = o.State;
            }

            Assert.That(monday, Is.Not.Null, "the album came out");
            var t = c.Tuning;
            var album = Part(Part(monday, "albums"), "album " + id);
            double totalTalk = 0, perSongBefore = 0;
            foreach (var sc in c.World.Scenes.Select(x => x.Id))
            {
                var scene = Part(album, "scene " + sc);
                var appeal = c.AlbumAppeal(s, id, sc);
                Assert.That(scene.Value, Is.EqualTo(appeal.Total).Within(1e-9));
                double att = Math.Max(0, Math.Min(1, t.Release.AttachBase + t.Release.AttachSlope * (appeal.Total - t.Album.LikeMid)));
                double record = t.Album.Wom * att;
                var song = appeal.TrackAppeal.Select(a => t.Release.Wom * Listening.Attach(t.Release, a)).ToList();
                double strongest = Math.Max(record, song.Max());

                double committed = Part(scene, "committed").Value, samplers = Part(scene, "samplers").Value;
                var listens = Part(scene, "listens");
                double carry = Part(listens, "how far it carries").Value;
                double wom = Part(listens, "word of mouth out").Value, songTalk = Part(listens, "song talk out").Value;
                Assert.That(committed, Is.GreaterThan(100), sc);
                Assert.That(wom, Is.GreaterThanOrEqualTo(committed * record * carry - 1e-6), sc + ": a whole-record listener talks at least as much as about the record alone");
                Assert.That(wom, Is.LessThanOrEqualTo(committed * strongest * carry + 1e-6), sc + ": but once, never once per song");
                Assert.That(songTalk, Is.LessThanOrEqualTo(samplers * song.Max() + 1e-6), sc + ": a sampler talks about one song at most");
                Assert.That(songTalk, Is.GreaterThan(0), sc + ": samplers who liked a song talk about it");

                totalTalk += wom + songTalk;
                var reach = Part(scene, "continuation").Parts.Select(p => p.Value).ToList();
                for (int i = 0; i < song.Count; i++)
                    perSongBefore += (committed + samplers * reach[i]) * Listening.Like(t.Release, appeal.TrackAppeal[i]) * song[i];
                perSongBefore += committed * record * carry;
            }

            TestContext.Out.WriteLine($"talk out on release Monday: {totalTalk:0}; counted per song as before T142, about {perSongBefore:0}");
            Assert.That(totalTalk, Is.LessThan(perSongBefore * 0.5), "the same people no longer talk once per song");
        }
    }
}
