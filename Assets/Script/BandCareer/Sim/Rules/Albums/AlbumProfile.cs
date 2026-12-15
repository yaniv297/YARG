using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One attribute across a record. All on the 0..10 attribute scale.</summary>
    public sealed class AttributeShape
    {
        /// <summary>Weighted by track length, with extra weight on the opener, the singles and the closer.</summary>
        public double Average;
        /// <summary>The spread across tracks: length-weighted standard deviation.</summary>
        public double Variation;
        /// <summary>Development: the change from the first track to the last (length-weighted regression over the running time).</summary>
        public double Slope;
        /// <summary>Where the highest track sits in the running time, 0 (start) to 1 (end).</summary>
        public double PeakAt;
        public double First;
        public double Last;
        public double Peak;
    }

    /// <summary>
    /// The album profile (specs/S3-albums.md "Album profile"): for each attribute its average, variation and development.
    /// Hidden numbers; the player only ever sees the sound in words. A read model, never saved.
    /// </summary>
    public sealed class AlbumProfile
    {
        public int Tracks;
        public double Minutes;
        public Dictionary<string, AttributeShape> Attributes = new Dictionary<string, AttributeShape>();

        public AttributeShape this[string attribute] => Attributes.TryGetValue(attribute, out var a) ? a : new AttributeShape();

        public bool Has(string attribute) => Attributes.ContainsKey(attribute);

        internal sealed class Track
        {
            public SongProfile Song;
            public double Minutes;
            public bool Face;
        }

        internal static AlbumProfile Of(IReadOnlyList<string> attributeIds, IReadOnlyList<Track> tracks, double faceWeight)
        {
            var p = new AlbumProfile { Tracks = tracks.Count, Minutes = tracks.Sum(x => x.Minutes) };
            if (tracks.Count == 0) return p;

            double total = Math.Max(1e-9, p.Minutes);
            var pos = new double[tracks.Count];
            double run = 0;
            for (int i = 0; i < tracks.Count; i++)
            {
                pos[i] = (run + tracks[i].Minutes / 2) / total;
                run += tracks[i].Minutes;
            }

            double lenSum = tracks.Sum(x => x.Minutes);
            double posMean = Enumerable.Range(0, tracks.Count).Sum(i => tracks[i].Minutes * pos[i]) / Math.Max(1e-9, lenSum);
            double posVar = Enumerable.Range(0, tracks.Count).Sum(i => tracks[i].Minutes * (pos[i] - posMean) * (pos[i] - posMean));

            foreach (var id in attributeIds)
            {
                var v = tracks.Select(x => x.Song[id]).ToArray();
                double faceSum = 0, faceW = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    double w = tracks[i].Minutes * (tracks[i].Face ? faceWeight : 1);
                    faceSum += w * v[i];
                    faceW += w;
                }

                double mean = Enumerable.Range(0, v.Length).Sum(i => tracks[i].Minutes * v[i]) / Math.Max(1e-9, lenSum);
                double variance = Enumerable.Range(0, v.Length).Sum(i => tracks[i].Minutes * (v[i] - mean) * (v[i] - mean)) / Math.Max(1e-9, lenSum);
                double cov = Enumerable.Range(0, v.Length).Sum(i => tracks[i].Minutes * (pos[i] - posMean) * (v[i] - mean));
                int peak = 0;
                for (int i = 1; i < v.Length; i++)
                    if (v[i] > v[peak]) peak = i;

                p.Attributes[id] = new AttributeShape
                {
                    Average = faceW > 0 ? faceSum / faceW : mean,
                    Variation = Math.Sqrt(Math.Max(0, variance)),
                    Slope = posVar > 1e-12 ? cov / posVar : 0,
                    PeakAt = pos[peak],
                    First = v[0],
                    Last = v[v.Length - 1],
                    Peak = v[peak],
                };
            }

            return p;
        }
    }

    public sealed partial class Career
    {
        /// <summary>The profile of a project's current tracklist, in its running order.</summary>
        public AlbumProfile AlbumProfileOf(CareerState state, int projectId) =>
            AlbumProfile.Of(World.Songs.AttributeIds, ProfileTracks(state, Project(state, projectId).Tracks), Tuning.Album.FaceWeight);

        internal List<AlbumProfile.Track> ProfileTracks(CareerState state, IReadOnlyList<int> recordingIds) => AlbumTracks.Of(World, state, recordingIds);
    }

    /// <summary>Song lookups for album rules that run outside a Career (the weekly model, the press).</summary>
    internal static class AlbumTracks
    {
        internal static SongProfile Profile(World world, CareerState s, string songKey) =>
            s.Repertoire.TryGetValue(songKey, out var e) ? world.Songs.Profile(e.Song) : world.Songs.Profile(songKey);

        internal static double Minutes(World world, CareerState s, string songKey)
        {
            var song = s.Repertoire.TryGetValue(songKey, out var e) ? e.Song : world.Songs.Song(songKey);
            return song != null && song.LengthSeconds > 0 ? song.Minutes : world.Tuning.Album.DefaultTrackMinutes;
        }

        /// <summary>The tracks for a profile, in running order; the opener, the singles and the closer are its face.</summary>
        internal static List<AlbumProfile.Track> Of(World world, CareerState s, IReadOnlyList<int> recordingIds)
        {
            var list = new List<AlbumProfile.Track>();
            for (int i = 0; i < recordingIds.Count; i++)
            {
                var rec = s.Recordings.First(r => r.Id == recordingIds[i]);
                bool single = rec.AppearsOn.Any(id => s.Releases.Any(x => x.Id == id && x.Kind == ReleaseKind.Single));
                list.Add(new AlbumProfile.Track
                {
                    Song = Profile(world, s, rec.SongKey),
                    Minutes = Minutes(world, s, rec.SongKey),
                    Face = i == 0 || i == recordingIds.Count - 1 || single,
                });
            }

            return list;
        }

        internal static AlbumProfile ProfileOf(World world, CareerState s, IReadOnlyList<int> recordingIds) =>
            AlbumProfile.Of(world.Songs.AttributeIds, Of(world, s, recordingIds), world.Tuning.Album.FaceWeight);
    }
}
