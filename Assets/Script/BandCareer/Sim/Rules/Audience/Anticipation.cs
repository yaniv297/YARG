using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// FANS-devotion T92: anticipation, calculated, never stored. Ordinary anticipation comes from attached fans; pent-up
    /// anticipation builds only after a long absence and only from legacy (how attached fans are times how well the records
    /// are regarded), with a ceiling. Absence alone builds nothing, and the comeback uses it up (a release or gig resets the
    /// time away).
    /// </summary>
    internal static class Anticipation
    {
        /// <summary>Days since the band's last release or gig (null: it has done neither).</summary>
        public static int? DaysAway(CareerState s)
        {
            int? last = null;
            foreach (var r in s.Releases) if (r.Date <= s.Today) last = Math.Max(last ?? int.MinValue, r.Date.Day);
            if (s.LastGigDate.HasValue) last = Math.Max(last ?? int.MinValue, s.LastGigDate.Value.Day);
            return last.HasValue ? s.Today.Day - last.Value : (int?) null;
        }

        /// <summary>0..1: devoted fans count fully, established half.</summary>
        public static double Attached(SceneFans f) =>
            f == null || f.Everywhere <= 0 ? 0 : Math.Min(1, (f.AllDevoted + 0.5 * f.AllEstablished) / f.Everywhere);

        /// <summary>0..1: how well the band's records are regarded (albums' standing; else its best single's peak popularity).</summary>
        public static double Catalogue(CareerState s)
        {
            var standing = s.Releases.Where(r => r.Kind != ReleaseKind.Single && r.Standing != null && (r.Standing.Retrospective ?? r.Standing.Reception).HasValue)
                .Select(r => r.Standing.Retrospective ?? r.Standing.Reception.Value).ToList();
            if (standing.Count > 0) return Math.Max(0, Math.Min(1, standing.Max()));
            double peak = s.Recordings.Count == 0 ? 0 : s.Recordings.Max(r => r.PeakPopularity) / 100.0;
            return Math.Max(0, Math.Min(1, peak));
        }

        public static double Legacy(CareerState s, SceneFans f) => Attached(f) * Catalogue(s);

        public static double Ordinary(World world, SceneFans f) => world.Tuning.Fans.OrdinaryAnticipation * Attached(f);

        public static double PentUp(World world, CareerState s, SceneFans f)
        {
            var t = world.Tuning.Fans;
            int? away = DaysAway(s);
            if (!away.HasValue || away.Value < t.AnticipationAfterDays) return 0;
            double years = (away.Value - t.AnticipationAfterDays) / 364.0;
            return t.PentUpMax * Legacy(s, f) * (1 - Math.Exp(-years / Math.Max(0.1, t.AnticipationYears)));
        }
    }
}
