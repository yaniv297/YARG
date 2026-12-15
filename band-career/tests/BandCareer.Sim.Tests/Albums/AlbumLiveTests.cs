using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// Albums from real rated songs (song_attributes.json, lengths from rating/sample_songs.csv): the sound in words of a
    /// punk record, a sad folk record, an eclectic one and a build-up prog one, and suggestions for the sad one. Live tuning.
    /// </summary>
    public class AlbumLiveTests
    {
        private static World _world;
        private static List<LibrarySong> _library;

        /// <summary>The rated library behind the live world (S4 engine tests run on it too).</summary>
        internal static List<LibrarySong> LiveLibrary
        {
            get
            {
                Live();
                return _library;
            }
        }

        internal static World Live()
        {
            if (_world != null) return _world;
            string dir = TestContext.CurrentContext.TestDirectory;
            string Read(string name) => File.ReadAllText(Directory.GetFiles(dir, name, SearchOption.AllDirectories).First());
            string csv = null;
            for (var d = new DirectoryInfo(dir); d != null && csv == null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "band-career", "rating", "sample_songs.csv");
                if (File.Exists(p)) csv = p;
                p = Path.Combine(d.FullName, "rating", "sample_songs.csv");
                if (csv == null && File.Exists(p)) csv = p;
            }

            if (csv == null) Assert.Ignore("rating/sample_songs.csv not found");
            _library = new List<LibrarySong>();
            var lines = File.ReadAllLines(csv);
            var head = Split(lines[0]);
            var seen = new HashSet<string>();
            foreach (var line in lines.Skip(1).Where(l => l.Trim().Length > 0))
            {
                var f = Split(line);
                var row = new Dictionary<string, string>();
                for (int i = 0; i < head.Count; i++) row[head[i]] = i < f.Count ? f[i] : "";
                if (row["keep"] != "yes" || row["song_key"].Length == 0 || !seen.Add(row["song_key"])) continue;
                var len = row["length"].Split(':');
                double secs = len.Length == 2 && int.TryParse(len[0], out var m) && int.TryParse(len[1], out var s) ? m * 60 + s : 0;
                _library.Add(new LibrarySong { Key = row["song_key"], Artist = row["artist"], Title = row["title"], Genre = row["genre"], LengthSeconds = secs });
            }

            _world = WorldLoader.Load(Read("attributes.json"), Read("scenes.json"), Read("london.json"), Read("tuning.json"), Read("song_attributes.json"), _library,
                Read("publications.json"));
            return _world;
        }

        private static List<string> Split(string line)
        {
            var res = new List<string>();
            var cur = new StringBuilder();
            bool q = false;
            foreach (char c in line)
            {
                if (c == '"') q = !q;
                else if (c == ',' && !q)
                {
                    res.Add(cur.ToString());
                    cur.Clear();
                }
                else cur.Append(c);
            }

            res.Add(cur.ToString());
            return res;
        }

        private static LibrarySong ByTitle(string title) => _library.First(s => s.Title == title);

        private static (Career c, CareerState s, int id) Record(params string[] titles)
        {
            var c = new Career(Live());
            var songs = titles.Select(ByTitle).ToList();
            var s = c.CreateBand("Live Band", 7, new GameDate(0), songs);
            s = c.RecordRehearsal(s, songs.Select(x => new RawSlotResult { SongKey = x.Key, BestHumanPercent = 1, BestHumanFullCombo = true })).State;
            s.Funds = 100000;
            var p = c.StartProject(s, "Live Record", ReleaseKind.Album);
            var rec = c.RecordForProject(p.State, p.Value.Id, songs.Select(x => x.Key));
            Assert.That(rec.Value.Refusal, Is.Null);
            s = rec.State;
            foreach (var x in songs) s = c.AddTrack(s, p.Value.Id, s.Recordings.Single(r => r.SongKey == x.Key).Id).State;
            return (c, s, p.Value.Id);
        }

        [Test]
        public void RealRecordsReadAsTheirSound()
        {
            var punk = Record("Day of the Deadringers", "London Calling", "Color Me Impressed", "Teenage Kicks", "Ever Fallen In Love (Original Version)",
                "Window Shop for Love", "Basket Case", "She's Kerosene", "Scotty Doesn't Know", "Paranoid", "Ace of Spades '08");
            var sad = Record("The End of the World", "No Hard Feelings", "$1000 Wedding", "Speed of the Sound of Loneliness", "The Dolphins",
                "The Book of Love", "Junk", "Jolene");
            var eclectic = Record("Ace of Spades '08", "The End of the World", "21st Century Schizoid Man", "Dancing Queen", "The Book of Love",
                "Superstition", "Jolene", "Sandstorm", "One Step Beyond", "Grandma's Hands");
            var prog = Record("Time", "Comfortably Numb", "Medusa", "Aqualung", "Firth of Fifth", "Heart of the Sunrise", "Starless", "Son et Lumiere/Inertiatic ESP");

            var sounds = new[] { punk, sad, eclectic, prog }.Select(x => x.c.AlbumSound(x.s, x.id)).ToList();
            string[] names = { "punk", "sad folk", "eclectic", "build-up prog" };
            for (int i = 0; i < sounds.Count; i++)
                TestContext.Out.WriteLine(names[i] + " [" + string.Join(",", sounds[i].Moods) + " / " + sounds[i].Shape + " / " + sounds[i].Length + "]: " + sounds[i].Text);

            Assert.That(sounds.Select(x => x.Text).Distinct().Count(), Is.EqualTo(4));
            Assert.That(sounds[0].Length, Is.EqualTo(AlbumLength.ShortSongs));
            Assert.That(sounds[1].Moods.First(), Is.EqualTo(AlbumMood.Sad));
            Assert.That(sounds[2].Shape, Is.EqualTo(AlbumShape.Eclectic));
            Assert.That(sounds[3].Shape, Is.EqualTo(AlbumShape.Build));

            var sugg = sad.c.SuggestTracks(sad.s, sad.id);
            foreach (var x in sugg) TestContext.Out.WriteLine("  suggest for sad: " + x.Artist + " - " + x.Title + " (" + x.Readiness + "): " + x.Reason);
            Assert.That(sugg, Is.Not.Empty);
            foreach (var x in sugg)
                Assert.That(Live().Songs.Profile(ByTitle(x.Title))["melancholy"], Is.GreaterThanOrEqualTo(6), x.Title);
            var punkSugg = punk.c.SuggestTracks(punk.s, punk.id);
            foreach (var x in punkSugg) TestContext.Out.WriteLine("  suggest for punk: " + x.Artist + " - " + x.Title + ": " + x.Reason);
            Assert.That(punkSugg, Is.Not.Empty);
        }

        [Test]
        public void RealPressHearsRealRecordsThroughTheirScenes()
        {
            Assert.That(Live().Publications.Count, Is.InRange(15, 20));
            double Taste((Career c, CareerState s, int id) x, CareerState released, int rel, string pub) => x.c.ReviewChance(released, rel, pub).Taste;
            (CareerState s, int id) Release((Career c, CareerState s, int id) x)
            {
                var fin = x.c.FinalizeProject(x.s, x.id, x.s.Today.AddDays(30));
                Assert.That(fin.Value, Is.Not.Null);
                return (fin.State, fin.Value.Id);
            }

            var punk = Record("Day of the Deadringers", "London Calling", "Color Me Impressed", "Teenage Kicks", "Ever Fallen In Love (Original Version)",
                "Window Shop for Love", "Basket Case", "She's Kerosene", "Scotty Doesn't Know", "Paranoid");
            var prog = Record("Time", "Comfortably Numb", "Medusa", "Aqualung", "Firth of Fifth", "Heart of the Sunrise", "Starless", "Son et Lumiere/Inertiatic ESP");
            var p = Release(punk);
            var q = Release(prog);
            double mid = Live().Tuning.Album.Press.VerdictMid;

            Assert.That(Taste(punk, p.s, p.id, "spit-and-sawdust"), Is.GreaterThan(mid));
            Assert.That(Taste(punk, p.s, p.id, "spit-and-sawdust"), Is.GreaterThan(Taste(punk, p.s, p.id, "sunday-ledger")));
            Assert.That(Taste(punk, p.s, p.id, "spit-and-sawdust"), Is.GreaterThan(Taste(punk, p.s, p.id, "tangents")));
            Assert.That(Taste(prog, q.s, q.id, "tangents"), Is.GreaterThan(mid));
            Assert.That(Taste(prog, q.s, q.id, "tangents"), Is.GreaterThan(Taste(prog, q.s, q.id, "spit-and-sawdust")));
        }
    }
}
