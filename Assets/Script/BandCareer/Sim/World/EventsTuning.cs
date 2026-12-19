using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// S4 random events (specs/S4-events.md). Every number is a placeholder for EventSim and the CareerSim balance check. Mirrored
    /// in tuning.json "events". Special gig kinds (events.specialGigs) arrive with T65.
    /// </summary>
    public sealed class EventsTuning
    {
        /// <summary>
        /// The switch. Off = S1-S3 behaviour exactly: the engine never runs and the S4 state stays empty. Off in code (tests use this default); tuning.json switches it on.
        /// </summary>
        public bool Enabled = false;
        /// <summary>Each frequency band's rhythm: a daily chance of about 1/meanDays times activity, with a minimum gap.</summary>
        public EventBandsTuning Bands = new EventBandsTuning();
        /// <summary>Activity (0-1) looks back this many weeks: gigs, releases with listeners, studio sessions, offers taken.</summary>
        public int ActivityWeeks = 8;
        /// <summary>Activity is 1 at this many things in the look-back (each gig, studio session, offer taken, release with listeners).</summary>
        public double ActivityFull = 4;
        /// <summary>A release counts as having listeners while its recordings' last weekly listens add up to at least this.</summary>
        public int ActivityListens = 100;
        /// <summary>A normal-gig offer is promoter-backed, but pays at least this share of the ticket money.</summary>
        public double OfferShare = 0.25;
        /// <summary>Whoever invites the band brings their own people: the crowd on the night, times this.</summary>
        public double OfferTurnout = 1.25;
        /// <summary>At most this many unanswered offers at once.</summary>
        public int MaxOpenOffers = 2;
        /// <summary>An event with this importance (0-3) or more posts its own message; smaller ones go to the Monday digest.</summary>
        public int OwnMessageAt = 2;
        /// <summary>A thread with nothing new for this many days is dormant (never deleted).</summary>
        public int DormantAfterDays = 365;
        /// <summary>The save's recurring people.</summary>
        public int CastMin = 15;
        public int CastMax = 25;
        /// <summary>Selectors lean away from subjects used by events in the last RecentSubjectDays: their weight times this.</summary>
        public double RecentSubjectFactor = 0.25;
        public int RecentSubjectDays = 365;
        /// <summary>Offer windows by kind, [min, max] days from the day it arrives. Every offer kind in events.json needs one.</summary>
        public Dictionary<string, int[]> Windows = new Dictionary<string, int[]>
        {
            ["lastMinute"] = new[] { 1, 2 },
            ["radioSession"] = new[] { 5, 7 },
            ["supportSlot"] = new[] { 7, 14 },
            ["secretShow"] = new[] { 7, 21 },
            ["acousticSession"] = new[] { 7, 14 },
            ["festivalSlot"] = new[] { 21, 42 },
            ["recordStoreShow"] = new[] { 7, 21 },
            ["unusualVenue"] = new[] { 14, 28 },
            ["benefit"] = new[] { 7, 21 },
            ["residency"] = new[] { 14, 28 },
            ["universityNight"] = new[] { 7, 21 },
            ["doubleBill"] = new[] { 7, 21 },
            ["tvSpot"] = new[] { 3, 7 },
            ["anniversary"] = new[] { 30, 120 },
            ["farewellNight"] = new[] { 14, 42 },
            ["firstVenue"] = new[] { 14, 42 },
            ["interview"] = new[] { 5, 14 },
            ["releaseIdea"] = new[] { 14, 28 },
            ["decision"] = new[] { 7, 14 },
            // World part 1, the local scene: ordinary gigs offered by local bands and promoters ("gig": "normal"). At least 8 days,
            // so an offer that arrives during a week's Continue is still open when it stops.
            ["localSupport"] = new[] { 10, 24 },
            ["bandNight"] = new[] { 10, 24 },
            ["battleOfBands"] = new[] { 14, 28 },
            ["promoterBack"] = new[] { 14, 35 },
            ["gigSwap"] = new[] { 8, 12 },
        };
        /// <summary>Spark size words from the spark's own size draw (its quantile): small below Medium, then medium, large, huge.</summary>
        public SparkMagnitudesTuning SparkMagnitudes = new SparkMagnitudesTuning();
        /// <summary>Optional cross-save memory: an unseen rare archetype's weight times this (off in CareerSim, EventSim and tests).</summary>
        public double UnseenRareBoost = 2;
        /// <summary>A genre revival (M3) lasts about this long.</summary>
        public int RevivalWeeks = 52;
        /// <summary>The CareerSim balance check (T73): events on against off.</summary>
        public EventBalanceTuning Balance = new EventBalanceTuning();
    }

    public sealed class EventBandsTuning
    {
        public EventBandTuning Detail = new EventBandTuning { MeanDays = 21, MinGapDays = 10 };
        public EventBandTuning Meaningful = new EventBandTuning { MeanDays = 42, MinGapDays = 21 };
        public EventBandTuning Major = new EventBandTuning { MeanDays = 365, MinGapDays = 150 };
        public EventBandTuning Extraordinary = new EventBandTuning { MeanDays = 3650, MinGapDays = 730 };

        public EventBandTuning For(EventBand band)
        {
            switch (band)
            {
                case EventBand.Detail: return Detail;
                case EventBand.Meaningful: return Meaningful;
                case EventBand.Major: return Major;
                default: return Extraordinary;
            }
        }
    }

    public sealed class EventBandTuning
    {
        /// <summary>About one event in this band every MeanDays at full activity.</summary>
        public double MeanDays;
        /// <summary>Never two events of this band closer than this.</summary>
        public int MinGapDays;
    }

    public sealed class SparkMagnitudesTuning
    {
        /// <summary>Quantile of the spark's size draw from which it counts as medium, large, huge.</summary>
        public double Medium = 0.5;
        public double Large = 0.85;
        public double Huge = 0.97;
    }

    public sealed class EventBalanceTuning
    {
        /// <summary>With events on, outcome medians stay within this share of events off.</summary>
        public double MedianTolerance = 0.10;
        /// <summary>Outcome bucket shares stay within this many points.</summary>
        public double BucketPoints = 5;
        /// <summary>No archetype brings more than this share of a career's fans...</summary>
        public double MaxArchetypeFanShare = 0.15;
        /// <summary>...in more than this share of careers.</summary>
        public double MaxArchetypeCareerShare = 0.1;
    }

    /// <summary>
    /// The musical universe (specs/S4-events.md "The musical universe: roster and artist states"). Placeholders. Mirrored in
    /// tuning.json "universe". The roster itself is drawn by T63.
    /// </summary>
    public sealed class UniverseTuning
    {
        /// <summary>Real artists drawn into a save's active roster (150-300).</summary>
        public int RosterSize = 220;
        /// <summary>About this many of them start major or legendary (20-40).</summary>
        public int Headliners = 30;
        /// <summary>The chance an artist starts in a state its real stature wouldn't suggest. Small: a rare reversal is a delight.</summary>
        public double ReversalChance = 0.05;
    }
}
