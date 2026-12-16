using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// MONEY T126 + T130: recording levels per song. Cost = the level's price x the song's recording demands. A better studio
    /// lifts recorded appeal a little for a song that needs it (demands, complexity or dynamics) and hardly at all for a
    /// simple one; a demanding song on thin resources may fall a little short. Never the song's character: the lift is the
    /// same in every scene. Basic is the old fixed studio, exactly (no lift, no shortcoming for an unrated song).
    /// </summary>
    public static class StudioMoney
    {
        public static int Index(StudioLevel level) => (int) level + 1;

        public static int Cost(MoneyTuning t, SongProfile song, StudioLevel level) =>
            (int) Math.Round(t.StudioPricePerSong[Index(level)] * t.DemandsCost[Math.Max(1, Math.Min(5, song.RecordingDemands)) - 1], MidpointRounding.AwayFromZero);

        /// <summary>What the song needs from the studio, 0..1.</summary>
        public static double Need(MoneyTuning t, SongProfile song)
        {
            double demands = (Math.Max(1, Math.Min(5, song.RecordingDemands)) - 1) / 4.0;
            double arrangement = Math.Max(song["complexity"], song["dynamics"]) / 10.0;
            return Math.Max(0, Math.Min(1, t.NeedFromDemands * demands + (1 - t.NeedFromDemands) * arrangement));
        }

        public static double Lift(MoneyTuning t, SongProfile song, StudioLevel level) => t.StudioLift * (int) level * Need(t, song);

        public static double ShortcomingChance(MoneyTuning t, SongProfile song, StudioLevel level)
        {
            double from = t.ShortcomingFromNeed[Index(level)];
            if (from >= 1) return 0;
            return t.ShortcomingChance * Math.Max(0, Need(t, song) - from) / (1 - from);
        }

        public static StudioLevel LevelOf(IDictionary<string, StudioLevel> levels, string songKey) =>
            levels != null && levels.TryGetValue(songKey, out var l) ? l : StudioLevel.Basic;
    }

    public sealed partial class Career
    {
        /// <summary>MONEY T130: what recording this song costs at this level (a re-take too).</summary>
        public int RecordingCost(CareerState state, string songKey, StudioLevel level = StudioLevel.Basic) =>
            StudioMoney.Cost(Tuning.Money, Profile(state, songKey), level);

        /// <summary>MONEY T130: a session's cost: every song at its level (basic when not given).</summary>
        public int SessionCost(CareerState state, IEnumerable<string> songKeys, IDictionary<string, StudioLevel> levels = null) =>
            songKeys.Sum(k => RecordingCost(state, k, StudioMoney.LevelOf(levels, k)));

        /// <summary>MONEY T130: the same level for every song.</summary>
        public static Dictionary<string, StudioLevel> AllAt(IEnumerable<string> songKeys, StudioLevel level) => songKeys.Distinct().ToDictionary(k => k, k => level);

        /// <summary>MONEY T130: a recording's studio, cost and payer, its quality from the take and the studio, and the ledger line.</summary>
        internal void PutInStudio(CareerState next, Recording rec, StudioLevel level, double takeQuality, int? projectId)
        {
            var t = Tuning.Money;
            var song = Profile(next, rec.SongKey);
            int cost = StudioMoney.Cost(t, song, level);
            Money.Spend(next, LedgerKinds.Recording, cost, "the studio", recording: rec.Id, project: projectId);
            rec.Studio = level;
            rec.RecordingCost = cost;
            rec.PaidBy = Payers.Band;
            double chance = StudioMoney.ShortcomingChance(t, song, level);
            rec.Shortcoming = chance > 0 && Rng.For(next.Seed, "shortcoming", rec.Id, next.Today.Day).NextDouble() < chance;
            rec.Quality = takeQuality + StudioMoney.Lift(t, song, level) + (rec.Shortcoming ? -t.ShortcomingCost : 0);
        }
    }
}
