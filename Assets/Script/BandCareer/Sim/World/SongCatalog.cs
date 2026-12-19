using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Facts about a library song, supplied by the game (from YARG) or by tests and GigSim.</summary>
    public sealed class LibrarySong
    {
        public string Key;
        public string Artist;
        public string Title;
        public string Genre;
        public double LengthSeconds;

        public double Minutes => LengthSeconds / 60.0;

        /// <summary>The artist|title key, used when the primary key differs between machines.</summary>
        public string ArtistTitleKey => SongKey.From(null, null, Artist, Title);
    }

    /// <summary>One entry of song_attributes.json (rated offline).</summary>
    public sealed class RatedSong
    {
        public string Key;
        public string Artist;
        public string Title;
        public string Genre;
        public Dictionary<string, double> Values = new Dictionary<string, double>();
        /// <summary>MONEY T126: how much the recording needs (1 minimal ... 5 orchestral), null = not rated.</summary>
        public int? RecordingDemands;
    }

    /// <summary>The hidden musical profile the simulation uses for a song.</summary>
    public sealed class SongProfile
    {
        public string Key;
        /// <summary>attribute id -> 0..10, complete for every known attribute.</summary>
        public IReadOnlyDictionary<string, double> Values;
        /// <summary>True when the song had no rating at all and uses its genre's average.</summary>
        public bool Untagged;
        /// <summary>The library or rating genre (lowercase), or null. A modest hint for scene taste.</summary>
        public string Genre;

        /// <summary>
        /// MONEY T126: what recording it takes, 1-5 (1 minimal, like Pink Moon; 2 a standard band; 3 extra instruments and
        /// overdubs; 4 extensive layering or specialist instruments; 5 large ensembles or orchestration). Rated separately,
        /// never derived from complexity or musicianship and never a genre average: an unrated song is a standard band (2).
        /// </summary>
        public int RecordingDemands = SongCatalog.DefaultRecordingDemands;

        public double this[string attribute] => Values.TryGetValue(attribute, out var v) ? v : SongCatalog.Neutral;
    }

    /// <summary>
    /// Looks up a song's attributes: by key, then by normalized artist|title, then the genre's average
    /// (flagged untagged). Missing single attributes (an older rating) are filled from the genre average.
    /// </summary>
    public sealed class SongCatalog
    {
        public const double Neutral = 5.0;
        /// <summary>MONEY T126: an unrated song records like a standard band.</summary>
        public const int DefaultRecordingDemands = 2;

        private static int Demands(RatedSong r) => r?.RecordingDemands is int d ? Math.Max(1, Math.Min(5, d)) : DefaultRecordingDemands;

        private readonly IReadOnlyList<string> _attributeIds;
        private readonly Dictionary<string, RatedSong> _byKey = new Dictionary<string, RatedSong>();
        private readonly Dictionary<string, RatedSong> _byArtistTitle = new Dictionary<string, RatedSong>();
        private readonly Dictionary<string, Dictionary<string, double>> _genreAverage = new Dictionary<string, Dictionary<string, double>>();
        private readonly Dictionary<string, double> _overallAverage;
        private readonly Dictionary<string, LibrarySong> _library = new Dictionary<string, LibrarySong>();

        public SongCatalog(IReadOnlyList<string> attributeIds, IEnumerable<RatedSong> rated, IEnumerable<LibrarySong> library = null)
        {
            _attributeIds = attributeIds;
            var ratedList = rated?.ToList() ?? new List<RatedSong>();
            foreach (var r in ratedList)
            {
                if (!string.IsNullOrEmpty(r.Key)) _byKey[r.Key] = r;
                var at = SongKey.From(null, null, r.Artist, r.Title);
                if (at != "at:|") _byArtistTitle[at] = r;
            }

            foreach (var group in ratedList.Where(r => !string.IsNullOrEmpty(r.Genre)).GroupBy(r => r.Genre.ToLowerInvariant()))
            {
                _genreAverage[group.Key] = Average(group);
            }

            _overallAverage = Average(ratedList);

            if (library != null)
            {
                foreach (var song in library) _library[song.Key] = song;
            }
        }

        /// <summary>The player's own corrections to a song's rating (key -> attribute -> 0..10), used in place of the rated value.</summary>
        private readonly Dictionary<string, Dictionary<string, double>> _fixes = new Dictionary<string, Dictionary<string, double>>();

        public IReadOnlyDictionary<string, Dictionary<string, double>> Fixes => _fixes;

        /// <summary>Sets the player's values for a song (only what they changed); null or empty takes the correction away.</summary>
        public void SetFix(string key, Dictionary<string, double> values)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (values == null || values.Count == 0) _fixes.Remove(key);
            else _fixes[key] = new Dictionary<string, double>(values);
        }

        private void ApplyFix(string key, Dictionary<string, double> values)
        {
            if (key == null || !_fixes.TryGetValue(key, out var fix)) return;
            foreach (var kv in fix) if (values.ContainsKey(kv.Key)) values[kv.Key] = Math.Max(0, Math.Min(10, kv.Value));
        }

        public IEnumerable<LibrarySong> Library => _library.Values;

        public LibrarySong Song(string key) => _library.TryGetValue(key, out var s) ? s : null;

        public SongProfile Profile(LibrarySong song)
        {
            if (song == null) throw new ArgumentNullException(nameof(song));
            RatedSong rated = null;
            if (song.Key != null) _byKey.TryGetValue(song.Key, out rated);
            if (rated == null) _byArtistTitle.TryGetValue(song.ArtistTitleKey, out rated);

            var fallback = GenreAverage(song.Genre ?? rated?.Genre);
            var values = new Dictionary<string, double>();
            foreach (var id in _attributeIds)
            {
                if (rated != null && rated.Values.TryGetValue(id, out var v)) values[id] = v;
                else values[id] = fallback.TryGetValue(id, out var g) ? g : Neutral;
            }

            ApplyFix(song.Key, values);
            var genre = song.Genre ?? rated?.Genre;
            return new SongProfile { Key = song.Key, Values = values, Untagged = rated == null, Genre = genre?.ToLowerInvariant(), RecordingDemands = Demands(rated) };
        }

        public IReadOnlyList<string> AttributeIds => _attributeIds;

        /// <summary>Every rated song's profile, whether or not it is in the library (scene references, statistics).</summary>
        public IEnumerable<SongProfile> RatedProfiles() => _byKey.Values.OrderBy(r => r.Key, StringComparer.Ordinal).Select(RatedProfile);

        /// <summary>A rated song's profile by key, library or not; null if it was never rated.</summary>
        public SongProfile RatedProfile(string key) => key != null && _byKey.TryGetValue(key, out var r) ? RatedProfile(r) : null;

        private SongProfile RatedProfile(RatedSong rated)
        {
            var fallback = GenreAverage(rated.Genre);
            var values = new Dictionary<string, double>();
            foreach (var id in _attributeIds)
            {
                if (rated.Values.TryGetValue(id, out var v)) values[id] = v;
                else values[id] = fallback.TryGetValue(id, out var g) ? g : Neutral;
            }

            ApplyFix(rated.Key, values);
            return new SongProfile { Key = rated.Key, Values = values, Untagged = false, Genre = rated.Genre?.ToLowerInvariant(), RecordingDemands = Demands(rated) };
        }

        public SongProfile Profile(string key)
        {
            var song = Song(key) ?? throw new KeyNotFoundException("song " + key + " is not in the library");
            return Profile(song);
        }

        private Dictionary<string, double> GenreAverage(string genre)
        {
            if (genre != null && _genreAverage.TryGetValue(genre.ToLowerInvariant(), out var avg)) return avg;
            return _overallAverage;
        }

        private Dictionary<string, double> Average(IEnumerable<RatedSong> songs)
        {
            var sums = new Dictionary<string, double>();
            var counts = new Dictionary<string, int>();
            foreach (var s in songs)
            {
                foreach (var kv in s.Values)
                {
                    sums[kv.Key] = (sums.TryGetValue(kv.Key, out var t) ? t : 0) + kv.Value;
                    counts[kv.Key] = (counts.TryGetValue(kv.Key, out var c) ? c : 0) + 1;
                }
            }

            var result = new Dictionary<string, double>();
            foreach (var id in _attributeIds)
            {
                result[id] = counts.TryGetValue(id, out var n) && n > 0 ? sums[id] / n : Neutral;
            }

            return result;
        }
    }
}
