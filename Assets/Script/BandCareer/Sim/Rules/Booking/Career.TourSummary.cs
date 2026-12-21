using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One night of a tour, as it went.</summary>
    public sealed class TourNightSummary
    {
        public GigRecord Gig;
        public CityDef City;
        public VenueDef Venue;
        /// <summary>The fee and merch less the night's costs.</summary>
        public int Money;
        /// <summary>The crowd the planner expected, or null when there was no forecast.</summary>
        public int? Forecast;
    }

    /// <summary>
    /// How a tour went (S5, 2026-12-21): every night, the totals, the city that beat its forecast, the song that went down best,
    /// and the places played for the first time. Facts to judge it by, never a verdict.
    /// </summary>
    public sealed class TourSummary
    {
        public Tour Tour;
        public List<TourNightSummary> Nights = new List<TourNightSummary>();
        public int Crowd, Capacity, SoldOut, Fans, Money;
        /// <summary>What the planner expected the tour to make, or null.</summary>
        public int? Expected;
        /// <summary>The night that beat its forecast by the most (a fifth at least), or null.</summary>
        public TourNightSummary Surprise;
        /// <summary>The song that went down best across the tour (played twice at least, when any was), or null.</summary>
        public string Standout;
        /// <summary>Countries the band played for the first time on this tour (their codes).</summary>
        public List<string> FirstCountries = new List<string>();
        /// <summary>Cities the band played for the first time on this tour.</summary>
        public List<CityDef> FirstCities = new List<CityDef>();
        /// <summary>Dates that were cancelled.</summary>
        public int Cancelled;
    }

    public sealed partial class Career
    {
        public const double SurpriseShare = 0.2;

        /// <summary>The tours the band has finished, latest first.</summary>
        public List<Tour> PastTours(CareerState state) =>
            state.Tours.Where(t => t.Summed).OrderByDescending(t => t.Last.Day).ThenByDescending(t => t.Id).ToList();

        public TourSummary TourSummary(CareerState state, int tourId)
        {
            var tour = state.Tours.FirstOrDefault(t => t.Id == tourId) ?? throw new ArgumentException("no tour " + tourId, nameof(tourId));
            var sum = new TourSummary { Tour = tour, Expected = tour.Expected };
            var dates = state.Bookings.Where(b => b.TourId == tour.Id || tour.BookingIds.Contains(b.Id)).ToList();
            sum.Cancelled = dates.Count(b => b.Status == BookingStatus.Cancelled);
            var ids = new HashSet<int>(dates.Select(b => b.Id));
            foreach (var g in state.Gigs.Where(g => ids.Contains(g.BookingId)).OrderBy(g => g.Date.Day))
            {
                var venue = Venue(g.VenueId);
                int? forecast = tour.Forecast != null && tour.Forecast.TryGetValue(g.BookingId, out var f) && f > 0 ? f : (int?) null;
                sum.Nights.Add(new TourNightSummary { Gig = g, Venue = venue, City = World.Where(venue), Money = g.Fee + g.Merch - g.Costs, Forecast = forecast });
            }

            sum.Crowd = sum.Nights.Sum(n => n.Gig.Attendance);
            sum.Capacity = sum.Nights.Sum(n => n.Gig.Capacity);
            sum.SoldOut = sum.Nights.Count(n => n.Gig.SoldOut);
            sum.Fans = sum.Nights.Sum(n => n.Gig.NewFans);
            sum.Money = sum.Nights.Sum(n => n.Money);

            sum.Surprise = sum.Nights.Where(n => n.Forecast.HasValue && n.Gig.Attendance >= n.Forecast.Value * (1 + SurpriseShare) && n.Gig.Attendance - n.Forecast.Value >= 20)
                .OrderByDescending(n => (n.Gig.Attendance - n.Forecast.Value) / (double) n.Forecast.Value).ThenBy(n => n.Gig.Date.Day).FirstOrDefault();

            // The standout song: the best average reaction among songs heard on two nights or more; any song when none was.
            var heard = new Dictionary<string, List<double>>();
            foreach (var n in sum.Nights)
            {
                var r = n.Gig.SongReactions;
                if (r == null) continue;
                for (int i = 0; i < n.Gig.SongKeys.Count && i < r.Count; i++)
                {
                    if (r[i] < 0) continue;
                    if (!heard.TryGetValue(n.Gig.SongKeys[i], out var list)) heard[n.Gig.SongKeys[i]] = list = new List<double>();
                    list.Add(r[i]);
                }
            }

            var pool = heard.Where(x => x.Value.Count >= 2).ToList();
            if (pool.Count == 0) pool = heard.ToList();
            sum.Standout = pool.OrderByDescending(x => x.Value.Average()).ThenBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key).FirstOrDefault();

            // Firsts: places with no gig before the tour.
            var before = state.Gigs.Where(g => g.Date < tour.First && g.VenueId != null).Select(g => World.Where(Venue(g.VenueId))).Where(c => c != null).ToList();
            var citiesBefore = new HashSet<string>(before.Select(c => c.Id));
            var countriesBefore = new HashSet<string>(before.Select(c => c.Country ?? "GB"));
            countriesBefore.Add(World.City.Country ?? "GB");
            foreach (var n in sum.Nights)
            {
                if (n.City == null) continue;
                if (citiesBefore.Add(n.City.Id) && n.City != World.City) sum.FirstCities.Add(n.City);
                if (countriesBefore.Add(n.City.Country ?? "GB")) sum.FirstCountries.Add(n.City.Country ?? "GB");
            }

            return sum;
        }
    }
}
