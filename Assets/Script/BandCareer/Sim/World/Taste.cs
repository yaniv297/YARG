using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// A scene's compiled taste (S1-rules 4.6, "hybrid scene model"). Compatibility = how likely the scene's people
    /// are to enjoy a song if they hear it, −1..+1:
    /// <code>
    /// fit = wRef × reference + wTrait × traits + wGenre × genre      (clamped)
    /// reference = tanh(z(softmax over reference songs of −distance) / refScale + openness)
    /// traits    = weighted mean of 0 inside a range, down to −1 at traitFalloff points outside   (objections only)
    /// genre     = the scene's hint for the song's genre, 0 if unlisted
    /// </code>
    /// Distances are taken on attributes standardized over the rated library, so uniformly inflated or deflated
    /// ratings don't move the result. The soft-max lets a song fit by strongly resembling ONE branch rather than the
    /// average of all of them. z() standardizes the reference score over the rated library per scene.
    /// </summary>
    internal sealed class SceneTaste
    {
        private readonly SceneDef _scene;
        private readonly TasteTuning _t;
        private readonly IReadOnlyList<string> _attributes;
        private readonly double[] _mean, _sd;
        private readonly List<(string branch, string key, double[] z)> _refs = new List<(string, string, double[])>();
        private double _refMean, _refSd = 1;
        private readonly Dictionary<string, double> _cache = new Dictionary<string, double>();

        private SceneTaste(SceneDef scene, TasteTuning t, IReadOnlyList<string> attributes, double[] mean, double[] sd)
        {
            _scene = scene;
            _t = t;
            _attributes = attributes;
            _mean = mean;
            _sd = sd;
        }

        /// <summary>Compiles every scene with reference songs; returns the reference keys that have no rating.</summary>
        internal static IReadOnlyList<string> CompileAll(World world)
        {
            var missing = new List<string>();
            if (world.Songs == null || world.Scenes == null) return missing;
            var attributes = world.Songs.AttributeIds;
            var rated = world.Songs.RatedProfiles().ToList();
            if (rated.Count < 2 || attributes.Count == 0) return missing;

            int n = attributes.Count;
            var mean = new double[n];
            var sd = new double[n];
            for (int i = 0; i < n; i++)
            {
                var v = rated.Select(p => p[attributes[i]]).ToList();
                mean[i] = v.Average();
                double var = v.Sum(x => (x - mean[i]) * (x - mean[i])) / v.Count;
                sd[i] = var > 1e-9 ? Math.Sqrt(var) : 1;
            }

            foreach (var scene in world.Scenes)
            {
                scene.Taste = null;
                if (scene.Branches == null || scene.Branches.Count == 0) continue;
                var taste = new SceneTaste(scene, world.Tuning.Taste, attributes, mean, sd);
                foreach (var branch in scene.Branches)
                {
                    foreach (var key in branch.Songs)
                    {
                        var p = world.Songs.RatedProfile(key);
                        if (p == null) missing.Add(scene.Id + ": " + key);
                        else taste._refs.Add((branch.Name, key, taste.Z(p)));
                    }
                }

                if (taste._refs.Count == 0) continue;
                var raw = rated.Select(p => taste.RefRaw(taste.Z(p), out _)).ToList();
                taste._refMean = raw.Average();
                double rv = raw.Sum(x => (x - taste._refMean) * (x - taste._refMean)) / raw.Count;
                taste._refSd = rv > 1e-12 ? Math.Sqrt(rv) : 1;
                scene.Taste = taste;
            }

            return missing;
        }

        internal double Fit(SongProfile song)
        {
            if (song.Key != null && _cache.TryGetValue(song.Key, out var cached)) return cached;
            double fit = Compute(song, null);
            if (song.Key != null) _cache[song.Key] = fit;
            return fit;
        }

        /// <summary>The branch whose reference songs the song is closest to (albums use it for a branch's album-shape taste).</summary>
        internal string NearestBranch(SongProfile song)
        {
            RefRaw(Z(song), out var nearest);
            return nearest;
        }

        internal Breakdown Explain(SongProfile song)
        {
            var bd = new Breakdown("fit " + _scene.Id);
            bd.Value = Compute(song, bd);
            return bd;
        }

        private double Compute(SongProfile song, Breakdown bd)
        {
            double raw = RefRaw(Z(song), out var nearest);
            double reference = Math.Tanh((raw - _refMean) / _refSd / _t.RefScale + _scene.Openness);

            double traitSum = 0, traitWeight = 0;
            Breakdown traitPart = bd?.Add("traits", 0, "objections only");
            foreach (var kv in _scene.Traits)
            {
                double v = song[kv.Key];
                double outside = Math.Max(0, Math.Max(kv.Value.Min - v, v - kv.Value.Max));
                double score = -Math.Min(1, outside / _t.TraitFalloff);
                traitSum += kv.Value.Weight * score;
                traitWeight += kv.Value.Weight;
                if (traitPart != null && score < 0)
                    traitPart.Add(kv.Key, score, Num(v) + " outside " + Num(kv.Value.Min) + "-" + Num(kv.Value.Max));
            }

            double traits = traitWeight > 0 ? traitSum / traitWeight : 0;
            double genre = song.Genre != null && _scene.Genres.TryGetValue(song.Genre, out var g) ? g : 0;
            double fit = Math.Max(-1, Math.Min(1, _t.WRef * reference + _t.WTrait * traits + _t.WGenre * genre));

            if (bd != null)
            {
                bd.Add("reference", reference, "closest branch: " + nearest);
                traitPart.Value = traits;
                bd.Add("genre", genre, song.Genre ?? "no genre");
            }

            return fit;
        }

        /// <summary>Soft-max of −distance over the reference songs (≈ the nearest one); also names the nearest branch.</summary>
        private double RefRaw(double[] z, out string nearestBranch)
        {
            double best = double.NegativeInfinity;
            nearestBranch = null;
            var sims = new double[_refs.Count];
            for (int i = 0; i < _refs.Count; i++)
            {
                sims[i] = -Distance(z, _refs[i].z);
                if (sims[i] > best)
                {
                    best = sims[i];
                    nearestBranch = _refs[i].branch;
                }
            }

            double sum = 0;
            foreach (var s in sims) sum += Math.Exp((s - best) / _t.Tau);
            return best + _t.Tau * Math.Log(sum / sims.Length);
        }

        private double[] Z(SongProfile p)
        {
            var z = new double[_attributes.Count];
            for (int i = 0; i < z.Length; i++) z[i] = (p[_attributes[i]] - _mean[i]) / _sd[i];
            return z;
        }

        private static double Distance(double[] a, double[] b)
        {
            double sum = 0;
            for (int i = 0; i < a.Length; i++) sum += (a[i] - b[i]) * (a[i] - b[i]);
            return Math.Sqrt(sum / a.Length);
        }

        private static string Num(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
