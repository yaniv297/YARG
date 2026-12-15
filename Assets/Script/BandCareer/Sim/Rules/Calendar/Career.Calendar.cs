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
        /// <summary>What happened to the band's releases on the Mondays passed (S2).</summary>
        public System.Collections.Generic.List<ListeningEvent> Events = new System.Collections.Generic.List<ListeningEvent>();
    }

    public sealed partial class Career
    {
        /// <summary>The Booked gig on the state's today, or null.</summary>
        public Booking GigToday(CareerState state) =>
            state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.Date == state.Today);

        /// <summary>
        /// Advances day by day until a booked gig day or ContinueMaxDays. Never moves on a gig day, never
        /// passes a booked gig. Each new Monday buzz fades and the releases' week is worked out (S2).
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
                if (next.Today.IsMonday)
                {
                    next.Buzz *= Tuning.Calendar.BuzzWeeklyDecay;
                    // S2 singles, then S3 records as a whole (each EP or album and its tracks), then the press, then how the
                    // band's records are seen years on, then its identity and eras.
                    var week = Listening.Week(World, next);
                    week.AddRange(AlbumWeek.Run(World, next));
                    week.AddRange(PressWeek.Run(World, next));
                    week.AddRange(ReassessWeek.Run(World, next));
                    week.AddRange(IdentityWeek.Run(World, next));
                    foreach (var ev in week)
                    {
                        result.Events.Add(ev);
                        var words = ReleaseWords.For(World, next, ev);
                        if (words.HasValue) Post(next, "release", words.Value.title, words.Value.body, recordingId: ev.RecordingId);
                    }
                }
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
