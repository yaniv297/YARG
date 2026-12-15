using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// MONEY T127: one money movement. Funds are the sum of every entry. Linked to what it was for, so a gig's, a release's
    /// or a project's finances can be shown later.
    /// </summary>
    public sealed class LedgerEntry
    {
        public int Id;
        public GameDate Date;
        /// <summary>One of LedgerKinds.</summary>
        public string Kind;
        /// <summary>Pounds, + in, - out.</summary>
        public int Amount;
        public int? GigId, BookingId, RecordingId, ReleaseId, ProjectId, PromotionId, EventId;

        internal LedgerEntry Copy() => new LedgerEntry
        {
            Id = Id, Date = Date, Kind = Kind, Amount = Amount, GigId = GigId, BookingId = BookingId, RecordingId = RecordingId,
            ReleaseId = ReleaseId, ProjectId = ProjectId, PromotionId = PromotionId, EventId = EventId,
        };
    }

    /// <summary>MONEY T127: money set aside for a confirmed cost (a booking's costs). Not spent: released when settled or cancelled.</summary>
    public sealed class Commitment
    {
        public int Id;
        public GameDate Date;
        public string Kind;
        public int Amount;
        public int? BookingId, ProjectId;

        internal Commitment Copy() => new Commitment { Id = Id, Date = Date, Kind = Kind, Amount = Amount, BookingId = BookingId, ProjectId = ProjectId };
    }

    public static class LedgerKinds
    {
        public const string Start = "start", DayJobs = "day jobs", GigFee = "gig fee", GigCosts = "gig costs", Cancellation = "cancellation",
            Recording = "recording", Promotion = "promotion", Event = "event";
    }
}
