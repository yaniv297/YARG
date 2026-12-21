using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Live standing by place (S5, 2026-12-21): how well a city knows the band as a live act, 0 to 1. Every gig moves its city's
    /// standing toward how the night went; a good night also lifts nearby cities a little, less the further away they are, and a
    /// festival set lifts them more. Standing fades slowly without gigs. Away from home it brings more curious locals to the
    /// band's shows and makes promoters there likelier to call. It never adds fans by itself, and home works as it always did.
    /// </summary>
    public sealed partial class Career
    {
        public const double LiveStandingStep = 0.3, LiveStandingSpill = 0.3, LiveStandingSpillKm = 350, LiveStandingFadeWeek = 0.0015, // RoadSim 12-21: was 0.004 (a city visited once a year never built up)
           
            LiveStandingBonus = 0.5, LiveStandingFestival = 1.5;

        /// <summary>
        /// RoadSim 12-21: what a city can hear of the band's nights elsewhere, at most ("a few people remember a good night").
        /// Word of mouth alone never makes the band a proven live act somewhere it hasn't played (a home-only band was "proven"
        /// in 34 cities after 380 home gigs).
        /// </summary>
        public const double LiveStandingSpillCap = 0.35, LiveStandingGoodNight = 0.5;

        public static double LiveStanding(CareerState s, string cityId) =>
            cityId != null && s.LiveStanding != null && s.LiveStanding.TryGetValue(cityId, out var v) ? v : 0;

        /// <summary>The standing in words, or null when there's none to speak of.</summary>
        public static string LiveStandingWords(double standing) =>
            standing >= 0.6 ? "A proven live act here" : standing >= 0.4 ? "Word has got round about your shows" : standing >= 0.2 ? "A few people remember a good night" : null;

        /// <summary>How a night went, 0 to 1: mostly the reaction, partly how full it was.</summary>
        public static double NightQuality(double reaction, double fill, bool soldOut) =>
            Math.Max(0, Math.Min(1, 0.7 * Math.Max(0, Math.Min(1, 0.5 + 0.5 * reaction)) + 0.3 * Math.Min(1, fill) + (soldOut ? 0.05 : 0)));

        public void MoveLiveStanding(CareerState next, VenueDef venue, double reaction, double fill, bool soldOut, bool festival)
        {
            var city = World.Where(venue);
            if (city == null) return;
            next.LiveStanding ??= new Dictionary<string, double>();
            double q = NightQuality(reaction, fill, soldOut), weight = festival ? LiveStandingFestival : 1;
            double here = LiveStanding(next, city.Id);
            next.LiveStanding[city.Id] = here + (q - here) * Math.Min(1, LiveStandingStep * weight);
            // A good night travels: nearby cities a little, never down. A poor one doesn't travel at all (RoadSim 12-21: with the
            // spill cap, a poor night could otherwise lift a neighbour that had only heard a little).
            if (q < LiveStandingGoodNight) return;
            foreach (var other in World.AllCities)
            {
                if (other.Id == city.Id) continue;
                double spill = LiveStandingSpill * weight * Math.Exp(-World.RoadKm(city, other) / LiveStandingSpillKm);
                if (spill < 0.01) continue;
                double was = LiveStanding(next, other.Id), heard = Math.Min(q, LiveStandingSpillCap);
                if (heard > was) next.LiveStanding[other.Id] = was + (heard - was) * LiveStandingStep * spill;
            }
        }

        /// <summary>Mondays: standing fades a little everywhere.</summary>
        private static void FadeLiveStanding(CareerState s)
        {
            if (s.LiveStanding == null || s.LiveStanding.Count == 0) return;
            foreach (var key in s.LiveStanding.Keys.ToList())
            {
                double v = s.LiveStanding[key] - LiveStandingFadeWeek;
                if (v < 0.01) s.LiveStanding.Remove(key);
                else s.LiveStanding[key] = v;
            }
        }
    }
}
