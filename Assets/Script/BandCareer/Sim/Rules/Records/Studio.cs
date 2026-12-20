using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>The days a studio session would take, starting today, and whether a booked gig is in the way.</summary>
    public sealed class StudioDays
    {
        public GameDate First;
        public GameDate Last;
        public int Days;
        /// <summary>The first booked gig inside the session's days, or null when the studio is free.</summary>
        public GameDate? GigOn;
        /// <summary>The first day a session this long fits without a gig (today when it's free).</summary>
        public GameDate NextFree;

        public bool Free => !GigOn.HasValue;
    }

    /// <summary>
    /// Studio sessions (S2 singles rule, approved by Yaniv 12-15, shared with S3 albums): a session starts today and runs on
    /// consecutive days, it never overwrites a booked gig, and if one is booked it is refused, saying when the band is next free.
    /// </summary>
    public static class Studio
    {
        public static StudioDays Check(CareerState s, int days)
        {
            days = Math.Max(1, days);
            var gigs = s.Bookings.Where(b => b != null && b.Status == BookingStatus.Booked).Select(b => b.Date)
                // the road: a booked tour's days off are days away too
                .Concat(s.Tours.Where(t => t != null && s.Bookings.Any(b => b.TourId == t.Id && b.Status == BookingStatus.Booked))
                    .SelectMany(t => Enumerable.Range(t.First.Day, t.Last.Day - t.First.Day + 1).Select(d => new GameDate(d))))
                .Distinct().OrderBy(d => d).ToList();
            GameDate? Clash(GameDate from)
            {
                foreach (var g in gigs)
                    if (g >= from && g.Day <= from.Day + days - 1) return g;
                return null;
            }

            var first = Clash(s.Today);
            var free = s.Today;
            for (var c = first; c.HasValue; c = Clash(free)) free = c.Value.AddDays(1);
            return new StudioDays { First = s.Today, Last = s.Today.AddDays(days - 1), Days = days, GigOn = first, NextFree = free };
        }

        /// <summary>The plain refusal for a session a gig is in the way of.</summary>
        public static string Refusal(CareerState s, StudioDays d, string what)
        {
            var rng = Rng.For(s.Seed, "studio-refusal", what ?? "", s.Today.Day, d.Days);
            string line = WordVariety.Pick(StudioWordTemplates.GigInTheWay, ref rng, null);
            return line.Replace("{date}", d.GigOn?.Spoken(s.Today) ?? "").Replace("{free}", d.NextFree.Spoken(s.Today));
        }
    }
}
