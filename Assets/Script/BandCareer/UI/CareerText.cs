using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Plain facts about venues, deals and money as the screens write them. Anything with an opinion in it (answers,
    /// reports, descriptions) comes from the Sim's Words instead.
    /// </summary>
    public static class CareerText
    {
        /// <summary>The venue of a booking, or the place of a special gig that isn't at a venue.</summary>
        public static VenueDef Where(Booking booking)
        {
            var city = CareerApp.World.City;
            return booking.VenueId != null ? city.Venue(booking.VenueId) : city.Places.FirstOrDefault(p => p.Id == booking.Special?.PlaceId);
        }

        public static string WhereName(Booking booking) => Where(booking)?.Name ?? "A gig";

        public static int SetMinutes(Booking booking) =>
            booking.Special != null && booking.Special.SetMinutes > 0 ? booking.Special.SetMinutes : CareerApp.World.SlotMinutes(Where(booking));

        /// <summary>"Camden · holds 120"</summary>
        public static string Room(VenueDef venue) => venue.Area + " · holds " + Number(venue.Capacity);

        /// <summary>"Indie &amp; alternative, punk and rock": the scenes a venue books, most booked first.</summary>
        public static string Audience(VenueDef venue)
        {
            var names = venue.Scenes.Where(s => s.Value > 0).OrderByDescending(s => s.Value)
                .Select((s, i) => i == 0 ? CareerApp.World.Scene(s.Key).Name : CareerApp.World.Scene(s.Key).Name.ToLowerInvariant());
            return List(names.ToList());
        }

        /// <summary>The venue's main scene alone, for a column.</summary>
        public static string MainScene(VenueDef venue) => CareerApp.World.Scene(venue.Scenes.OrderByDescending(s => s.Value).First().Key).Name;

        public static string Deal(VenueDeal deal)
        {
            if (deal == null) return null;
            string share = Math.Round(deal.Share * 100).ToString(CultureInfo.InvariantCulture) + "%";
            switch (deal.Kind)
            {
                case DealKinds.Guarantee:
                    return deal.Share > 0
                        ? CareerApp.Money(deal.Fee) + " guaranteed, plus " + share + " of ticket money"
                        : CareerApp.Money(deal.Fee) + " guaranteed";
                case DealKinds.Door: return share + " of the door, tickets " + CareerApp.Money(deal.Ticket);
                case DealKinds.Promoter: return share + " of ticket money, the promoter pays the costs";
                default: return CareerApp.Money(deal.Fee) + " fee";
            }
        }

        /// <summary>"about £40 up", "about £25 down", "about even": an estimate, so it's rounded.</summary>
        public static string Profit(int amount)
        {
            int step = Math.Abs(amount) < 200 ? 5 : Math.Abs(amount) < 2000 ? 10 : 100;
            int rounded = (int) Math.Round(amount / (double) step, MidpointRounding.AwayFromZero) * step;
            return rounded == 0 ? "about even" : "about " + CareerApp.Money(Math.Abs(rounded)) + (rounded > 0 ? " up" : " down");
        }

        /// <summary>The figures a gig is decided on: the deal, the crowd and the money.</summary>
        public static void Estimate(CareerStack stack, GigEstimate estimate, VenueDef venue)
        {
            stack.Fact("Deal", Deal(estimate.Deal));
            stack.Fact("Expected crowd", Roughly(estimate.ExpectedAttendance) + " of " + Number(venue.Capacity));
            stack.Fact("If it goes as expected", Profit(estimate.Expected));
            stack.Fact("If it sells out", Profit(estimate.SoldOut));
            stack.Fact("The most it can cost", estimate.MaxLoss > 0 ? CareerApp.Money(estimate.MaxLoss) : "Nothing");
        }

        /// <summary>"98.2%"</summary>
        public static string Percent(double share) => (share * 100).ToString(share >= 0.9995 ? "0" : "0.#", CultureInfo.InvariantCulture) + "%";

        /// <summary>"9 January, Year 1"</summary>
        public static string DateAndYear(GameDate date) => date.Calendar.ToString("d MMMM", CultureInfo.InvariantCulture) + ", Year " + date.Year;

        public static string DaysAway(int days) => days == 0 ? "Tonight" : days == 1 ? "Tomorrow" : "In " + days + " days";

        /// <summary>"Once", "Twice", "3 times"</summary>
        public static string Times(int n) => n == 1 ? "Once" : n == 2 ? "Twice" : n + " times";

        public static string Number(int n) => n.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>A crowd as a person would guess it: 37 is "about 35", 412 is "about 400".</summary>
        public static string Roughly(int n)
        {
            if (n < 10) return "a handful";
            int step = n < 100 ? 5 : n < 500 ? 25 : n < 2000 ? 50 : 250;
            return "about " + Number((int) Math.Round(n / (double) step) * step);
        }

        public static string Ledger(LedgerEntry entry)
        {
            var state = CareerApp.State;
            string gig = entry.GigId == null ? null : state.Gigs.FirstOrDefault(g => g.Id == entry.GigId)?.VenueId;
            string venue = gig == null ? null : CareerApp.World.City.Venue(gig)?.Name;
            string At(string what) => venue == null ? what : what + ", " + venue;
            switch (entry.Kind)
            {
                case LedgerKinds.Start: return "Savings to start with";
                case LedgerKinds.DayJobs: return "Day jobs";
                case LedgerKinds.GigFee: return At("Gig");
                case LedgerKinds.GigCosts: return At("Gig costs");
                case LedgerKinds.Merch: return At("Merch");
                case LedgerKinds.Cancellation: return "Cancelled gig";
                case LedgerKinds.Recording: return "Recording";
                case LedgerKinds.Promotion: return "Promotion";
                case LedgerKinds.Streaming: return "Streaming";
                case LedgerKinds.DirectSales: return "Record sales";
                default: return char.ToUpperInvariant(entry.Kind[0]) + entry.Kind.Substring(1);
            }
        }

        /// <summary>"a, b and c"</summary>
        public static string List(IReadOnlyList<string> parts)
        {
            if (parts.Count == 0) return "";
            return parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
        }
    }
}
