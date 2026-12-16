using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// MONEY T127: every money movement goes through here, so funds always equal the ledger's sum. No debt: a purchase needs
    /// money available after commitments, and a bill never takes funds below zero.
    /// </summary>
    public static class Money
    {
        /// <summary>Funds minus everything reserved.</summary>
        public static int Available(CareerState s) => s.Funds - (s.Commitments?.Sum(c => c.Amount) ?? 0);

        /// <summary>T129: record income (streaming and direct sales) paid in the last so many days.</summary>
        public static int CatalogueIncome(CareerState s, int days = 365) =>
            s.Ledger.Where(e => (e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales) && s.Today.DaysSince(e.Date) < days).Sum(e => e.Amount);

        internal static LedgerEntry Record(CareerState s, string kind, int amount, int? gig = null, int? booking = null, int? recording = null,
            int? release = null, int? project = null, int? promotion = null, int? eventId = null)
        {
            var e = new LedgerEntry
            {
                Id = s.TakeMoneyId(), Date = s.Today, Kind = kind, Amount = amount, GigId = gig, BookingId = booking, RecordingId = recording,
                ReleaseId = release, ProjectId = project, PromotionId = promotion, EventId = eventId,
                PaidBy = amount < 0 ? Payers.Band : null, // every cost in the ledger is the band's own money
            };
            s.Ledger.Add(e);
            s.Funds += amount;
            return e;
        }

        /// <summary>Pays for a purchase, or throws if it isn't affordable after commitments.</summary>
        internal static void Spend(CareerState s, string kind, int cost, string what, int? recording = null, int? release = null, int? project = null, int? promotion = null, int? booking = null)
        {
            if (Available(s) < cost) throw new InvalidOperationException("not enough money for " + what);
            Record(s, kind, -cost, recording: recording, release: release, project: project, promotion: promotion, booking: booking);
        }

        /// <summary>An unforeseen bill: as much as the band has available, so it never eats money set aside. Returns what was paid.</summary>
        internal static int Bill(CareerState s, string kind, int amount, int? eventId = null, int? booking = null)
        {
            int paid = Math.Min(Math.Max(0, amount), Math.Max(0, Available(s)));
            Record(s, kind, -paid, booking: booking, eventId: eventId);
            return paid;
        }

        internal static Commitment Reserve(CareerState s, string kind, int amount, int? booking = null, int? project = null)
        {
            var c = new Commitment { Id = s.TakeMoneyId(), Date = s.Today, Kind = kind, Amount = Math.Max(0, amount), BookingId = booking, ProjectId = project };
            s.Commitments.Add(c);
            return c;
        }

        /// <summary>
        /// T128: the night's money, once the reservation is dropped. Costs never exceed what was agreed, nor what the band has
        /// (only a pub takes a band that can't cover them). Returns the costs paid.
        /// </summary>
        internal static int Settle(CareerState s, int booking, int fee, int merch, int costs)
        {
            Release(s, booking);
            if (fee > 0) Record(s, LedgerKinds.GigFee, fee, booking: booking);
            if (merch > 0) Record(s, LedgerKinds.Merch, merch, booking: booking);
            costs = Math.Min(costs, Math.Max(0, Available(s)));
            Record(s, LedgerKinds.GigCosts, -costs, booking: booking);
            return costs;
        }

        /// <summary>Drops a booking's reservation (settled at the gig, or cancelled).</summary>
        internal static void Release(CareerState s, int bookingId) => s.Commitments.RemoveAll(c => c.BookingId == bookingId);
    }
}
