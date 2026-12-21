using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>The band's money in plain words: months, kinds, and single payments with what they were for.</summary>
    public static class CareerMoney
    {
        private static CareerState State => CareerApp.State;

        /// <summary>This month so far, or null when nothing has come in or gone out.</summary>
        public static MoneyMonth ThisMonth()
        {
            var last = CareerApp.Career.MoneyHistory(State).LastOrDefault();
            return last != null && IsNow(last) ? last : null;
        }

        public static bool IsNow(MoneyMonth m) => m.Year == State.Today.Calendar.Year && m.Month == State.Today.Calendar.Month;

        /// <summary>The first of the month, to write its name and year with.</summary>
        public static DateTime First(MoneyMonth m) => new DateTime(m.Year, m.Month, 1);

        public static string Name(MoneyMonth m) => First(m).ToString("MMMM", CultureInfo.InvariantCulture);

        /// <summary>The career's year the month is in.</summary>
        public static int Year(MoneyMonth m) => State.Today.Year - (State.Today.Calendar.Year - m.Year);

        /// <summary>What the band had on its first day, if that was this month.</summary>
        public static int Savings(MoneyMonth m) => m.In.Where(k => k.Key == LedgerKinds.Start).Sum(k => k.Value);

        /// <summary>What the month made or lost. The savings the band started with aren't something it made.</summary>
        public static int Made(MoneyMonth m) => m.Net - Savings(m);

        /// <summary>"+£40", "-£60"</summary>
        public static string Signed(int amount) => (amount > 0 ? "+" : "") + CareerApp.Money(amount);

        /// <summary>"Up £560", "Down £60", "Even"</summary>
        public static string UpOrDown(int net) => net == 0 ? "Even" : (net > 0 ? "Up " : "Down ") + CareerApp.Money(Math.Abs(net));

        /// <summary>A month's worth of one kind of money.</summary>
        public static string Kind(string kind)
        {
            switch (kind)
            {
                case LedgerKinds.Start: return "Savings to start with";
                case LedgerKinds.DayJobs: return "Day jobs";
                case LedgerKinds.GigFee: return "Gigs";
                case LedgerKinds.GigCosts: return "Gig costs";
                case LedgerKinds.Merch: return "Merch";
                case LedgerKinds.Shirts: return "T-shirts";
                case LedgerKinds.Cancellation: return "Cancelled gigs";
                case LedgerKinds.Recording: return "Recording";
                case LedgerKinds.Promotion: return "Promotion";
                case LedgerKinds.Streaming: return "Streaming";
                case LedgerKinds.DirectSales: return "Record sales";
                case LedgerKinds.Event: return "One-offs";
                default: return char.ToUpperInvariant(kind[0]) + kind.Substring(1);
            }
        }

        /// <summary>The colour of a kind of money, from the part of the career it's about.</summary>
        public static Color ColorOf(string kind)
        {
            switch (kind)
            {
                case LedgerKinds.GigFee:
                case LedgerKinds.GigCosts:
                case LedgerKinds.Cancellation: return CareerTheme.LiveColor;
                case LedgerKinds.Merch:
                case LedgerKinds.Shirts: return CareerTheme.FansColor;
                case LedgerKinds.Recording:
                case LedgerKinds.DirectSales: return CareerTheme.RecordsColor;
                case LedgerKinds.Streaming: return CareerTheme.PlaylistColor;
                case LedgerKinds.Promotion: return CareerTheme.PressColor;
                case LedgerKinds.DayJobs:
                case LedgerKinds.Start: return CareerTheme.MoneyColor;
                default: return CareerTheme.Muted;
            }
        }

        /// <summary>
        /// Up to a year of months as pairs of bars, what came in beside what went out, the month in question picked out. Returns
        /// the height used.
        /// </summary>
        public static float Months(RectTransform parent, float x, float y, float width, IReadOnlyList<MoneyMonth> months, MoneyMonth picked, float barsHeight = 120f)
        {
            const float labelHeight = 26f;
            int count = months.Count;
            if (count == 0) return 0f;
            float most = 1f;
            foreach (var m in months) most = Mathf.Max(most, m.In.Sum(k => k.Value) - Savings(m), m.Out.Sum(k => k.Value));
            float slot = width / Mathf.Max(count, 6), bar = Mathf.Min(18f, (slot - 14f) / 2f);
            for (int i = 0; i < count; i++)
            {
                var m = months[i];
                bool on = m == picked;
                float left = x + i * slot + (slot - 2f * bar - 4f) / 2f;
                float earned = (m.In.Sum(k => k.Value) - Savings(m)) / most, spent = m.Out.Sum(k => k.Value) / most;
                var green = CareerTheme.Green;
                // Out in the colour for money spent, as the visual system has it.
                var pale = CareerTheme.Red;
                pale.a = 0.8f;
                if (!on)
                {
                    green.a = 0.5f;
                    pale.a = 0.4f;
                }

                float h = Mathf.Max(earned > 0f ? 3f : 0f, barsHeight * earned);
                if (h > 0f) Ui.Box(parent, "In", green, 3f).rectTransform.Place(left, y + barsHeight - h, bar, h);
                h = Mathf.Max(spent > 0f ? 3f : 0f, barsHeight * spent);
                if (h > 0f) Ui.Box(parent, "Out", pale, 3f).rectTransform.Place(left + bar + 4f, y + barsHeight - h, bar, h);
                Ui.Text(parent, "Month", First(m).ToString("MMM", CultureInfo.InvariantCulture), CareerTheme.Day, on ? CareerTheme.Now : CareerTheme.Muted, TMPro.TextAlignmentOptions.Top)
                    .rectTransform.Place(x + i * slot, y + barsHeight + 6f, slot, labelHeight);
            }

            Ui.Box(parent, "Base", CareerTheme.PanelEdge).rectTransform.Place(x, y + barsHeight, width, 2f);
            return barsHeight + 6f + labelHeight;
        }

        /// <summary>One bar split by kind of money, each in its colour, so the biggest part shows at a glance.</summary>
        public static void Split(RectTransform parent, float x, float y, float width, List<KeyValuePair<string, int>> kinds)
        {
            int total = kinds.Sum(k => Math.Max(0, k.Value));
            if (total <= 0) return;
            float at = x;
            foreach (var k in kinds.Where(k => k.Value > 0))
            {
                float w = width * k.Value / total;
                if (w >= 2f) Ui.Box(parent, "Part", ColorOf(k.Key)).rectTransform.Place(at, y, Mathf.Max(0f, w - 2f), 12f);
                at += w;
            }
        }

        // ---- One payment ----

        public static GigRecord Gig(LedgerEntry e) => e.GigId == null ? null : State.Gigs.FirstOrDefault(g => g.Id == e.GigId);
        public static Booking Booking(LedgerEntry e) => e.BookingId == null ? null : State.Bookings.FirstOrDefault(b => b.Id == e.BookingId);
        public static Release Release(LedgerEntry e) => e.ReleaseId == null ? null : CareerAlbums.Release(e.ReleaseId.Value);
        public static Recording Recording(LedgerEntry e) => e.RecordingId == null ? null : CareerRecords.Recording(e.RecordingId.Value);

        /// <summary>What the payment was for: "Lilacs", "The Harrison". Null when it wasn't for one thing.</summary>
        public static string For(LedgerEntry e)
        {
            if (Recording(e) is Recording r) return CareerRecords.Song(r).Title;
            if (Release(e) is Release rel) return Title(rel);
            if (Booking(e) is Booking b) return CareerText.WhereName(b);
            return Gig(e) is GigRecord gig ? CareerApp.World.City.Venue(gig.VenueId)?.Name : null;
        }

        /// <summary>A single is called what its first side is called.</summary>
        public static string Title(Release rel) =>
            !string.IsNullOrEmpty(rel.Title) ? rel.Title : CareerRecords.Recording(rel.ASide) is Recording side ? CareerRecords.Song(side).Title : "The single";

        /// <summary>What it was: "Gig costs", "Streaming".</summary>
        public static string What(LedgerEntry e) =>
            e.Kind == LedgerKinds.GigFee ? "Gig" : e.Kind == LedgerKinds.Cancellation ? "Cancelled gig" : e.Kind == LedgerKinds.Event ? "One-off"
            : (e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales) && e.ReleaseId == null ? Kind(e.Kind) + ", older records" : Kind(e.Kind);
    }
}
