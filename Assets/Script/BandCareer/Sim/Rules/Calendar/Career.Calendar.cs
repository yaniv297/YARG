using System.Linq;

namespace BandCareer.Sim
{
    public enum StopReason
    {
        /// <summary>A booked gig was already on today, so Continue didn't move.</summary>
        GigToday,
        /// <summary>Continue arrived on a day with a booked gig.</summary>
        GigDay,
        /// <summary>The week limit passed with no gig.</summary>
        WeekPassed,
    }

    public sealed class ContinueResult
    {
        public int DaysAdvanced;
        public StopReason Reason;
        /// <summary>The booking of the gig that stopped it (GigToday, GigDay), else null.</summary>
        public int? BookingId;
    }

    public sealed partial class Career
    {
        /// <summary>The Booked gig on the state's today, or null.</summary>
        public Booking GigToday(CareerState state) =>
            state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.Date == state.Today);

        /// <summary>
        /// Advances day by day until a booked gig day or ContinueMaxDays. Never moves on a gig day, never
        /// passes a booked gig. Each new Monday buzz fades; fans never change.
        /// </summary>
        public Outcome<ContinueResult> Continue(CareerState state)
        {
            var next = state.Clone();
            var here = GigToday(next);
            if (here != null)
                return new Outcome<ContinueResult>(next, new ContinueResult { DaysAdvanced = 0, Reason = StopReason.GigToday, BookingId = here.Id });

            var result = new ContinueResult { Reason = StopReason.WeekPassed };
            for (int i = 0; i < Tuning.Calendar.ContinueMaxDays; i++)
            {
                next.Today = next.Today.AddDays(1);
                result.DaysAdvanced++;
                if (next.Today.IsMonday) next.Buzz *= Tuning.Calendar.BuzzWeeklyDecay;
                var gig = GigToday(next);
                if (gig != null)
                {
                    result.Reason = StopReason.GigDay;
                    result.BookingId = gig.Id;
                    break;
                }
            }

            return new Outcome<ContinueResult>(next, result);
        }
    }
}
