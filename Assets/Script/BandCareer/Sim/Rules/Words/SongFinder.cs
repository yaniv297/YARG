using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Throws a handful of songs at the band instead of the whole library: the ones that suit its fans and sound like the
    /// band, steered by the player (quieter, louder, catchier...), each with a short reason. Pure and deterministic: the same
    /// band, library and presses give the same songs. The numbers stay hidden; only the songs and the reasons are shown.
    /// </summary>
    public sealed class SongFinder
    {
        /// <summary>One way to steer: each press moves the wanted sound this way on these attributes.</summary>
        public sealed class Steer
        {
            public readonly string Key, Label;
            public readonly (string Id, double Push)[] Moves;

            public Steer(string key, string label, params (string Id, double Push)[] moves)
            {
                Key = key;
                Label = label;
                Moves = moves;
            }
        }

        public static readonly Steer[] Steers =
        {
            new Steer("quieter", "Quieter", ("energy", -1)),
            new Steer("louder", "Louder", ("energy", 1)),
            new Steer("catchier", "Catchier", ("catchiness", 1)),
            new Steer("epic", "More epic", ("epicness", 1)),
            new Steer("sadder", "Sadder", ("melancholy", 1), ("euphoria", -0.5)),
            new Steer("happier", "Happier", ("melancholy", -1), ("euphoria", 0.5)),
            new Steer("dancey", "More dancey", ("danceability", 1)),
        };

        /// <summary>The attributes the sound is matched on.</summary>
        public static readonly string[] Matched =
            { "energy", "aggression", "heaviness", "melancholy", "euphoria", "melodicism", "catchiness", "epicness", "danceability" };

        /// <summary>How far (in spreads) one press moves the wanted sound.</summary>
        public const double Step = 1.0;
        /// <summary>How much more a steered attribute counts than the others, per press.</summary>
        public const double SteerWeight = 3.0;
        /// <summary>How much the crowd's fit counts against closeness to the wanted sound.</summary>
        public const double FitWeight = 0.8;
        public const int BatchSize = 7;
        /// <summary>How many batches' worth of the best songs a visit shuffles among.</summary>
        public const int ShuffledBatches = 40;

        public sealed class Suggestion
        {
            public string Key;
            public string Reason;
            /// <summary>Hidden: the crowd's fit, −1..+1.</summary>
            public double Fit;
        }

        private readonly World _world;
        private readonly List<string> _candidates;
        private readonly Dictionary<string, IReadOnlyDictionary<string, double>> _standing = new Dictionary<string, IReadOnlyDictionary<string, double>>();
        private readonly Dictionary<string, double> _fit = new Dictionary<string, double>();
        private readonly Dictionary<string, double> _ourSound = new Dictionary<string, double>();
        private readonly List<(string Key, string Title, IReadOnlyDictionary<string, double> Standing)> _ours = new List<(string, string, IReadOnlyDictionary<string, double>)>();
        private readonly Dictionary<string, int> _pressed = new Dictionary<string, int>();
        private readonly HashSet<string> _seen = new HashSet<string>();
        private readonly HashSet<string> _gone = new HashSet<string>();
        private readonly List<Suggestion> _batch = new List<Suggestion>();
        private readonly bool _hasFans;

        /// <summary>How hard the one chosen steer pulls (a steer used to stack a press at a time; now one steer is chosen).</summary>
        public const int SteerStrength = 2;
        private readonly int _visit;

        public IReadOnlyList<Suggestion> Batch => _batch;
        /// <summary>Steer key -> times pressed (the opposite one takes presses back).</summary>
        public IReadOnlyDictionary<string, int> Pressed => _pressed;
        public bool IsSteered => _pressed.Values.Any(n => n != 0);

        /// <param name="candidates">The songs on offer (see <see cref="Candidates"/>); songs the band already has are left out of it.</param>
        /// <param name="visit">0 deals the best songs first, always the same. Any other number (a count of visits) shuffles the
        /// batch among the best few dozen, the same way for the same number, so each visit offers different songs.</param>
        public SongFinder(World world, CareerState state, IEnumerable<string> candidates, int visit = 0)
        {
            _world = world;
            _visit = visit;
            var weights = SongPicks.CrowdWeights(world, state);
            _hasFans = state?.Fans != null && state.Fans.Values.Any(f => f.Casual + f.Established + f.Devoted > 0);
            _candidates = new List<string>();
            foreach (string key in candidates.Distinct().OrderBy(k => k, StringComparer.Ordinal))
            {
                var standing = SongCharacter.Standing(world, key);
                var profile = ProfileOf(world, key);
                if (standing == null || profile == null) continue;
                _candidates.Add(key);
                _standing[key] = standing;
                _fit[key] = SongPicks.CrowdFit(world, weights, profile);
            }

            foreach (var entry in state?.Repertoire?.Values ?? Enumerable.Empty<RepertoireEntry>())
            {
                var standing = entry?.Song == null ? null : SongCharacter.Standing(world, entry.Song.Key);
                if (standing != null) _ours.Add((entry.Song.Key, entry.Song.Title, standing));
            }

            foreach (string id in Matched)
                _ourSound[id] = _ours.Count == 0 ? 0 : _ours.Average(o => o.Standing.TryGetValue(id, out var z) ? z : 0);
            Refill();
        }

        /// <summary>
        /// The library as the finder offers it: rated songs only, each song once (of two charts the first by key), leaving out
        /// any song the band has, in any chart of it. With no library loaded, every rated song.
        /// </summary>
        public static List<string> Candidates(World world, IEnumerable<string> taken)
        {
            var have = new HashSet<string>(taken ?? Enumerable.Empty<string>());
            var catalog = world.Songs;
            var library = catalog.Library.ToList();
            if (library.Count == 0) return catalog.RatedProfiles().Select(p => p.Key).Where(k => !have.Contains(k)).ToList();
            return library.Where(s => s.Key != null && !catalog.Profile(s).Untagged)
                .GroupBy(s => s.ArtistTitleKey)
                .Where(g => !g.Any(s => have.Contains(s.Key)))
                .Select(g => g.Select(s => s.Key).OrderBy(k => k, StringComparer.Ordinal).First())
                .ToList();
        }

        private static SongProfile ProfileOf(World world, string key)
        {
            var song = world.Songs.Song(key);
            return song != null ? world.Songs.Profile(song) : world.Songs.RatedProfile(key);
        }

        // ---- What the player does ----

        /// <summary>Chooses this steer in place of any other (steers never combine), then deals a fresh batch.</summary>
        public void Push(string steerKey)
        {
            var steer = Steers.FirstOrDefault(s => s.Key == steerKey);
            if (steer == null) return;
            _pressed.Clear();
            _pressed[steer.Key] = SteerStrength;
            _seen.Clear();
            Refill();
        }

        /// <summary>Quieter undoes Louder, Sadder undoes Happier, and the other way round.</summary>
        public static Steer Opposite(Steer steer)
        {
            switch (steer.Key)
            {
                case "quieter": return Steers.First(s => s.Key == "louder");
                case "louder": return Steers.First(s => s.Key == "quieter");
                case "sadder": return Steers.First(s => s.Key == "happier");
                case "happier": return Steers.First(s => s.Key == "sadder");
            }

            return null;
        }

        /// <summary>A fresh batch of songs not shown since the last steer. Starts again from the top once they run out.</summary>
        public void SomethingDifferent()
        {
            foreach (var s in _batch) _seen.Add(s.Key);
            if (Ranked().Count() < BatchSize) _seen.Clear();
            Refill();
        }

        /// <summary>Forgets the steering: back to songs like the band's own.</summary>
        public void BackToOurSound()
        {
            _pressed.Clear();
            _seen.Clear();
            Refill();
        }

        /// <summary>Songs offered on earlier visits: they wait while there are others to show.</summary>
        public void ShownBefore(IEnumerable<string> keys)
        {
            _seen.UnionWith(keys);
            if (Ranked().Count() < BatchSize) _seen.Clear();
            Refill();
        }

        /// <summary>"Not for us": the song goes for this visit and the next best takes its place.</summary>
        public void Drop(string key) => Replace(key);

        /// <summary>The song was taken into the repertoire: it goes, and the next best takes its place.</summary>
        public void Take(string key) => Replace(key);

        private void Replace(string key)
        {
            _gone.Add(key);
            int at = _batch.FindIndex(s => s.Key == key);
            if (at < 0) return;
            _batch.RemoveAt(at);
            var next = Ranked().FirstOrDefault(k => _batch.All(s => s.Key != k) && !SameArtistAsBatch(k));
            next ??= Ranked().FirstOrDefault(k => _batch.All(s => s.Key != k));
            if (next != null) _batch.Insert(at, Suggest(next));
        }

        // ---- Picking ----

        /// <summary>Where the wanted sound is now, in spreads from the library's usual value.</summary>
        public double Target(string id)
        {
            double target = _ourSound.TryGetValue(id, out var z) ? z : 0;
            foreach (var kv in _pressed)
                foreach (var (moved, push) in Steers.First(s => s.Key == kv.Key).Moves)
                    if (moved == id) target += push * Step * kv.Value;
            return target;
        }

        private double Weight(string id)
        {
            double weight = 1;
            foreach (var kv in _pressed)
                foreach (var (moved, push) in Steers.First(s => s.Key == kv.Key).Moves)
                    if (moved == id) weight += SteerWeight * Math.Abs(push) * kv.Value;
            return weight;
        }

        /// <summary>How far the song sounds from what's wanted, as a root mean square in spreads, weighted to the steering.</summary>
        public double Distance(string key)
        {
            var standing = _standing[key];
            double sum = 0, weights = 0;
            foreach (string id in Matched)
            {
                double w = Weight(id);
                double d = (standing.TryGetValue(id, out var z) ? z : 0) - Target(id);
                sum += w * d * d;
                weights += w;
            }

            return Math.Sqrt(sum / weights);
        }

        /// <summary>Every song still on offer this visit, best first.</summary>
        private IEnumerable<string> Ranked()
        {
            var targets = Matched.ToDictionary(id => id, Target);
            var weights = Matched.ToDictionary(id => id, Weight);
            double total = weights.Values.Sum();
            double Score(string key)
            {
                var standing = _standing[key];
                double sum = 0;
                foreach (string id in Matched)
                {
                    double d = (standing.TryGetValue(id, out var z) ? z : 0) - targets[id];
                    sum += weights[id] * d * d;
                }

                return FitWeight * _fit[key] - Math.Sqrt(sum / total);
            }

            return _candidates.Where(k => !_gone.Contains(k) && !_seen.Contains(k))
                .Select(k => (Key: k, Score: Score(k))).OrderByDescending(x => x.Score).ThenBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key);
        }

        private bool SameArtistAsBatch(string key)
        {
            string artist = ArtistOf(key);
            return artist != null && _batch.Any(s => string.Equals(ArtistOf(s.Key), artist, StringComparison.OrdinalIgnoreCase));
        }

        private string ArtistOf(string key) => _world.Songs.Song(key)?.Artist?.Trim();

        private void Refill()
        {
            _batch.Clear();
            var ranked = Ranked().ToList();
            if (_visit != 0)
            {
                int pool = BatchSize * ShuffledBatches;
                ranked = ranked.Take(pool).OrderBy(k => VisitHash(k, _visit)).Concat(ranked.Skip(pool)).ToList();
            }

            // One song an artist in a batch, unless there aren't enough artists to go round.
            foreach (string key in ranked)
            {
                if (_batch.Count >= BatchSize) break;
                if (!SameArtistAsBatch(key)) _batch.Add(Suggest(key));
            }

            foreach (string key in ranked)
            {
                if (_batch.Count >= BatchSize) break;
                if (_batch.All(s => s.Key != key)) _batch.Add(Suggest(key));
            }
        }

        /// <summary>A fixed shuffle (FNV-1a over the key and the visit): the same inputs always give the same order.</summary>
        private static uint VisitHash(string key, int visit)
        {
            uint h = 2166136261;
            foreach (char c in key) h = (h ^ c) * 16777619;
            return (h ^ (uint)visit) * 16777619;
        }

        private Suggestion Suggest(string key) => new Suggestion { Key = key, Fit = _fit[key], Reason = Reason(key) };

        // ---- Why ----

        /// <summary>How close (root mean square, in spreads) one of the band's songs must be to say "like" it.</summary>
        public const double LikeWithin = 0.9;
        /// <summary>How much bigger a difference has to be to get a "but".</summary>
        public const double ButFrom = 0.8;

        /// <summary>attribute -> how a song further up or down it compares ("louder", "quieter"). Null says nothing.</summary>
        public static readonly Dictionary<string, (string Up, string Down)> Comparisons = new Dictionary<string, (string, string)>
        {
            ["energy"] = ("louder", "quieter"),
            ["aggression"] = ("fiercer", "gentler"),
            ["heaviness"] = ("heavier", "lighter"),
            ["melancholy"] = ("sadder", "sunnier"),
            ["euphoria"] = ("happier", null),
            ["melodicism"] = ("more tuneful", null),
            ["catchiness"] = ("catchier", null),
            ["epicness"] = ("bigger", null),
            ["danceability"] = ("more dancey", null),
        };

        public const string LoveIt = "Your crowd would love this.";
        public const string LoveItHere = "People round here would love this.";

        /// <summary>Why the song is offered, in a few words.</summary>
        public string Reason(string key)
        {
            double fit = _fit[key];
            var like = Like(key);
            if (like != null) return like;
            if (fit >= SongPicks.FitBands[0].AtLeast) return _hasFans ? LoveIt : LoveItHere;

            if (fit >= SongPicks.FitBands[1].AtLeast) return _hasFans ? "A good fit for your crowd." : "A good fit round here.";
            if (IsSteered) return "Just what you asked for.";
            return fit >= SongPicks.FitBands[2].AtLeast ? "Worth a try." : "Something a bit different.";
        }

        /// <summary>"Like Paint's Peeling, but bigger.", or null when none of the band's songs is close.</summary>
        private string Like(string key)
        {
            if (_ours.Count == 0) return null;
            var standing = _standing[key];
            double Gap(IReadOnlyDictionary<string, double> other) =>
                Math.Sqrt(Matched.Average(id => Math.Pow((standing.TryGetValue(id, out var a) ? a : 0) - (other.TryGetValue(id, out var b) ? b : 0), 2)));
            var nearest = _ours.Select(o => (o.Title, o.Standing, Gap: Gap(o.Standing))).OrderBy(o => o.Gap).ThenBy(o => o.Title, StringComparer.Ordinal).First();
            if (nearest.Gap > LikeWithin || string.IsNullOrEmpty(nearest.Title)) return null;

            string but = null;
            double biggest = ButFrom;
            foreach (var kv in Comparisons)
            {
                double d = (standing.TryGetValue(kv.Key, out var a) ? a : 0) - (nearest.Standing.TryGetValue(kv.Key, out var b) ? b : 0);
                string word = d > 0 ? kv.Value.Up : kv.Value.Down;
                if (word == null || Math.Abs(d) <= biggest) continue;
                biggest = Math.Abs(d);
                but = word;
            }

            if (but != null) return "Like " + nearest.Title + ", but " + but + ".";
            char last = nearest.Title[nearest.Title.Length - 1];
            return "Like " + nearest.Title + (last == '!' || last == '?' || last == '.' ? "" : ".");
        }
    }
}
