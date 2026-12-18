using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>What the order of a set did to the gig, part by part (gig reaction points). For the breakdown and the report.</summary>
    public sealed class SetOrderResult
    {
        /// <summary>The plain length-weighted mean of the songs' reactions.</summary>
        public double Plain;
        /// <summary>The gig's reaction with the order counted (before the short-set penalty and the clamp).</summary>
        public double Total;
        /// <summary>Total minus Plain.</summary>
        public double Effect => Total - Plain;
        /// <summary>What the opener did: its extra weight and the mood it set.</summary>
        public double Opener;
        /// <summary>What the closer did: its extra weight and whether it was the kind of ending this crowd loves.</summary>
        public double Closer;
        /// <summary>The running mood nudging each song.</summary>
        public double Momentum;
        /// <summary>Runs this crowd enjoyed (never below 0) and runs that tired it (never above 0).</summary>
        public double Enjoyed, Tired;
        /// <summary>The scene and kind of song ("loud", "quiet", "catchy") behind the biggest enjoyed and tiring run, or null.</summary>
        public string EnjoyedScene, EnjoyedKind, TiredScene, TiredKind;
        /// <summary>How well the closer suits this crowd's taste in endings, 0..1 (0.5 = no leaning).</summary>
        public double CloserFit = 0.5;
        /// <summary>Index of the opener and the closer among the songs, or -1 when there is none (too short a set, cut short).</summary>
        public int OpenerAt = -1, CloserAt = -1;
    }

    /// <summary>
    /// V4 set order (Yaniv, 2026-12-18): the order of a set moves the gig a little. Per-song reactions never change, only
    /// the gig's total (so "how it went down" per song stays exactly what the gig counts). Pure.
    /// - The opener counts extra and sets the crowd's starting mood; the closer counts extra in how the night is remembered,
    ///   a bit more when it is the kind of ending this crowd loves (scenes.json pacing.closer).
    /// - Momentum: a running mood follows the reactions (up readily, down slowly: a won-over crowd forgives a dip); each
    ///   song after the opener is nudged by the mood before it, against the set's own mean, so momentum moves things around
    ///   rather than adding to every gig.
    /// - Runs: each scene has a run it enjoys and a run that tires it (scenes.json pacing), weighted by its share of the
    ///   crowd. Nothing rewards variety or sameness by itself.
    /// </summary>
    public static class SetOrder
    {
        public const string Loud = "loud", Quiet = "quiet", Catchy = "catchy";

        /// <summary>
        /// What the order of a played gig's set did, from its slots and crowd. The gig and its report both read it, so they
        /// agree. <paramref name="state"/> only needs the band's repertoire (before or after the gig).
        /// </summary>
        public static SetOrderResult Of(World world, CareerState state, GigResult r)
        {
            var heard = r.Slots.Where(s => s.Reaction != null).ToList();
            var profiles = heard.Select(s => ProfileOf(world, state, s.SongKey)).ToList();
            bool complete = !r.CutShort && heard.Count == r.Slots.Count;
            return Work(world, Shares(r.Crowd), heard.Select(s => s.Reaction).ToList(), profiles, complete);
        }

        /// <summary>A song's profile, found as Reception.React finds it.</summary>
        public static SongProfile ProfileOf(World world, CareerState state, string songKey)
        {
            RepertoireEntry entry = null;
            state?.Repertoire.TryGetValue(songKey, out entry);
            return entry != null ? world.Songs.Profile(entry.Song) : world.Songs.Profile(songKey);
        }

        /// <summary>The scenes' shares of tonight's crowd (mates left out). Empty when nobody came for a scene.</summary>
        public static Dictionary<string, double> Shares(Crowd crowd)
        {
            var shares = new Dictionary<string, double>();
            if (crowd == null) return shares;
            double all = crowd.Segments.Where(s => s.SceneId != null).Sum(s => (double) s.Count);
            if (all <= 0) return shares;
            foreach (var seg in crowd.Segments.Where(s => s.SceneId != null))
                shares[seg.SceneId] = (shares.TryGetValue(seg.SceneId, out var v) ? v : 0) + seg.Count / all;
            return shares;
        }

        /// <summary>A venue's usual crowd (its booking weights), for the setlist hint before anyone has come.</summary>
        public static Dictionary<string, double> Shares(VenueDef venue)
        {
            var shares = new Dictionary<string, double>();
            if (venue == null) return shares;
            double all = venue.Scenes.Values.Where(v => v > 0).Sum();
            if (all <= 0) return shares;
            foreach (var kv in venue.Scenes.Where(kv => kv.Value > 0)) shares[kv.Key] = kv.Value / all;
            return shares;
        }

        /// <summary>Whether a song is of a kind: "loud", "quiet" or "catchy". An unknown song or kind is none.</summary>
        public static bool Is(SetOrderTuning t, SongProfile p, string kind)
        {
            if (p == null || kind == null) return false;
            switch (kind)
            {
                case Loud: return p["energy"] >= t.LoudAt;
                case Quiet: return p["energy"] <= t.QuietAt;
                case Catchy: return (p["catchiness"] + p["sing_along"]) / 2 >= t.CatchyAt;
                default: return false;
            }
        }

        /// <summary>The crowd's mood after a song with this reaction. The opener sets the tone; later it rises readily and falls slowly.</summary>
        public static double MoodAfter(SetOrderTuning t, double mood, double reaction, bool opener)
        {
            double rate = opener ? t.OpenerMood : reaction >= mood ? t.MoodUp : t.MoodDown;
            return Math.Max(-1, Math.Min(1, mood + (reaction - mood) * rate));
        }

        /// <summary>How well a song suits these scenes' taste in closers, 0..1; 0.5 when none of them has one.</summary>
        public static double CloserFit(World world, IReadOnlyDictionary<string, double> shares, SongProfile p)
        {
            if (p == null || shares == null) return 0.5;
            double sum = 0, weight = 0;
            foreach (var kv in shares)
            {
                var taste = Pacing(world, kv.Key)?.Closer;
                if (taste == null || taste.Count == 0) continue;
                double tw = taste.Values.Sum(Math.Abs);
                if (tw <= 0) continue;
                double fit = taste.Sum(a => a.Value * p[a.Key] / 10.0) / tw;
                sum += kv.Value * Math.Max(0, Math.Min(1, fit));
                weight += kv.Value;
            }

            return weight <= 0 ? 0.5 : sum / weight;
        }

        /// <summary>
        /// The order's effect on a set. <paramref name="songs"/> are the reactions heard, in order (skips included);
        /// <paramref name="profiles"/> the songs' profiles in the same order (null entries allowed). <paramref name="complete"/>
        /// is false when the set stopped early: then the last song heard isn't a closer.
        /// </summary>
        public static SetOrderResult Work(World world, IReadOnlyDictionary<string, double> shares, IReadOnlyList<SongReaction> songs,
            IReadOnlyList<SongProfile> profiles, bool complete)
        {
            var t = world.Tuning.Reception.SetOrder;
            var r = new SetOrderResult();
            if (songs == null || songs.Count == 0) return r;
            shares = shares ?? new Dictionary<string, double>();
            int n = songs.Count;
            r.OpenerAt = n >= 2 && songs[0].Outcome != SlotOutcome.Skipped ? 0 : -1;
            r.CloserAt = complete && n >= 3 && songs[n - 1].Outcome != SlotOutcome.Skipped ? n - 1 : -1;
            if (r.CloserAt >= 0) r.CloserFit = CloserFit(world, shares, ProfileAt(profiles, n - 1));

            double minutes = songs.Sum(s => s.Minutes);
            r.Plain = minutes <= 0 ? 0 : songs.Sum(s => s.Reaction * s.Minutes) / minutes;
            Runs(world, t, shares, songs, profiles, minutes, r, out var pace);

            r.Total = Sum(t, songs, pace, r, true, true, true);
            r.Opener = r.Total - Sum(t, songs, pace, r, false, true, true);
            r.Closer = r.Total - Sum(t, songs, pace, r, true, false, true);
            r.Momentum = r.Total - Sum(t, songs, pace, r, true, true, false);
            return r;
        }

        private static SongProfile ProfileAt(IReadOnlyList<SongProfile> profiles, int i) => profiles != null && i < profiles.Count ? profiles[i] : null;

        private static ScenePacing Pacing(World world, string sceneId) => world.Scenes.FirstOrDefault(s => s.Id == sceneId)?.Pacing;

        /// <summary>The gig's reaction with these parts of the order switched on. Pacing is always in.</summary>
        private static double Sum(SetOrderTuning t, IReadOnlyList<SongReaction> songs, double[] pace, SetOrderResult r, bool opener, bool closer, bool momentum)
        {
            double sum = 0, weights = 0, mood = t.MoodStart;
            for (int i = 0; i < songs.Count; i++)
            {
                double w = songs[i].Minutes;
                if (opener && i == r.OpenerAt) w *= 1 + t.OpenerWeight;
                if (closer && i == r.CloserAt) w *= 1 + t.CloserWeight;
                double e = songs[i].Reaction + pace[i];
                if (momentum && i > 0) e += t.MoodNudge * (mood - r.Plain);
                sum += w * e;
                weights += w;
                mood = MoodAfter(t, mood, songs[i].Reaction, opener && i == r.OpenerAt);
            }

            double total = weights <= 0 ? 0 : sum / weights;
            if (closer && r.CloserAt >= 0) total += t.CloserFitLift * (2 * r.CloserFit - 1);
            return total;
        }

        /// <summary>Each song's lift or cost from the runs it ends, crowd-weighted; also the biggest enjoyed and tiring run.</summary>
        private static void Runs(World world, SetOrderTuning t, IReadOnlyDictionary<string, double> shares, IReadOnlyList<SongReaction> songs,
            IReadOnlyList<SongProfile> profiles, double minutes, SetOrderResult r, out double[] pace)
        {
            int n = songs.Count;
            pace = new double[n];
            double bestEnjoyed = 0, worstTired = 0;
            foreach (var kv in shares.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                var pacing = Pacing(world, kv.Key);
                if (pacing == null || kv.Value <= 0) continue;
                double enjoyed = 0, tired = 0;
                int enjoyRun = 0, tireRun = 0;
                for (int i = 0; i < n; i++)
                {
                    bool heard = songs[i].Outcome != SlotOutcome.Skipped;
                    var p = heard ? ProfileAt(profiles, i) : null;
                    enjoyRun = Is(t, p, pacing.EnjoysRun) ? enjoyRun + 1 : 0;
                    tireRun = Is(t, p, pacing.TiresOfRun) ? tireRun + 1 : 0;
                    double lift = enjoyRun >= 2 ? Math.Min(t.RunLiftMax, t.RunLift * (enjoyRun - 1)) : 0;
                    double cost = tireRun > pacing.TiresAfter ? Math.Min(t.RunCostMax, t.RunCost * (tireRun - pacing.TiresAfter)) : 0;
                    pace[i] += kv.Value * (lift - cost);
                    double share = minutes <= 0 ? 0 : songs[i].Minutes / minutes;
                    enjoyed += kv.Value * lift * share;
                    tired -= kv.Value * cost * share;
                }

                r.Enjoyed += enjoyed;
                r.Tired += tired;
                if (enjoyed > bestEnjoyed)
                {
                    bestEnjoyed = enjoyed;
                    r.EnjoyedScene = kv.Key;
                    r.EnjoyedKind = pacing.EnjoysRun;
                }

                if (tired < worstTired)
                {
                    worstTired = tired;
                    r.TiredScene = kv.Key;
                    r.TiredKind = pacing.TiresOfRun;
                }
            }
        }
    }
}
