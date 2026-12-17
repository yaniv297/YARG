using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>A song's plays as a streaming page shows them: its own and those of the records it's on.</summary>
    public class SongPlaysTests
    {
        private static (Career, CareerState) Band()
        {
            var c = AlbumWorld.Career();
            var s = AlbumWorld.Band(c, "k1", "k2", "k3");
            s.Today = new GameDate(100);
            for (int i = 1; i <= 3; i++)
                s.Recordings.Add(new Recording { Id = i, SongKey = "k" + i, ReleasedOn = new GameDate(50), TotalListens = 100 * i, WeeklyListens = new List<int> { 60, 10, 10, 10, 10 } });
            s.Releases.Add(new Release
            {
                Id = 1, Kind = ReleaseKind.EP, Date = new GameDate(50), Tracks = new List<int> { 1, 2 },
                Album = new AlbumListening
                {
                    TotalListens = 1000, WeeklyListens = new List<int> { 600, 100, 100, 100, 100 },
                    Scenes = new Dictionary<string, AlbumAudience> { ["punk"] = new AlbumAudience { Samplers = 250 } },
                },
            });
            return (c, s);
        }

        [Test]
        public void ARecordsPlaysCountForItsSongsAndEarlyStoppersOnlyForTheOpener()
        {
            var (c, s) = Band();
            Assert.That(c.SongPlays(s, 1), Is.EqualTo(100 + 1000), "the opener");
            Assert.That(c.SongPlays(s, 2), Is.EqualTo(200 + 750));
            Assert.That(c.SongPlays(s, 3), Is.EqualTo(300), "not on the record");
        }

        [Test]
        public void TheLastFourWeeks()
        {
            var (c, s) = Band();
            Assert.That(c.SongPlays(s, 1, 4), Is.EqualTo(40 + 400));
            Assert.That(c.SongPlays(s, 2, 4), Is.EqualTo(40 + 300));
        }

        [Test]
        public void NothingBeforeItIsOut()
        {
            var (c, s) = Band();
            s.Recordings[0].ReleasedOn = s.Today.AddDays(3);
            Assert.That(c.SongPlays(s, 1), Is.Zero);
            Assert.That(c.SongPlays(s, 99), Is.Zero, "no such recording");
        }

        [Test]
        public void ARealCareerReadsTheSameAfterAsking()
        {
            var c = AlbumWorld.Career();
            var s = EventsOffTests.Run(c);
            string before = s.ToJson();
            var album = s.Releases.Single(r => r.Album != null);
            foreach (int id in album.Tracks)
            {
                var rec = s.Recordings.Single(r => r.Id == id);
                Assert.That(c.SongPlays(s, id), Is.InRange(rec.TotalListens, rec.TotalListens + album.Album.TotalListens));
            }

            Assert.That(c.SongPlays(s, album.Tracks[0]), Is.EqualTo(s.Recordings.Single(r => r.Id == album.Tracks[0]).TotalListens + album.Album.TotalListens));
            Assert.That(s.ToJson(), Is.EqualTo(before));
        }
    }
}
