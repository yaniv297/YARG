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

        internal static LedgerEntry Record(CareerState s, string kind, int amount, int? gig = null, int? booking = null, int? recording = null,
            int? release = null, int? project = null, int? promotion = null, int? eventId = null)
        {
            var e = new LedgerEntry
            {
                Id = s.TakeMoneyId(), Date = s.Today, Kind = kind, Amount = amount, GigId = gig, BookingId = booking, RecordingId = recording,
                ReleaseId = release, ProjectId = project, PromotionId = promotion, EventId = eventId,
            };
            s.Ledger.Add(e);
            s.Funds += amount;
            return e;
        }

        /// <summary>Pays for a purchase, or throws if it isn't affordable after commitments.</summary>
        internal static void Spend(CareerState s, string kind, int cost, string what, int? recording = null, int? release = null, int? project = null, int? promotion = null)
        {
            if (Available(s) < cost) throw new InvalidOperationException("not enough money for " + what);
            Record(s, kind, -cost, recording: recording, release: release, project: project, promotion: promotion);
        }

        /// <summary>An unforeseen bill: as much as the band has, never below zero.</summary>
        internal static void Bill(CareerState s, string kind, int amount, int? eventId = null, int? booking = null) =>
            Record(s, kind, -Math.Min(Math.Max(0, amount), Math.Max(0, s.Funds)), booking: booking, eventId: eventId);

        internal static Commitment Reserve(CareerState s, string kind, int amount, int? booking = null, int? project = null)
        {
            var c = new Commitment { Id = s.TakeMoneyId(), Date = s.Today, Kind = kind, Amount = Math.Max(0, amount), BookingId = booking, ProjectId = project };
            s.Commitments.Add(c);
            return c;
        }

        /// <summary>Drops a booking's reservation (settled at the gig, or cancelled).</summary>
        internal static void Release(CareerState s, int bookingId) => s.Commitments.RemoveAll(c => c.BookingId == bookingId);
    }
}
