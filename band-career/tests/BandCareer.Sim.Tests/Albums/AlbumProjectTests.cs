using System;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>S3 T38/T39: album data, projects, the studio, formats and the artist cap (specs/S3-albums.md).</summary>
    public class AlbumProjectTests
    {
        private static string[] Keys(string prefix, int n) => Enumerable.Range(1, n).Select(i => prefix + i).ToArray();

        private static GameDate ReleaseDay(Career c, CareerState s, int projectId) =>
            Project(s, projectId).LastSessionOn.Value.AddDays(c.Tuning.Release.MinDaysToRelease);

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        // ---- data (T38) ----

        [Test]
        public void ASingleThatLaterGoesOnAnAlbumIsOneRecordingWithOneHistory()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, Keys("m", 8));
            var single = c.RecordSingle(s, "m1");
            s = single.State;
            int recId = single.Value.Recordings[0].Id;
            var rel = c.ScheduleSingle(s, recId, null, s.Today.AddDays(14).OnOrAfter(System.DayOfWeek.Friday));
            s = Weeks(c, rel.State, 5);
            var before = s.Recordings.Single(r => r.Id == recId);
            Assert.That(before.WeeklyListens, Is.Not.Empty);
            int weeksHeard = before.WeeklyListens.Count;

            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, Keys("m", 8).Skip(1).ToArray());
            var add = c.AddTrack(s, start.Value.Id, recId);
            Assert.That(add.Value.Added, Is.True);
            s = add.State;
            foreach (var k in Keys("m", 8).Skip(1)) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            Assert.That(s.Recordings.Count(r => r.SongKey == "m1"), Is.EqualTo(1), "never recorded again");

            var fin = c.FinalizeProject(s, start.Value.Id, ReleaseDay(c, s, start.Value.Id));
            s = fin.State;
            var album = fin.Value;
            Assert.That(album.Kind, Is.EqualTo(ReleaseKind.Album));
            Assert.That(album.Tracks.First(), Is.EqualTo(recId));
            Assert.That(album.ProjectId, Is.EqualTo(start.Value.Id));
            Assert.That(album.Album, Is.Not.Null);
            var rec = s.Recordings.Single(r => r.Id == recId);
            Assert.That(rec.FirstReleaseId, Is.EqualTo(rel.Value.Id), "the single stays its first release");
            Assert.That(rec.AppearsOn, Is.EqualTo(new[] { rel.Value.Id, album.Id }));
            Assert.That(rec.WeeklyListens.Count, Is.EqualTo(weeksHeard), "its history carries on");
            var other = s.Recordings.Single(r => r.SongKey == "m2");
            Assert.That(other.FirstReleaseId, Is.EqualTo(album.Id));
            Assert.That(other.ReleasedOn, Is.EqualTo(album.Date));
        }

        [Test]
        public void AnOldSaveWithoutAlbumsStillLoads()
        {
            var json = new CareerState { BandName = "Old" }.ToJson()
                .Replace(",\"Projects\":[]", "");
            Assert.That(json, Does.Not.Contain("Projects"));
            var s = CareerState.FromJson(json);
            Assert.That(s.Projects, Is.Empty);
        }

        [Test]
        public void TheTuningFileHasAnAlbumSection()
        {
            var path = System.IO.Directory.GetFiles(AppContext.BaseDirectory, "tuning.json", System.IO.SearchOption.AllDirectories).First();
            var root = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(path));
            Assert.That(root["album"], Is.Not.Null);
            var live = WorldLoader.Tuning(System.IO.File.ReadAllText(path)).Album;
            Assert.That(Newtonsoft.Json.JsonConvert.SerializeObject(live), Is.EqualTo(Newtonsoft.Json.JsonConvert.SerializeObject(new AlbumTuning())));
            Assert.That(live.MaxTracksPerArtist, Is.EqualTo(3));
            Assert.That(live.EnforceArtistCap, Is.False, "Yaniv 12-15: the cap only shapes suggestions");
        }

        // ---- projects (T39) ----

        [Test]
        public void AProjectHasANameAndAFormat()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, "m1");
            var o = c.StartProject(s, "  First Light ", ReleaseKind.EP);
            Assert.That(o.Value.Title, Is.EqualTo("First Light"));
            Assert.That(o.Value.Format, Is.EqualTo(ReleaseKind.EP));
            Assert.That(o.Value.StatusOn(o.State.Today), Is.EqualTo(ProjectStatus.InDevelopment));
            Assert.That(s.Projects, Is.Empty, "the command never changes the state it was given");
            Assert.Throws<ArgumentException>(() => c.StartProject(s, "A single", ReleaseKind.Single));
            var ep = c.SetFormat(o.State, o.Value.Id, ReleaseKind.Album);
            Assert.That(Project(ep.State, o.Value.Id).Format, Is.EqualTo(ReleaseKind.Album));
        }

        [Test]
        public void AnUnmasteredSongCantBeRecordedButItsTakesEarnMastery()
        {
            var c = AlbumWorld.Career();
            var s = c.CreateBand("B", 42, new GameDate(0), new[] { Song("m1"), Song("m2") });
            s = c.RecordRehearsal(s, new[] { Take("m2", 1.0, true) }).State;
            s.Funds = 1000;
            var p = c.StartProject(s, "R", ReleaseKind.EP);
            var o = c.RecordForProject(p.State, p.Value.Id, new[] { "m1", "m2" }, new[] { Take("m1", 0.93) });
            Assert.That(o.Value.NotMastered, Is.EqualTo(new[] { "m1" }));
            Assert.That(o.Value.Recordings.Select(r => r.SongKey), Is.EqualTo(new[] { "m2" }), "the mastered one is recorded");
            Assert.That(o.State.Funds, Is.EqualTo(1000 - c.RecordingCost(s, "m2")), "one track paid for (basic studio)");
            Assert.That(o.State.Repertoire["m1"].MasteryPoints, Is.GreaterThan(0), "the studio take counted as a rehearsal play");
            Assert.That(o.State.Recordings.Any(r => r.SongKey == "m1"), Is.False);
        }

        [Test]
        public void AMasteredSongRecordsWithoutPlayingAndEachTrackTakesAStudioDay()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, "m1", "m2", "m3");
            s.Funds = 1000;
            var p = c.StartProject(s, "R", ReleaseKind.EP);
            var o = c.RecordForProject(p.State, p.Value.Id, new[] { "m1", "m2", "m3" });
            Assert.That(o.Value.Recordings, Has.Count.EqualTo(3));
            Assert.That(o.Value.Recordings.All(r => r.TakeSimulated), Is.True);
            Assert.That(o.Value.Recordings.All(r => r.ProjectId == p.Value.Id), Is.True);
            Assert.That(o.Value.Cost, Is.EqualTo(3 * 150), "three standard songs in a basic studio");
            Assert.That(o.State.Funds, Is.EqualTo(1000 - 450));
            Assert.That(o.Value.FirstDay, Is.EqualTo(s.Today));
            Assert.That(o.Value.LastDay, Is.EqualTo(s.Today.AddDays(2)), "three tracks, three studio days");
            Assert.That(o.Value.Recordings.Select(r => r.RecordedOn.Day), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(Project(o.State, p.Value.Id).LastSessionOn, Is.EqualTo(s.Today.AddDays(2)));
            Assert.That(Project(o.State, p.Value.Id).Recordings, Has.Count.EqualTo(3));
            Assert.That(Project(o.State, p.Value.Id).Tracks, Is.Empty, "recording isn't picking: the player builds the tracklist");
        }

        [Test]
        public void AStudioSessionNeverOverwritesABookedGigAndSaysWhenTheBandIsNextFree()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, "m1", "m2", "m3");
            s.Bookings.Add(new Booking { Id = s.TakeId(), VenueId = "punk-pub", Date = s.Today.AddDays(1), BookedOn = s.Today, Status = BookingStatus.Booked });
            var p = c.StartProject(s, "R", ReleaseKind.EP);
            s = p.State;
            string before = s.ToJson();

            var o = c.RecordForProject(s, p.Value.Id, new[] { "m1", "m2" });
            Assert.That(o.Value.Refusal, Is.Not.Null);
            Assert.That(o.Value.NextFree, Is.EqualTo(s.Today.AddDays(2)));
            Assert.That(o.Value.Refusal, Does.Contain(s.Today.AddDays(1).Spoken(s.Today)), "names the gig day");
            Assert.That(o.Value.Refusal, Does.Contain(s.Today.AddDays(2).Spoken(s.Today)), "says when the band is next free");
            Assert.That(o.Value.Recordings, Is.Empty);
            Assert.That(o.State.ToJson(), Is.EqualTo(before), "nothing recorded, nothing paid, the gig still on");

            var one = c.RecordForProject(s, p.Value.Id, new[] { "m1" });
            Assert.That(one.Value.Refusal, Is.Null, "a one-day session today fits before the gig");
            Assert.That(one.State.Bookings.Single().Status, Is.EqualTo(BookingStatus.Booked), "the gig carries on");
            Assert.That(c.Continue(one.State).Value.Reason, Is.EqualTo(StopReason.GigDay), "Continue still stops for the gig");
        }

        [Test]
        public void ReplacingATakeChangesAnUnreleasedRecordingButNotAReleasedOne()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, "m1", "m2");
            var p = c.StartProject(s, "R", ReleaseKind.EP);
            s = Record(c, p.State, p.Value.Id, "m1", "m2");
            var first = s.Recordings.Single(r => r.SongKey == "m1");
            Assert.That(first.TakeSimulated, Is.True);

            var again = c.RecordForProject(s, p.Value.Id, new[] { "m1" }, new[] { Take("m1", 1.0, true) });
            Assert.That(again.Value.Replaced.Select(r => r.Id), Is.EqualTo(new[] { first.Id }));
            Assert.That(again.Value.Recordings, Is.Empty, "no new recording");
            var replaced = again.State.Recordings.Single(r => r.SongKey == "m1");
            Assert.That(replaced.Id, Is.EqualTo(first.Id));
            Assert.That(replaced.TakeFullCombo, Is.True);
            Assert.That(replaced.TakeSimulated, Is.False);
            Assert.That(replaced.Quality, Is.EqualTo(c.Tuning.Release.TakeFc));
            Assert.That(again.State.Recordings.Count, Is.EqualTo(s.Recordings.Count));
            Assert.That(again.Value.Cost, Is.EqualTo(c.RecordingCost(s, "m1")), "a re-take is a studio track like any other");

            var single = c.ScheduleSingle(again.State, first.Id, null, again.State.Today.AddDays(30).OnOrAfter(System.DayOfWeek.Friday));
            Assert.Throws<ArgumentException>(() => c.RecordForProject(single.State, p.Value.Id, new[] { "m1" }), "a released recording can't be replaced");
        }

        [Test]
        public void AddDropAndReorderUntilFinalised()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, Keys("m", 9)), ReleaseKind.Album, Keys("m", 8));
            int m9 = 0;
            s = Record(c, s, id, "m9");
            m9 = RecId(s, "m9");
            s = c.AddTrack(s, id, m9, 0).State;
            Assert.That(Project(s, id).Tracks.First(), Is.EqualTo(m9), "added as the opener");
            Assert.That(c.AddTrack(s, id, m9).Value.Added, Is.False, "not twice");
            s = c.MoveTrack(s, id, m9, 8).State;
            Assert.That(Project(s, id).Tracks.Last(), Is.EqualTo(m9), "moved to the end");
            s = c.RemoveTrack(s, id, RecId(s, "m1")).State;
            Assert.That(Project(s, id).Tracks, Has.Count.EqualTo(8));
            Assert.That(s.Recordings.Any(r => r.SongKey == "m1"), Is.True, "dropping a track keeps its recording");

            var fin = c.FinalizeProject(s, id, ReleaseDay(c, s, id));
            s = fin.State;
            Assert.That(Project(s, id).Status, Is.EqualTo(ProjectStatus.Finalised));
            Assert.That(fin.Value.Tracks, Is.EqualTo(Project(s, id).Tracks));
            Assert.Throws<InvalidOperationException>(() => c.AddTrack(s, id, RecId(s, "m1")));
            Assert.Throws<InvalidOperationException>(() => c.RemoveTrack(s, id, m9));
            Assert.Throws<InvalidOperationException>(() => c.MoveTrack(s, id, m9, 0));
            Assert.Throws<InvalidOperationException>(() => c.RecordForProject(s, id, new[] { "m1" }));
        }

        [Test]
        public void ARecordNeedsANameOnlyWhenItComesOut()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, Keys("m", 8));
            var start = c.StartProject(s, " ", ReleaseKind.EP);
            Assert.That(start.Value.Title, Is.Null);
            Assert.That(start.Value.HasName(), Is.False);
            Assert.That(start.Value.DisplayName(), Is.EqualTo("The new EP"));
            Assert.That(c.StartProject(s, null, ReleaseKind.Album).Value.DisplayName(false), Is.EqualTo("the new album"));
            int id = start.Value.Id;

            var saved = CareerState.FromJson(start.State.Clone().ToJson());
            Assert.That(Project(saved, id).Title, Is.Null, "an unnamed record saves and copies as it is");

            s = Record(c, start.State, id, Keys("m", 4));
            foreach (var k in Keys("m", 4)) s = c.AddTrack(s, id, RecId(s, k)).State;
            var day = Project(s, id).LastSessionOn.Value.AddDays(28);
            Assert.Throws<ArgumentException>(() => c.FinalizeProject(s, id, day), "it can't come out without a name");
            Assert.Throws<ArgumentException>(() => c.RenameProject(s, id, "  "));

            var named = c.RenameProject(s, id, "  First Light ");
            Assert.That(Project(s, id).Title, Is.Null, "the command never changes the state it was given");
            Assert.That(named.Value.Title, Is.EqualTo("First Light"));
            var renamed = c.RenameProject(named.State, id, "Second Thoughts");
            var fin = c.FinalizeProject(renamed.State, id, day);
            Assert.That(fin.Value.Title, Is.EqualTo("Second Thoughts"));
            Assert.Throws<InvalidOperationException>(() => c.RenameProject(fin.State, id, "Too Late"), "settled once it's finished");
        }

        [Test]
        public void TheReleaseDateIsAtLeastTwoWeeksAfterTheLastSession()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, Keys("m", 8)), ReleaseKind.Album, Keys("m", 8));
            var last = Project(s, id).LastSessionOn.Value;
            Assert.That(last, Is.EqualTo(s.Today.AddDays(7)), "eight tracks, eight studio days");
            Assert.Throws<ArgumentException>(() => c.FinalizeProject(s, id, last.AddDays(13)));
            var fin = c.FinalizeProject(s, id, last.AddDays(14));
            Assert.That(fin.Value.Date, Is.EqualTo(last.AddDays(14)));
            Assert.That(Project(fin.State, id).StatusOn(last.AddDays(14)), Is.EqualTo(ProjectStatus.Released));
        }

        // ---- formats ----

        [Test]
        public void FiveLongPiecesAndSixteenShortSongsAreAlbumsAndThreeShortOnesAreAnEp()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, Keys("p", 5).Concat(Keys("k", 16)).Concat(Keys("m", 7)).ToArray());

            var (prog, progId) = AlbumWorld.Album(c, s, ReleaseKind.Album, Keys("p", 5));
            Assert.That(c.CheckFormat(prog, progId).Album, Is.True, "five 10-minute pieces");
            Assert.That(c.CheckFormat(prog, progId).Minutes, Is.EqualTo(50).Within(1e-9));

            var (punk, punkId) = AlbumWorld.Album(c, s, ReleaseKind.Album, Keys("k", 16));
            Assert.That(c.CheckFormat(punk, punkId).Album, Is.True, "sixteen 2-minute songs");
            Assert.That(c.CheckFormat(punk, punkId).Long, Is.False, "thirty-two minutes isn't a double album");

            var (ep, epId) = AlbumWorld.Album(c, s, ReleaseKind.EP, "k1", "k2", "m1");
            var f = c.CheckFormat(ep, epId);
            Assert.That(f.Ep, Is.True);
            Assert.That(f.Album, Is.False);

            var (both, bothId) = AlbumWorld.Album(c, s, ReleaseKind.EP, Keys("m", 7));
            Assert.That(c.CheckFormat(both, bothId).Ep && c.CheckFormat(both, bothId).Album, Is.True, "seven tracks, twenty-eight minutes: the player chooses");
        }

        [Test]
        public void AVeryLongRecordIsADoubleAlbum()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, Keys("l", 18)), ReleaseKind.Album, Keys("l", 18));
            var f = c.CheckFormat(s, id);
            Assert.That(f.Album, Is.True);
            Assert.That(f.Long, Is.True, "81 minutes");
            Assert.DoesNotThrow(() => c.FinalizeProject(s, id, ReleaseDay(c, s, id)));
        }

        [Test]
        public void AProjectCantBeFinalisedInAnInvalidFormat()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, "k1", "k2", "m1"), ReleaseKind.Album, "k1", "k2", "m1");
            Assert.Throws<InvalidOperationException>(() => c.FinalizeProject(s, id, ReleaseDay(c, s, id)));
            s = c.SetFormat(s, id, ReleaseKind.EP).State;
            Assert.DoesNotThrow(() => c.FinalizeProject(s, id, ReleaseDay(c, s, id)));
        }

        // ---- unused recordings and singles ----

        [Test]
        public void UnusedRecordingsStayAfterTheAlbumIsOutAndCanBeReleasedLater()
        {
            var c = AlbumWorld.Career();
            var s = Band(c, Keys("m", 9));
            var (t, id) = AlbumWorld.Album(c, s, ReleaseKind.Album, Keys("m", 8));
            t = Record(c, t, id, "m9");
            Assert.That(c.UnusedRecordings(t, id).Select(r => r.SongKey), Is.EqualTo(new[] { "m9" }));
            var fin = c.FinalizeProject(t, id, ReleaseDay(c, t, id));
            t = Weeks(c, fin.State, 6);
            Assert.That(Project(t, id).StatusOn(t.Today), Is.EqualTo(ProjectStatus.Released));
            var m9 = t.Recordings.Single(r => r.SongKey == "m9");
            Assert.That(m9.ProjectId, Is.EqualTo(id), "listed with the project it came from");
            Assert.That(m9.FirstReleaseId, Is.Null);
            Assert.That(c.UnusedRecordings(t, id).Select(r => r.SongKey), Is.EqualTo(new[] { "m9" }));
            var later = c.ScheduleSingle(t, m9.Id, null, t.Today.AddDays(7).OnOrAfter(System.DayOfWeek.Friday));
            Assert.That(later.State.Recordings.Single(r => r.Id == m9.Id).FirstReleaseId, Is.EqualTo(later.Value.Id));
        }

        [Test]
        public void AnAdvanceSingleCanGoOutWhileTheProjectIsStillEditable()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, Keys("m", 9)), ReleaseKind.Album, Keys("m", 8));
            int m3 = RecId(s, "m3");
            var single = c.ScheduleSingle(s, m3, RecId(s, "m1"), Project(s, id).LastSessionOn.Value.AddDays(14).OnOrAfter(System.DayOfWeek.Friday));
            s = single.State;
            Assert.That(Project(s, id).AdvanceSingles, Is.EqualTo(new[] { single.Value.Id }));
            Assert.That(single.Value.ProjectId, Is.EqualTo(id));

            // Rethinking the album after the single: still editable.
            s = c.RemoveTrack(s, id, RecId(s, "m8")).State;
            s = Record(c, s, id, "m9");
            s = c.AddTrack(s, id, RecId(s, "m9"), 0).State;
            s = c.MoveTrack(s, id, m3, 7).State;
            var fin = c.FinalizeProject(s, id, single.Value.Date.AddDays(28));
            s = fin.State;
            var rec = s.Recordings.Single(r => r.Id == m3);
            Assert.That(rec.FirstReleaseId, Is.EqualTo(single.Value.Id));
            Assert.That(rec.AppearsOn, Is.EqualTo(new[] { single.Value.Id, fin.Value.Id }));
        }

        [Test]
        public void AFinalisedAlbumCanStillHaveASingleBeforeItsReleaseDay()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, Keys("m", 8)), ReleaseKind.Album, Keys("m", 8));
            var albumDay = ReleaseDay(c, s, id).AddDays(28);
            var fin = c.FinalizeProject(s, id, albumDay);
            s = fin.State;
            int m2 = RecId(s, "m2");
            var singleDay = albumDay.AddDays(-14).OnOrAfter(System.DayOfWeek.Friday);
            var single = c.ScheduleSingle(s, m2, null, singleDay);
            var rec = single.State.Recordings.Single(r => r.Id == m2);
            Assert.That(rec.FirstReleaseId, Is.EqualTo(single.Value.Id));
            Assert.That(rec.ReleasedOn, Is.EqualTo(singleDay));
            Assert.That(rec.AppearsOn, Is.EqualTo(new[] { single.Value.Id, fin.Value.Id }), "in release-date order");
            Assert.That(Project(single.State, id).AdvanceSingles, Is.EqualTo(new[] { single.Value.Id }));
        }

        [Test]
        public void ALaterSingleFromAReleasedAlbumUsesTheSingleFlowOnItsRecordings()
        {
            var c = AlbumWorld.Career();
            var (s, id) = AlbumWorld.Album(c, Band(c, Keys("m", 8)), ReleaseKind.Album, Keys("m", 8));
            var albumDay = ReleaseDay(c, s, id).AddDays(28);
            var fin = c.FinalizeProject(s, id, albumDay);
            s = Weeks(c, fin.State, 8);
            int m2 = RecId(s, "m2"), m3 = RecId(s, "m3");
            var laterDay = s.Today.AddDays(7).OnOrAfter(System.DayOfWeek.Friday);

            var later = c.ScheduleSingle(s, m2, m3, laterDay);
            var a = later.State.Recordings.Single(r => r.Id == m2);
            var b = later.State.Recordings.Single(r => r.Id == m3);
            Assert.That(a.FirstReleaseId, Is.EqualTo(fin.Value.Id), "the same recording: its history starts with the album");
            Assert.That(a.ReleasedOn, Is.EqualTo(albumDay));
            Assert.That(a.AppearsOn, Is.EqualTo(new[] { fin.Value.Id, later.Value.Id }));
            Assert.That(b.AppearsOn, Is.EqualTo(new[] { fin.Value.Id, later.Value.Id }), "a B-side from the album too");
            Assert.That(b.BSide, Is.False, "it first came out on the album, not as a B-side");
            Assert.That(later.Value.ProjectId, Is.EqualTo(id), "listed with the album it comes from");
            Assert.That(Project(later.State, id).AdvanceSingles, Is.Empty, "a later single, not an advance one");

            // Once out as a single, never again; moving keeps it after the album; cancelling puts it back to the album only.
            Assert.Throws<ArgumentException>(() => c.ScheduleSingle(later.State, m2, null, laterDay.AddDays(14)), "already out as a single");
            Assert.Throws<ArgumentException>(() => c.MoveRelease(later.State, later.Value.Id, albumDay.AddDays(-7).OnOrAfter(System.DayOfWeek.Friday)));
            var moved = c.MoveRelease(later.State, later.Value.Id, laterDay.AddDays(7));
            Assert.That(moved.State.Recordings.Single(r => r.Id == m2).ReleasedOn, Is.EqualTo(albumDay));
            var cancelled = c.CancelRelease(later.State, later.Value.Id).State;
            Assert.That(cancelled.Recordings.Single(r => r.Id == m2).AppearsOn, Is.EqualTo(new[] { fin.Value.Id }));
            Assert.That(cancelled.Recordings.Single(r => r.Id == m2).FirstReleaseId, Is.EqualTo(fin.Value.Id));
        }

        // ---- the artist cap ----

        [Test]
        public void ByDefaultTheCapNeverLimitsTheAlbumAndAFourthSongByOneArtistIsJustNoted()
        {
            var c = AlbumWorld.Career();
            Assert.That(c.Tuning.Album.EnforceArtistCap, Is.False);
            var (s, id) = AlbumWorld.Album(c, Band(c, "bt1", "bt2", "bt3", "bt4"), ReleaseKind.EP, "bt1", "bt2", "bt3");
            s = Record(c, s, id, "bt4");
            var cap = c.CheckArtistCap(s, id, "bt4");
            Assert.That(cap.Allowed, Is.True);
            Assert.That(cap.OverCap, Is.True);
            var add = c.AddTrack(s, id, RecId(s, "bt4"));
            Assert.That(add.Value.Added, Is.True, "someone can recreate a Beatles record track by track");
            Assert.That(add.Value.Refusal, Is.Null);
            Assert.That(add.Value.Note, Is.EqualTo("That's a fourth song by The Beatles on this EP."));
            Assert.That(Project(add.State, id).Tracks, Has.Count.EqualTo(4));
        }

        [Test]
        public void WhenEnforcedAFourthSongByOneArtistIsRefusedWithAPlainMessage()
        {
            var c = AlbumWorld.Career(t => t.EnforceArtistCap = true);
            var (s, id) = AlbumWorld.Album(c, Band(c, "bt1", "bt2", "bt3", "bt4", "bt5", "m1", "m2", "m3", "m4"), ReleaseKind.Album,
                "m1", "bt1", "m2", "bt2", "m3", "bt3", "m4");
            s = Record(c, s, id, "bt4", "bt5");
            Assert.That(c.CheckArtistCap(s, id, "bt3").Allowed, Is.True, "a song already on it doesn't count twice");
            var add = c.AddTrack(s, id, RecId(s, "bt5"));
            Assert.That(add.Value.Added, Is.False, "\"the beatles!\" is the same artist");
            Assert.That(add.Value.Refusal, Is.EqualTo("That would be a fourth song by the beatles! on this album. Three is the most one artist can have."));
            Assert.That(add.State.ToJson(), Is.EqualTo(s.ToJson()));
            Assert.That(Project(s, id).Recordings.Count(r => s.Recordings.Single(x => x.Id == r).SongKey.StartsWith("bt")), Is.EqualTo(5),
                "recording more of that artist for the project is fine");
        }

        [Test]
        public void TheCapComesFromTuning()
        {
            var c = AlbumWorld.Career(t => { t.EnforceArtistCap = true; t.MaxTracksPerArtist = 2; });
            var (s, id) = AlbumWorld.Album(c, Band(c, "bt1", "bt2", "bt3"), ReleaseKind.EP, "bt1", "bt2");
            s = Record(c, s, id, "bt3");
            var add = c.AddTrack(s, id, RecId(s, "bt3"));
            Assert.That(add.Value.Added, Is.False);
            Assert.That(add.Value.Refusal, Is.EqualTo("That would be a third song by The Beatles on this EP. Two is the most one artist can have."));
        }
    }
}
