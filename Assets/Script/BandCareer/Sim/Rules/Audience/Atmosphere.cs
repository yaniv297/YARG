using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>PACKED-rooms (T97): the room's atmosphere from how full it is, -1 (dead) .. +1 (packed), times the venue's sensitivity.</summary>
    internal static class Atmosphere
    {
        public static double Of(World world, Crowd crowd)
        {
            if (crowd == null || crowd.Capacity <= 0) return 0;
            var t = world.Tuning.Atmosphere;
            double fill = crowd.Demand > crowd.Capacity ? 1.0 : crowd.Attendance / (double) crowd.Capacity;
            double a = fill >= t.Mid ? Smooth((fill - t.Mid) / Math.Max(1e-9, t.High - t.Mid)) : -Smooth((t.Mid - fill) / Math.Max(1e-9, t.Mid - t.Low));
            var venue = crowd.VenueId == null ? null : world.City.Venues.FirstOrDefault(v => v.Id == crowd.VenueId);
            int tier = venue == null ? 1 : Math.Max(1, Math.Min(t.SensitivityByTier.Length, venue.Tier));
            return a * t.SensitivityByTier[tier - 1];
        }

        private static double Smooth(double x)
        {
            x = Math.Max(0, Math.Min(1, x));
            return x * x * (3 - 2 * x);
        }
    }
}
