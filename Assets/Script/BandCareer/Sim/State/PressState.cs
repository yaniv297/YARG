using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// One publication's memory of the band (specs/S3-albums.md "Memory of the band"): the records it reviewed and what it
    /// thought, the ones it passed on, whether it champions the band and its last impression.
    /// </summary>
    public sealed class PublicationMemory
    {
        /// <summary>Its reviews of the band's records, oldest first.</summary>
        public List<PressReview> Reviews = new List<PressReview>();
        /// <summary>Records it looked at on release and didn't review (it may still review one late while it keeps growing).</summary>
        public List<int> Passed = new List<int>();
        /// <summary>It loved the band early (or found it late and loved it): it notices later records more and starts warmer.</summary>
        public bool Champion;
        public GameDate? ChampionSince;
        /// <summary>A champion that went off the band when a record moved away from what it loved.</summary>
        public GameDate? SouredOn;
        /// <summary>Its last verdict on the band, 0..1; null before its first review.</summary>
        public double? LastImpression;
        /// <summary>S4: records whose review an event pushed back (delayReview): it decides on them on that date instead of release week.</summary>
        public List<DelayedReview> Delayed = new List<DelayedReview>();

        internal PublicationMemory Copy() => new PublicationMemory
        {
            Reviews = StateCopy.List(Reviews, r => r?.Copy()), Passed = StateCopy.List(Passed, x => x), Champion = Champion,
            ChampionSince = ChampionSince, SouredOn = SouredOn, LastImpression = LastImpression, Delayed = StateCopy.List(Delayed, d => d?.Copy()),
        };
    }

    /// <summary>A review an event pushed back: the publication decides on the record on Until (the first Monday on or after it).</summary>
    public sealed class DelayedReview
    {
        public int ReleaseId;
        public GameDate Until;
        public int? EventId;

        internal DelayedReview Copy() => new DelayedReview { ReleaseId = ReleaseId, Until = Until, EventId = EventId };
    }

    /// <summary>One review of one record. The verdict is hidden; the player sees the line and words.</summary>
    public sealed class PressReview
    {
        public int ReleaseId;
        public GameDate Date;
        /// <summary>0..1 (hidden).</summary>
        public double Verdict;
        /// <summary>The quote-style line, in words.</summary>
        public string Line;
        /// <summary>It came weeks after release, because the record kept growing.</summary>
        public bool Late;

        internal PressReview Copy() => new PressReview { ReleaseId = ReleaseId, Date = Date, Verdict = Verdict, Line = Line, Late = Late };
    }
}
