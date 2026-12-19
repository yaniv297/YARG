using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>What the band can ask of another local band.</summary>
    public enum BandAsk
    {
        /// <summary>Open for a bigger band at their venue.</summary>
        Support,
        /// <summary>Share a night with a band of about the same size.</summary>
        CoHeadline,
        /// <summary>Have a band no bigger than this one open a gig already booked.</summary>
        Invite,
    }

    public sealed class BandAnswer
    {
        public bool Accepted;
        /// <summary>What happened, in plain words.</summary>
        public string Words;
        public Booking Booking;
    }

    public sealed partial class Career
    {
        /// <summary>A band asked, yes or no, isn't asked again for this many days.</summary>
        public const int BandAskRestDays = 28;

        private const int BandAskNotice = 10;

        /// <summary>The fellow bands the player knows of, biggest first.</summary>
        public List<CastMember> LocalBands(CareerState state) =>
            state.Cast.Where(c => c != null && c.Role == "fellowBand").OrderByDescending(c => c.Size).ThenBy(c => c.Name).ToList();

        /// <summary>How big the band is, on the same scale as venues: the biggest tier it has at least half filled.</summary>
        public int BandSize(CareerState state) => state.Gigs
            .Where(g => g.Capacity > 0 && g.Attendance >= g.Capacity / 2)
            .Select(g => World.City.Venues.FirstOrDefault(v => v.Id == g.VenueId)?.Tier ?? 1)
            .DefaultIfEmpty(1).Max();

        /// <summary>What makes sense to ask this band, given the two sizes.</summary>
        public List<BandAsk> AsksFor(CareerState state, CastMember band)
        {
            int ours = BandSize(state);
            var list = new List<BandAsk>();
            if (band.Size > ours) list.Add(BandAsk.Support);
            if (Math.Abs(band.Size - ours) <= 1) list.Add(BandAsk.CoHeadline);
            if (band.Size <= ours) list.Add(BandAsk.Invite);
            return list;
        }

        /// <summary>The next booked gig nobody else is playing, or null.</summary>
        public Booking GigWithoutGuest(CareerState state) => state.Bookings
            .Where(b => b.Status == BookingStatus.Booked && b.Date > state.Today && b.Guest == null && b.Special == null && b.VenueId != null)
            .OrderBy(b => b.Date.Day).FirstOrDefault();

        public Outcome<BandAnswer> AskBand(CareerState state, int bandId, BandAsk ask)
        {
            var next = state.Clone();
            var band = next.Cast.FirstOrDefault(c => c != null && c.Id == bandId) ?? throw new ArgumentException("no band " + bandId, nameof(bandId));
            var answer = new BandAnswer();
            Outcome<BandAnswer> No(string words, bool asked)
            {
                answer.Words = words;
                if (asked) return new Outcome<BandAnswer>(next, answer);
                return new Outcome<BandAnswer>(state.Clone(), answer);
            }

            if (band.AwayUntil.HasValue && band.AwayUntil.Value > next.Today) return No(band.Name + " aren't around at the moment.", false);
            if (band.AskedOn.HasValue && next.Today.DaysSince(band.AskedOn.Value) < BandAskRestDays) return No("You asked them not long ago. Give it a few weeks.", false);
            if (!AsksFor(next, band).Contains(ask)) return No("That wouldn't make sense with the two bands the size they are.", false);

            var gig = ask == BandAsk.Invite ? GigWithoutGuest(next) : null;
            if (ask == BandAsk.Invite && gig == null) return No("Book a gig first, then ask them along.", false);
            var venue = ask == BandAsk.Invite ? null : World.City.Venues.FirstOrDefault(v => v.Id == band.LinkedId);
            var date = default(GameDate);
            if (ask != BandAsk.Invite)
            {
                if (venue == null) return No(band.Name + " haven't got a night of their own to share.", false);
                date = BookingDates(next, venue.Id).FirstOrDefault(d => d.DaysSince(next.Today) >= BandAskNotice);
                if (date.Day == 0) return No("There's no free night at " + venue.Name + " just now.", false);
            }

            // The answer: warmth and gigs played count, the gap in size counts against, and a little luck.
            band.AskedOn = next.Today;
            double keen = (ask == BandAsk.Invite ? 0.8 : ask == BandAsk.CoHeadline ? 0.55 : 0.6) + band.Warmth
                          + Math.Min(0.2, 0.02 * next.Gigs.Count) - 0.2 * Math.Max(0, band.Size - BandSize(next) - 1);
            if (Rng.For(next.Seed, "askband", bandId, next.Today.Day).NextDouble() >= keen)
                return No(band.Name + " can't make it work this time. No hard feelings.", true);

            answer.Accepted = true;
            band.Warmth = Math.Min(1, band.Warmth + 0.05);
            if (ask == BandAsk.Invite)
            {
                gig = next.Bookings.First(b => b.Id == gig.Id);
                gig.Guest = band.Name;
                gig.Turnout = (gig.Turnout ?? 1) * 1.1;
                answer.Booking = gig;
                return No(band.Name + " are in. They'll open the night on " + gig.Date.Spoken(next.Today) + ".", true);
            }

            var deal = Deals.Offered(World, next, venue);
            var booking = new Booking
            {
                Id = next.TakeEventId(), VenueId = venue.Id, Date = date, BookedOn = next.Today, Status = BookingStatus.Booked, Deal = deal, Guest = band.Name,
                Turnout = ask == BandAsk.Support ? 1.35 : 1.25,
            };
            next.Bookings.Add(booking);
            int reserve = Math.Min(deal.Costs, Math.Max(0, Money.Available(next)));
            if (reserve > 0) Money.Reserve(next, LedgerKinds.GigCosts, reserve, booking: booking.Id);
            answer.Booking = booking;
            return No(band.Name + " say yes: " + venue.Name + ", " + date.Spoken(next.Today) + ".", true);
        }
    }
}
