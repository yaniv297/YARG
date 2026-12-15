using System.Linq;
using System.Reflection;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>S3 T41: track suggestions. A list only; never a word about the tracks already chosen.</summary>
    public class TrackSuggestionTests
    {
        private static bool SadAndQuiet(World w, string key)
        {
            var p = w.Songs.Profile(Song(key));
            return p["melancholy"] >= 7 && p["energy"] <= 3;
        }

        [Test]
        public void NothingIsSuggestedBeforeTheMinimumNumberOfTracks()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, "s1", "s2", "s3"), ReleaseKind.Album, "s1", "s2");
            Assert.That(c.SuggestTracks(s, id), Is.Empty);
            s = Record(c, s, id, "s3");
            s = c.AddTrack(s, id, RecId(s, "s3")).State;
            Assert.That(c.SuggestTracks(s, id), Is.Not.Empty);
            Assert.That(c.SuggestTracks(s, id).Count, Is.LessThanOrEqualTo(c.Tuning.Album.SuggestCount));
        }

        [Test]
        public void ASadQuietTracklistGetsSadQuietSuggestionsMasteredOrNot()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, "s1", "s2", "s3", "s5", "s6");
            s = c.Adopt(s, Song("s4")).State;
            var (t, id) = AlbumWorld.Album(c, s, ReleaseKind.Album, "s1", "s2", "s3");
            t = Record(c, t, id, "s6");
            var list = c.SuggestTracks(t, id);
            Assert.That(list.Count, Is.GreaterThanOrEqualTo(5));
            foreach (var x in list) Assert.That(SadAndQuiet(c.World, x.SongKey), Is.True, x.SongKey);
            Assert.That(list.Any(x => x.SongKey.StartsWith("h") || x.SongKey.StartsWith("x") || x.SongKey.StartsWith("k")), Is.False);

            Assert.That(list.Single(x => x.SongKey == "s4").Readiness, Is.EqualTo(TrackReadiness.InRepertoire));
            Assert.That(list.Single(x => x.SongKey == "s5").Readiness, Is.EqualTo(TrackReadiness.Mastered));
            Assert.That(list.Single(x => x.SongKey == "s7").Readiness, Is.EqualTo(TrackReadiness.NotAdopted), "unmastered library songs are suggested");
            var recorded = list.Single(x => x.SongKey == "s6");
            Assert.That(recorded.RecordingId, Is.EqualTo(RecId(t, "s6")), "an existing recording is offered as itself");
            Assert.That(list.Single(x => x.SongKey == "s7").RecordingId, Is.Null);
            foreach (var x in list)
            {
                Assert.That(x.Reason, Is.Not.Empty);
                Assert.That(x.Reason, Does.Not.Match(@"\d"), "a reason in words, never a score");
                Assert.That(x.Title, Is.EqualTo(Song(x.SongKey).Title));
            }
        }

        [Test]
        public void SuggestionsNeverIncludeTheChosenTracksOrSayAnythingAboutThem()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, "s1", "s2", "s3", "s4"), ReleaseKind.Album, "s1", "s2", "s3", "s4");
            var list = c.SuggestTracks(s, id);
            Assert.That(list, Is.Not.Empty);
            var chosen = new[] { "s1", "s2", "s3", "s4" };
            Assert.That(list.Select(x => x.SongKey).Intersect(chosen), Is.Empty);
            foreach (var x in list)
            foreach (var k in chosen)
                Assert.That(x.Reason, Does.Not.Contain(Title(k)));

            // Nothing on a suggestion could rank anything: no score, no number other than the recording it points at.
            var numeric = typeof(TrackSuggestion).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType != typeof(string) && f.FieldType != typeof(TrackReadiness) && f.Name != nameof(TrackSuggestion.RecordingId));
            Assert.That(numeric.Select(f => f.Name), Is.Empty);
            Assert.That(typeof(TrackSuggestion).GetProperties(), Is.Empty);
        }

        [Test]
        public void SuggestionsNeverTakeAnArtistOverTheCapEvenWhenTheAlbumAllowsIt()
        {
            var c = AlbumWorld.Career();
            Assert.That(c.Tuning.Album.EnforceArtistCap, Is.False);
            var (s, id) = AlbumWorld.Album(c, Band(c, "bt1", "bt2", "bt3"), ReleaseKind.Album, "bt1", "bt2", "bt3");
            var list = c.SuggestTracks(s, id);
            Assert.That(list, Is.Not.Empty);
            Assert.That(list.Any(x => x.SongKey == "bt4" || x.SongKey == "bt5"), Is.False, "a fourth Beatles song is never suggested");
            Assert.That(list.Any(x => x.SongKey.StartsWith("s")), Is.True);

            var two = AlbumWorld.Career(t => t.MaxTracksPerArtist = 4);
            var (s2, id2) = AlbumWorld.Album(two, Band(two, "bt1", "bt2", "bt3"), ReleaseKind.Album, "bt1", "bt2", "bt3");
            Assert.That(two.SuggestTracks(s2, id2).Any(x => x.SongKey == "bt4"), Is.True, "the cap comes from tuning");
        }

        [Test]
        public void UntaggedSongsAreOnlyALastResort()
        {
            var few = AlbumWorld.Career(t => t.SuggestCount = 5);
            var (s, id) = AlbumWorld.Album(few, Band(few, "s1", "s2", "s3"), ReleaseKind.Album, "s1", "s2", "s3");
            Assert.That(few.SuggestTracks(s, id).Any(x => x.SongKey == "u1"), Is.False);

            var many = AlbumWorld.Career(t => t.SuggestCount = 30);
            var (s2, id2) = AlbumWorld.Album(many, Band(many, "s1", "s2", "s3"), ReleaseKind.Album, "s1", "s2", "s3");
            var list = many.SuggestTracks(s2, id2);
            Assert.That(list.Select(x => x.SongKey), Does.Contain("u1"), "nothing else fits, so the untagged song can fill in");
            Assert.That(list.Last().SongKey, Is.EqualTo("u1"));
        }

        [Test]
        public void ARecordingAlreadyOnAnotherRecordIsNotSuggestedAgain()
        {
            var c = AlbumWorld.Career();
            var (s, ep) = AlbumWorld.Album(c, Band(c, "s4", "s5", "s6", "s1", "s2", "s3"), ReleaseKind.EP, "s4", "s5", "s6");
            s = c.FinalizeProject(s, ep, Project(s, ep).LastSessionOn.Value.AddDays(14)).State;
            var p = c.StartProject(s, "Album", ReleaseKind.Album);
            s = Record(c, p.State, p.Value.Id, "s1", "s2", "s3");
            foreach (var k in new[] { "s1", "s2", "s3" }) s = c.AddTrack(s, p.Value.Id, RecId(s, k)).State;
            var list = c.SuggestTracks(s, p.Value.Id);
            Assert.That(list.Select(x => x.SongKey).Intersect(new[] { "s4", "s5", "s6" }), Is.Empty);
            Assert.That(list.Select(x => x.SongKey), Does.Contain("s7"));
        }

        [Test]
        public void TheSameTracklistGetsTheSameSuggestions()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, "h1", "h2", "h3"), ReleaseKind.Album, "h1", "h2", "h3");
            var a = c.SuggestTracks(s, id).Select(x => x.SongKey + ":" + x.Reason);
            var b = c.SuggestTracks(CareerState.FromJson(s.ToJson()), id).Select(x => x.SongKey + ":" + x.Reason);
            Assert.That(a, Is.EqualTo(b));
            foreach (var x in c.SuggestTracks(s, id))
                Assert.That(c.World.Songs.Profile(Song(x.SongKey))["euphoria"], Is.GreaterThanOrEqualTo(7), "happy songs for a happy record: " + x.SongKey);
        }
    }
}
