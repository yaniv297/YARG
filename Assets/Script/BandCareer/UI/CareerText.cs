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

        public static string WhereName(Booking booking) => Where(booking) is VenueDef v ? VenueName(v) : "A gig";

        /// <summary>
        /// 12-29 (Yaniv: "whenever you list a venue name, tell me which city it is in, especially once I go outside of town"):
        /// a venue's name with its city when it's away from home ("The Stage Door, Brighton"). Use it wherever a venue is named.
        /// </summary>
        public static string VenueName(VenueDef v) => v == null ? "" : v.Name + (CareerApp.World.IsAway(v) ? ", " + CareerApp.World.CityOf(v).Name : "");

        public static int SetMinutes(Booking booking) => CareerApp.Career.SlotMinutes(CareerApp.State, booking);

        /// <summary>"First on the bill", "Supporting", or null for the band's own show.</summary>
        public static string Bill(Billing billing) => billing == Billing.Opening ? "First on the bill" : billing == Billing.Support ? "Supporting" : null;

        /// <summary>How long a band's very first gig is: the new band's short set, or the smallest venues' slot without that rule.</summary>
        public static int FirstSetMinutes
        {
            get
            {
                var tiers = CareerApp.World.Tuning.Tiers;
                return tiers.NewBandGigs > 0 ? Math.Min(tiers.SlotMinutes[0], tiers.NewBandSlotMinutes) : tiers.SlotMinutes[0];
            }
        }

        /// <summary>Whether a set is so much shorter than its slot that the crowd feels cheated.</summary>
        public static bool IsShort(double seconds, double slotSeconds) => seconds < CareerApp.World.Tuning.Reception.ShortSetShare * slotSeconds;

        /// <summary>"Camden · holds 120"</summary>
        public static string Room(VenueDef venue) => venue.Area + " · holds " + Number(venue.Capacity);

        /// <summary>"Indie &amp; alternative, punk and rock": the scenes a venue books, most booked first.</summary>
        public static string Audience(VenueDef venue)
        {
            var names = venue.Scenes.Where(s => s.Value > 0).OrderByDescending(s => s.Value)
                .Select((s, i) => i == 0 ? CareerApp.World.Scene(s.Key).Name : CareerApp.World.Scene(s.Key).Name.ToLowerInvariant());
            return List(names.ToList());
        }

        /// <summary>"Half indie, some punk, a few rock": who comes to a venue, in plain shares.</summary>
        public static string WhoComes(VenueDef venue)
        {
            var scenes = venue.Scenes.Where(s => s.Value > 0).OrderByDescending(s => s.Value).ToList();
            double all = scenes.Sum(s => s.Value);
            if (scenes.Count == 1) return "All " + scenes[0].Key;
            string Share(double v) => v >= 0.65 ? "mostly" : v >= 0.45 ? "half" : v >= 0.35 ? "a lot of" : v >= 0.25 ? "some" : "a few";
            string text = string.Join(", ", scenes.Select(s => Share(s.Value / all) + " " + s.Key));
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        /// <summary>The venue's one or two main scenes, for a column: "Punk and rock" when the second matters nearly as much.</summary>
        public static string MainScenes(VenueDef venue)
        {
            var scenes = venue.Scenes.Where(s => s.Value > 0).OrderByDescending(s => s.Value).ToList();
            // Two full names ("Folk & singer-songwriter and indie & alternative") don't fit, and the short ids read well.
            string first = scenes[0].Key;
            first = char.ToUpperInvariant(first[0]) + first.Substring(1);
            return scenes.Count < 2 || scenes[1].Value < 0.5 * scenes[0].Value ? CareerApp.World.Scene(scenes[0].Key).Name : first + " and " + scenes[1].Key;
        }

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

        /// <summary>
        /// What to do about the deal on offer, for a band that draws what this one does: take it, go through the promoter, or
        /// leave the room for later. Reads the estimate's own figures and changes nothing.
        /// </summary>
        public static string Advice(GigEstimate estimate, VenueDef venue)
        {
            var own = estimate.Deal;
            var promoted = estimate.Promoter;
            if (own.Kind == DealKinds.Flat)
                return estimate.Expected >= 0 ? "A fair deal for a band your size: a set fee, and nothing to gamble." : null;

            // How many through the door pay for the night, merch included at the expected crowd's rate a head.
            int expected = estimate.ExpectedAttendance;
            double merchAHead = expected <= 0 ? 0 : (estimate.Expected + own.Costs - own.Pays(expected)) / (double) expected;
            int needed = 0;
            while (needed <= venue.Capacity && own.Pays(needed) + merchAHead * needed < own.Costs) needed++;
            string breakEven = needed > venue.Capacity
                ? "On your own this can't pay for itself, even full."
                : "On your own you need about " + Number(needed) + " in to break even; expect about " + Number(expected) + ".";

            bool canRisk = estimate.Affordable && estimate.Expected >= 0;
            if (promoted == null) return canRisk ? "A fair deal for your size. " + breakEven : "Too big for the band yet. " + breakEven;
            if (!canRisk) return "Go through the promoter. " + breakEven;
            // Carrying the risk has to be worth something: a fifth of what's at stake, and never under £20.
            return estimate.Expected - promoted.Expected < Math.Max(20, estimate.MaxLoss / 5)
                ? "Go through the promoter: on your own you'd risk " + CareerApp.Money(estimate.MaxLoss) + " to make little more."
                : "Worth taking on yourselves. " + breakEven;
        }

        /// <summary>
        /// A night ahead as a card: the expected crowd, the set and the money as three figures, then who comes and where the money
        /// lands as bars, and the deal.
        /// </summary>
        public static void EstimateCard(CareerStack stack, GigEstimate estimate, VenueDef venue, int minutes)
        {
            string crowd = Crowd(estimate.ExpectedAttendance, venue.Capacity);
            crowd = crowd.StartsWith("about ") ? crowd.Substring(6) : Capital(crowd);
            stack.Figures(
                (Glyph.Fans, crowd, "expected, of " + Number(venue.Capacity), CareerTheme.Bright),
                (Glyph.Time, minutes + " min", "Set", CareerTheme.Bright),
                (Glyph.Money, Signed(estimate.Expected), "As expected", estimate.Expected < 0 ? CareerTheme.Amber : CareerTheme.Green));
            var scenes = venue.Scenes.Where(x => x.Value > 0).OrderByDescending(x => x.Value).ToList();
            if (scenes.Count > 0) stack.Parts("Who comes", WhoComes(venue), scenes.Select(x => (x.Value, CareerWho.Genre(x.Key))));
            stack.Money("The night's money", Profit(estimate.Expected), -estimate.MaxLoss, estimate.Expected, estimate.SoldOut,
                estimate.MaxLoss > 0 ? "costs " + CareerApp.Money(estimate.MaxLoss) + " at most" : "costs nothing", "sold out: " + Profit(estimate.SoldOut));
            stack.Space(8f);
        }

        /// <summary>Money rounded as <see cref="Profit"/> does, short, with its sign: "+£20", "-£50", "Even".</summary>
        public static string Signed(int amount)
        {
            int step = Math.Abs(amount) < 200 ? 5 : Math.Abs(amount) < 2000 ? 10 : 100;
            int rounded = (int) Math.Round(amount / (double) step, MidpointRounding.AwayFromZero) * step;
            return rounded == 0 ? "Even" : (rounded > 0 ? "+" : "-") + CareerApp.Money(Math.Abs(rounded));
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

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

        /// <summary>The same for a place that only holds so many: never a guess above what it holds.</summary>
        public static string Crowd(int n, int holds) =>
            n >= holds ? "full" : n * 20 >= holds * 19 ? "nearly full" : Roughly(n);

        /// <summary>"about 70 of 120", "full, all 120"</summary>
        public static string CrowdOf(int n, int holds)
        {
            string crowd = Crowd(n, holds);
            return crowd == "full" ? "full, all " + Number(holds) : crowd == "nearly full" ? "nearly all " + Number(holds) : crowd + " of " + Number(holds);
        }

        /// <summary>"a, b and c"</summary>
        public static string List(IReadOnlyList<string> parts)
        {
            if (parts.Count == 0) return "";
            return parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
        }
    }
}
