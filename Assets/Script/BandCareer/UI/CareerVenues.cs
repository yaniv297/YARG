using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>What a venue would say to the band today, asked for its first free date. Nothing is booked or posted by asking.</summary>
    public sealed class VenueOutlook
    {
        public VenueDef Venue;
        /// <summary>Null when it has no free dates.</summary>
        public GameDate? FirstDate;
        public BookingAnswer Answer;
        /// <summary>Null when it has no free dates.</summary>
        public GigEstimate Estimate;

        public bool Accepts => Answer != null && Answer.Accepted;
        public bool TooExpensive => Answer != null && Answer.Reason == BookingRefusal.CantCoverCosts;
    }

    /// <summary>The city's venues as the band sees them. Worked out once for each state of the career, because it asks every venue.</summary>
    public static class CareerVenues
    {
        private static CareerState _state;
        private static List<VenueOutlook> _all;

        public static IReadOnlyList<VenueOutlook> All
        {
            get
            {
                var state = CareerApp.State;
                if (!ReferenceEquals(_state, state) || _all == null)
                {
                    _all = CareerApp.World.City.Venues.Select(v => Ask(state, v)).ToList();
                    _state = state;
                }

                return _all;
            }
        }

        private static readonly Dictionary<string, List<VenueOutlook>> _cities = new Dictionary<string, List<VenueOutlook>>();
        private static CareerState _citiesState;

        /// <summary>Another city's venues, the same way. Null or the home city's id gives <see cref="All"/>.</summary>
        public static IReadOnlyList<VenueOutlook> In(string cityId)
        {
            var world = CareerApp.World;
            if (cityId == null || cityId == world.City.Id) return All;
            var state = CareerApp.State;
            if (!ReferenceEquals(_citiesState, state))
            {
                _cities.Clear();
                _citiesState = state;
            }

            if (!_cities.TryGetValue(cityId, out var list))
                _cities[cityId] = list = (world.AllCities.FirstOrDefault(c => c.Id == cityId)?.Venues ?? new List<VenueDef>()).Select(v => Ask(state, v)).ToList();
            return list;
        }

        private static VenueOutlook Ask(CareerState state, VenueDef venue)
        {
            var career = CareerApp.Career;
            var dates = career.BookingDates(state, venue.Id);
            if (dates.Count == 0) return new VenueOutlook { Venue = venue };
            return new VenueOutlook
            {
                Venue = venue, FirstDate = dates[0],
                Answer = career.RequestBooking(state, venue.Id, dates[0]).Value,
                Estimate = career.EstimateGig(state, venue.Id, dates[0]),
            };
        }
    }

    /// <summary>Which venues the Live screen lists.</summary>
    public sealed class VenueFilter
    {
        public static readonly VenueFilter Everything = new VenueFilter("all", "Every venue", v => true);

        public readonly string Key;
        public readonly string Name;
        public readonly Func<VenueOutlook, bool> Includes;

        public VenueFilter(string key, string name, Func<VenueOutlook, bool> includes)
        {
            Key = key;
            Name = name;
            Includes = includes;
        }
    }
}
