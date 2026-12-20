using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Touring abroad, step three (2026-12-21): America, Israel and Iceland are a flight away. The band (four and a crew member)
    /// flies with its guitars and hires a van, the amps and a drum kit at the other end, and takes three rooms a
    /// night. Prices come from flights.json by year. Without it, every city is reached by road as before.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>The year-by-year costs of flying (flights.json). Null: no flying, the road prices hold everywhere.</summary>
        public FlightData Flights;

        /// <summary>Who flies: four players and one crew member.</summary>
        public const int FlyingParty = 5;

        /// <summary>Rooms a night for the five of them.</summary>
        public const int RoomsPerNight = 3;

        /// <summary>A one-off show by air: a day to get there, the show, a day back.</summary>
        public const int FlyingTripDays = 3;

        /// <summary>The year costs are priced in when no date is given.</summary>
        private const int DefaultYear = 2001;

        private static int YearOf(GameDate? on) => on?.Calendar.Year ?? DefaultYear;

        /// <summary>Whether a place is a flight away from home: another land reached only by air (America, Israel, Iceland).</summary>
        public bool AirLand(CityDef c)
        {
            if (Flights == null || c == null) return false;
            string land = LandOf(c);
            return (land == "america" || land == "israel" || land == "iceland") && land != LandOf(City);
        }

        /// <summary>Whether going from one place to the other means a flight.</summary>
        public bool FlyBetween(CityDef a, CityDef b) => LandOf(a ?? City) != LandOf(b ?? City) && (AirLand(a ?? City) || AirLand(b ?? City));

        /// <summary>The region flights.json prices a place by.</summary>
        private string Region(CityDef c) => LandOf(c);

        private bool Big(CityDef c) => c?.Id != null && Flights != null && Flights.BigCities.Contains(c.Id);

        /// <summary>A return fare from London for one person: the place's own, else the nearest priced place in the same land.</summary>
        public double Fare(CityDef c, int year)
        {
            if (Flights == null || c == null) return 0;
            if (c.Id != null && Flights.Fares.TryGetValue(c.Id, out var own)) return FlightData.In(own, year);
            string land = LandOf(c);
            if (land == "iceland" && Flights.Fares.TryGetValue("reykjavik", out var kef)) return FlightData.In(kef, year);
            if (land == "israel" && Flights.Fares.TryGetValue("tel-aviv", out var tlv)) return FlightData.In(tlv, year);
            var near = AllCities.Where(x => LandOf(x) == land && x.Id != null && Flights.Fares.ContainsKey(x.Id)).OrderBy(x => RoadKm(c, x)).FirstOrDefault();
            return near == null ? 0 : FlightData.In(Flights.Fares[near.Id], year);
        }

        /// <summary>One way for the whole band, with its instruments: half the return fares and half the luggage.</summary>
        public double FlightLeg(CityDef c, int year) => (FlyingParty * Fare(c, year) + Flights.Get("luggage", Region(c), year)) / 2;

        public double VanDay(CityDef c, int year) => Flights.Get("vanDay", Region(c), year);
        public double FuelPerKm(CityDef c, int year) => Flights.Get("fuelPerKm", Region(c), year);

        /// <summary>A cheap room a night: dearer in the big cities.</summary>
        public double Room(CityDef c, int year) =>
            Big(c) && Flights.Has("roomsBigCity", Region(c)) ? Flights.Get("roomsBigCity", Region(c), year) : Flights.Get("rooms", Region(c), year);

        /// <summary>A drum kit, a bass amp and two guitar amps for one show: dearer in the big cities.</summary>
        public double Backline(CityDef c, int year) =>
            Big(c) && Flights.Has("backlineBigCity", Region(c)) ? Flights.Get("backlineBigCity", Region(c), year) : Flights.Get("backline", Region(c), year);

        /// <summary>A one-off show by air, there and back: the flights and the instruments, a van, rooms and the gear for the night.</summary>
        public int FlyingTrip(CityDef c, int year)
        {
            double cost = 2 * FlightLeg(c, year) + FlyingTripDays * VanDay(c, year) + RoomsPerNight * (FlyingTripDays - 1) * Room(c, year)
                          + Backline(c, year);
            return (int) Math.Round(cost / 5) * 5;
        }
    }
}
