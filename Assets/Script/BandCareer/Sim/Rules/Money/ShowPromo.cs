using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// MONEY T145: promoting a show. Money brings people who don't know the band yet (and a few casual fans who'd have missed
    /// it); whether they like it is up to the music. Exposure, never appeal.
    /// </summary>
    public static class ShowPromo
    {
        /// <summary>Newcomers who want to come because of the promotion, by scene. <paramref name="recent"/> = pounds lately spent on other shows here.</summary>
        public static Dictionary<string, double> Newcomers(World world, CareerState s, int spend, double recent)
        {
            var res = new Dictionary<string, double>();
            if (spend <= 0) return res;
            var t = world.Tuning.Money;
            double reach = t.ShowPromoReach * (Math.Pow(recent + spend, t.ShowPromoPower) - Math.Pow(recent, t.ShowPromoPower));
            // Aimed at the people the band suits: a scene's share goes with its size and the fit, squared.
            var fit = world.Scenes.ToDictionary(x => x.Id, x => Attendance.IdentityFit(world, s, x));
            double all = world.Scenes.Sum(x => world.SceneAudience(x.Id) * fit[x.Id] * fit[x.Id]);
            if (all <= 0) return res;
            foreach (var scene in world.Scenes)
            {
                double share = world.SceneAudience(scene.Id) * fit[scene.Id] * fit[scene.Id] / all;
                double n = reach * share * fit[scene.Id] / t.ShowPromoFit;
                if (n > 0) res[scene.Id] = n;
            }

            return res;
        }

        /// <summary>The lift in casual fans coming, 0 up to ShowPromoFans.</summary>
        public static double FansLift(MoneyTuning t, int spend) => spend <= 0 ? 0 : t.ShowPromoFans * spend / (spend + t.ShowPromoFansHalf);

        /// <summary>Pounds spent on other shows in the city before this one, recent ones counting most.</summary>
        public static double Recent(World world, CareerState s, Booking show)
        {
            double days = world.Tuning.Money.ShowPromoDays;
            return s.Bookings.Where(b => b.Id != show.Id && b.PromoSpend > 0 && b.Date < show.Date && b.Date.Day > show.Date.Day - days)
                .Sum(b => b.PromoSpend * (1 - (show.Date.Day - b.Date.Day) / days));
        }
    }

    public sealed partial class Career
    {
        /// <summary>MONEY T145: spends money on promoting a booked show, any time before it; more can be added later. Not refunded if it's cancelled.</summary>
        public CareerState PromoteShow(CareerState state, int bookingId, int pounds)
        {
            if (pounds <= 0) throw new ArgumentOutOfRangeException(nameof(pounds));
            var next = state.Clone();
            var booking = Promotable(next, bookingId);
            Money.Spend(next, LedgerKinds.Promotion, pounds, "promoting the show", booking: booking.Id);
            booking.PromoSpend += pounds;
            return next;
        }

        /// <summary>MONEY T145: the crowd to expect if the band spends this much more on promoting the show. Changes nothing.</summary>
        public Crowd ShowPromoForecast(CareerState state, int bookingId, int pounds)
        {
            var next = state.Clone();
            var booking = Promotable(next, bookingId);
            booking.PromoSpend += Math.Max(0, pounds);
            return Attendance.Compute(World, next, Venue(booking.VenueId), booking.Date, true);
        }

        private static Booking Promotable(CareerState s, int bookingId)
        {
            var booking = s.Bookings.FirstOrDefault(b => b.Id == bookingId) ?? throw new ArgumentException("no booking " + bookingId, nameof(bookingId));
            if (booking.Status != BookingStatus.Booked) throw new InvalidOperationException("booking " + bookingId + " is not booked");
            if (booking.Special != null) throw new InvalidOperationException("a special gig has its own crowd");
            return booking;
        }
    }
}
