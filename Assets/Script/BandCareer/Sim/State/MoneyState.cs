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
        /// <summary>12-16 (S6 job 2): who paid a cost (Payers); null on income. Only the band's own money is in the ledger today.</summary>
        public string PaidBy;

        internal LedgerEntry Copy() => new LedgerEntry
        {
            Id = Id, Date = Date, Kind = Kind, Amount = Amount, GigId = GigId, BookingId = BookingId, RecordingId = RecordingId,
            ReleaseId = ReleaseId, ProjectId = ProjectId, PromotionId = PromotionId, EventId = EventId, PaidBy = PaidBy,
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

    /// <summary>MONEY T129: one release's lifetime record money. What it has earned so far stays here even when the ledger pays the back catalogue as one line.</summary>
    public sealed class ReleaseIncome
    {
        /// <summary>Pounds paid into the band's funds so far.</summary>
        public int Streaming, Sales;
        /// <summary>Earned since the last payday.</summary>
        public double StreamingOwed, SalesOwed;
        /// <summary>Copies sold, ever and last week.</summary>
        public double Copies, LastCopies;
        /// <summary>People who own it and still follow the band's records (a few drift off every week, new ones take their place).</summary>
        public double Owners;

        [Newtonsoft.Json.JsonIgnore] public int Total => Streaming + Sales;

        internal ReleaseIncome Copy() => new ReleaseIncome
        {
            Streaming = Streaming, Sales = Sales, StreamingOwed = StreamingOwed, SalesOwed = SalesOwed, Copies = Copies, LastCopies = LastCopies, Owners = Owners,
        };
    }

    /// <summary>MONEY T128: what a venue pays and what the night costs the band. Agreed at booking and kept on the booking.</summary>
    public sealed class VenueDeal
    {
        /// <summary>One of DealKinds.</summary>
        public string Kind;
        /// <summary>The flat fee, or the guarantee. 0 under a door split.</summary>
        public int Fee;
        /// <summary>The band's share of ticket money (0 for a flat fee). On a promoter-backed night (T143) it is the one number a booking agent or a promoter who remembers the band can improve later.</summary>
        public double Share;
        /// <summary>The ticket price, pounds. 0 at a flat-fee pub.</summary>
        public int Ticket;
        /// <summary>The band's costs for the night, its share of the venue's included.</summary>
        public int Costs;

        /// <summary>What the venue pays for this many people, before costs.</summary>
        public int Pays(int people) => Fee + (int) System.Math.Floor(Share * Ticket * people + 1e-9);

        internal VenueDeal Copy() => new VenueDeal { Kind = Kind, Fee = Fee, Share = Share, Ticket = Ticket, Costs = Costs };
    }

    public static class DealKinds
    {
        /// <summary>T143: Promoter = a promoter carries every cost of the night and pays the band a share of the ticket money.</summary>
        public const string Flat = "flat", Guarantee = "guarantee", Door = "door", Promoter = "promoter";
    }

    /// <summary>12-16 S6 ruling: who paid a cost. Only the band pays today; a label deal, a crowdfunding campaign or a promoter later.</summary>
    public static class Payers
    {
        public const string Band = "band", Label = "label", Crowdfunding = "crowdfunding", Promoter = "promoter";
    }

    public static class LedgerKinds
    {
        public const string Start = "start", DayJobs = "day jobs", GigFee = "gig fee", GigCosts = "gig costs", Cancellation = "cancellation",
            Recording = "recording", Promotion = "promotion", Event = "event", Merch = "merch", Shirts = "shirts", Streaming = "streaming", DirectSales = "direct sales";
    }
}
