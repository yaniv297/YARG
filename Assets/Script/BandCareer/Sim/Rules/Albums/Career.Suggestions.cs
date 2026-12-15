using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public enum TrackReadiness
    {
        Mastered,
        InRepertoire,
        NotAdopted,
    }

    /// <summary>A library song that would fit the record so far. Words only: no score, no rank.</summary>
    public sealed class TrackSuggestion
    {
        public string SongKey;
        public string Artist;
        public string Title;
        public TrackReadiness Readiness;
        /// <summary>The song's existing recording, offered as itself; null when it would be a new one.</summary>
        public int? RecordingId;
        public string Reason;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// Up to album.suggestCount library songs, mastered or not, that would fit the record so far (specs/S3-albums.md
        /// "Track picking"): close to its profile's averages (its spread allowed, so an eclectic record accepts more) and to the
        /// scenes it fits best. Nothing before album.suggestAfterTracks tracks. Leaves out the tracklist, recordings already on
        /// another EP or album and anything that would take an artist past album.maxTracksPerArtist (whether or not the
        /// tracklist enforces it). Untagged songs only fill in when nothing else fits. It says nothing about the chosen tracks.
        /// </summary>
        public IReadOnlyList<TrackSuggestion> SuggestTracks(CareerState state, int projectId)
        {
            var t = Tuning.Album;
            var st = t.Suggest;
            var p = Project(state, projectId);
            var result = new List<TrackSuggestion>();
            if (p.Tracks.Count < Math.Max(1, t.SuggestAfterTracks) || t.SuggestCount <= 0) return result;

            var trackRecs = p.Tracks.Select(id => state.Recordings.First(r => r.Id == id)).ToList();
            var chosen = new HashSet<string>(trackRecs.Select(r => r.SongKey));
            var profile = AlbumProfileOf(state, projectId);
            var albumMoods = AlbumWords.Moods(profile, t.Profile);
            bool eclectic = AlbumWords.Shape(profile, t.Profile) == AlbumShape.Eclectic;
            var ids = World.Songs.AttributeIds;

            // The scenes the record fits best so far: length-weighted fit of its tracks.
            var tracks = ProfileTracks(state, p.Tracks);
            double minutes = Math.Max(1e-9, tracks.Sum(x => x.Minutes));
            var scenes = World.Scenes
                .Select(sc => (scene: sc, fit: tracks.Sum(x => x.Minutes * Fit.Of(x.Song, sc)) / minutes))
                .Where(x => x.fit > 0)
                .OrderByDescending(x => x.fit).ThenBy(x => x.scene.Id, StringComparer.Ordinal)
                .Take(Math.Max(0, st.Scenes))
                .Select(x => x.scene)
                .ToList();

            var artistCount = new Dictionary<string, int>();
            foreach (var r in trackRecs)
            {
                string a = SongKey.Normalize(ArtistOf(state, r.SongKey));
                if (a.Length > 0) artistCount[a] = (artistCount.TryGetValue(a, out var n) ? n : 0) + 1;
            }

            var songs = new Dictionary<string, LibrarySong>();
            foreach (var s in World.Songs.Library) if (s?.Key != null) songs[s.Key] = s;
            foreach (var e in state.Repertoire.Values) if (e?.Song?.Key != null) songs[e.Song.Key] = e.Song;

            var tagged = new List<(LibrarySong song, SongProfile prof, double order, SceneDef scene)>();
            var untagged = new List<(LibrarySong song, SongProfile prof, double order, SceneDef scene)>();
            foreach (var song in songs.Values.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                if (chosen.Contains(song.Key)) continue;
                string artist = SongKey.Normalize(song.Artist);
                if (artist.Length > 0 && artistCount.TryGetValue(artist, out var already) && already >= t.MaxTracksPerArtist) continue;
                var rec = state.Recordings.FirstOrDefault(r => r.SongKey == song.Key);
                if (rec != null && rec.AppearsOn.Any(id => state.Releases.Any(x => x.Id == id && x.Kind != ReleaseKind.Single))) continue;

                var prof = World.Songs.Profile(song);
                // Weighted root-mean-square distance: what makes the record distinctive (far from the middle) counts more.
                double sum = 0, weights = 0;
                foreach (var a in ids)
                {
                    var shape = profile[a];
                    double allowed = Math.Max(st.MinSpread, st.SpreadAllowance * shape.Variation);
                    double z = (prof[a] - shape.Average) / Math.Max(1e-9, allowed);
                    double w = 1 + st.DistinctWeight * Math.Abs(shape.Average - SongCatalog.Neutral) / SongCatalog.Neutral;
                    sum += w * z * z;
                    weights += w;
                }

                double distance = Math.Sqrt(sum / Math.Max(1e-9, weights));
                if (distance > st.MaxDistance) continue;
                SceneDef best = null;
                double bestFit = 0;
                foreach (var sc in scenes)
                {
                    double f = Fit.Of(prof, sc);
                    if (best == null || f > bestFit)
                    {
                        best = sc;
                        bestFit = f;
                    }
                }

                var entry = (song, prof, distance - st.SceneWeight * Math.Max(0, bestFit), bestFit >= st.SceneReasonFit ? best : null);
                (prof.Untagged ? untagged : tagged).Add(entry);
            }

            var picks = new List<string>();
            foreach (var c in tagged.OrderBy(x => x.order).Concat(untagged.OrderBy(x => x.order)))
            {
                if (result.Count >= t.SuggestCount) break;
                // The list itself keeps to the cap too.
                string artist = SongKey.Normalize(c.song.Artist);
                if (artist.Length > 0)
                {
                    int n = artistCount.TryGetValue(artist, out var k) ? k : 0;
                    if (n >= t.MaxTracksPerArtist) continue;
                    artistCount[artist] = n + 1;
                }

                var rec = state.Recordings.FirstOrDefault(r => r.SongKey == c.song.Key);
                var readiness = state.Repertoire.TryGetValue(c.song.Key, out var entry)
                    ? RepertoireRules.IsMastered(entry, Tuning) ? TrackReadiness.Mastered : TrackReadiness.InRepertoire
                    : TrackReadiness.NotAdopted;
                var rng = Rng.For(state.Seed, "suggest", projectId, c.song.Key);
                string reason = Reason(c.prof, c.scene, albumMoods, eclectic, ref rng, picks);
                picks.Insert(0, reason);
                result.Add(new TrackSuggestion
                {
                    SongKey = c.song.Key, Artist = c.song.Artist, Title = c.song.Title, Readiness = readiness, RecordingId = rec?.Id, Reason = reason,
                });
            }

            return result;
        }

        private string Reason(SongProfile song, SceneDef scene, List<AlbumMood> albumMoods, bool eclectic, ref Rng rng, List<string> recent)
        {
            var songMoods = AlbumWords.Moods(a => World.Songs.AttributeIds.Contains(a) ? song[a] : (double?) null, Tuning.Album.Profile);
            foreach (var m in albumMoods)
                if (songMoods.Contains(m)) return WordVariety.Pick(AlbumWordTemplates.SuggestMood[(int) m], ref rng, recent);
            if (scene != null) return AlbumWords.Fill(WordVariety.Pick(AlbumWordTemplates.SuggestScene, ref rng, recent), scene: SceneWord(scene));
            if (eclectic) return WordVariety.Pick(AlbumWordTemplates.SuggestRange, ref rng, recent);
            return WordVariety.Pick(AlbumWordTemplates.SuggestSound, ref rng, recent);
        }

        private static string SceneWord(SceneDef scene)
        {
            string name = scene.Name ?? scene.Id;
            return name.Length > 1 && char.IsUpper(name[0]) && char.IsLower(name[1]) ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name;
        }
    }
}
