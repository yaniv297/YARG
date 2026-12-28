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
        /// <summary>
        /// With Continue(explain: true), one breakdown per Monday passed (note = the date): every weekly album number, every
        /// review decision, reassessment checkpoint and identity change with its parts (the designer view, GigSim). Null otherwise.
        /// </summary>
        public System.Collections.Generic.List<Breakdown> Breakdowns;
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
        public Outcome<ContinueResult> Continue(CareerState state, bool explain = false)
        {
            var next = state.Clone();
            var here = GigToday(next);
            if (here != null)
                return new Outcome<ContinueResult>(next, new ContinueResult { DaysAdvanced = 0, Reason = StopReason.GigToday, BookingId = here.Id });

            var result = new ContinueResult { Reason = StopReason.WeekPassed, Breakdowns = explain ? new System.Collections.Generic.List<Breakdown>() : null };
            bool events = Tuning.Events.Enabled;
            // S4: each spark asks the event engine for its story before its contacts are added (null with events off).
            SparkTeller sparks = null;
            if (events) sparks = (rec, scene, contacts, quantile, ev) => EventEngine.Spark(this, next, rec, scene, contacts, quantile, ev);
            for (int i = 0; i < Tuning.Calendar.ContinueMaxDays; i++)
            {
                next.Today = next.Today.AddDays(1);
                result.DaysAdvanced++;
                if (next.Today.IsMonday)
                {
                    next.Buzz *= Tuning.Calendar.BuzzWeeklyDecay;
                    if (Tuning.Money.DayJobsPerWeek > 0) Money.Record(next, LedgerKinds.DayJobs, Tuning.Money.DayJobsPerWeek); // MONEY T127
                    var bd = explain ? new Breakdown("Monday", next.Today.Day, next.Today.ToString()) : null;
                    if (bd != null) result.Breakdowns.Add(bd);
                    // S2 singles, then S3 records as a whole (each EP or album and its tracks), then the press, then how the
                    // band's records are seen years on, then its identity and eras. Then the album news the week made (T47).
                    RenewPromotions(next); // T174: standing monthly budgets
                    var advance = AlbumNews.Snapshot(next);
                    var week = Listening.Week(World, next, sparks);
                    week.AddRange(AlbumWeek.Run(World, next, bd?.Add("albums", 0)));
                    RecordIncome.Week(World, next); // MONEY T129: reads the week's listening, changes none of it
                    Milestones.Week(World, next); // MONEY T132
                    week.AddRange(PressWeek.Run(World, next, bd?.Add("press", 0)));
                    week.AddRange(ReassessWeek.Run(World, next, bd?.Add("reassessment", 0)));
                    week.AddRange(IdentityWeek.Run(World, next, bd?.Add("identity", 0)));
                    FanEngagement.Run(World, next, bd?.Add("fan engagement", 0)); // FANS T89
                    Announcements.Week(World, next); // FANS T92
                    week.AddRange(AlbumNews.Events(World, next, advance));
                    foreach (var ev in week)
                    {
                        result.Events.Add(ev);
                        var words = ReleaseWords.For(World, next, ev);
                        // A spark whose story an event told has its own words (S4) instead of the S2 spark words. The id those words
                        // would have taken is still used up, so every later id (and the streams keyed by them) stays as with events off.
                        if (ev.EventId.HasValue)
                        {
                            if (words.HasValue) next.TakeId();
                            continue;
                        }

                        if (words.HasValue) Post(next, "release", words.Value.title, words.Value.body, recordingId: ev.RecordingId);
                    }

                    foreach (var m in AlbumNews.For(World, next, week))
                        Post(next, m.Kind, m.Title, m.Body, recordingId: m.RecordingId, releaseId: m.ReleaseId);
                    MusicWorldWeek(next);
                    VideoWeek(next);
                    RecordNews(next);
                    ChartWeek(next);
                    RoadWeek(next);
                    YearEnd(next);
                    Letters.Week(this, next);
                    if (events) EventEngine.Monday(this, next, week, bd?.Add("events", 0));
                    Achievements.Check(this, next, true); // T175
                }

                if (events)
                {
                    var ebd = explain ? new Breakdown("Events", next.Today.Day, next.Today.ToString()) : null;
                    EventEngine.Day(this, next, ebd);
                    if (ebd != null) result.Breakdowns.Add(ebd);
                }

                TourEnds(next);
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
