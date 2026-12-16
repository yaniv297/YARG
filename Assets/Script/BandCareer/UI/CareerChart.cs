using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>A recording's weekly listens as bars, with strips for radio, promotion and gigs under them, and numbers on what happened.</summary>
    public static class CareerChart
    {
        private const int WholeLifeBars = 104;
        private const float Strip = 10f, StripStep = 22f, Marker = 32f, Axis = 118f, Names = 100f;

        private static readonly Color Bars = CareerTheme.Pink;
        private static readonly Color Radio = new Color(0.22f, 0.52f, 0.98f), Promotion = new Color(1f, 0.52f, 0.07f), Live = new Color(0.09f, 0.89f, 0.54f);

        /// <summary>The bars alone, for a panel. They sit at the right, with the latest week last.</summary>
        public static void Small(RectTransform parent, Recording r, float x, float y, float width, float height, int weeks)
        {
            var shown = r.WeeklyListens.Skip(Math.Max(0, r.WeeklyListens.Count - weeks)).Select(n => (double) n).ToList();
            double top = Math.Max(1, shown.DefaultIfEmpty(0).Max());
            float slot = width / weeks;
            Ui.Box(parent, "Base", CareerTheme.PanelEdge).rectTransform.Place(x, y + height, width, 2f);
            for (int i = 0; i < shown.Count; i++)
            {
                float h = BarHeight(shown[i], top, height);
                Ui.Box(parent, "Bar", i == shown.Count - 1 ? CareerTheme.Cyan : Bars, 2f).rectTransform
                    .Place(x + slot * (weeks - shown.Count + i) + slot * 0.08f, y + height - h, slot * 0.84f, h);
            }
        }

        /// <summary>The whole chart.</summary>
        /// <param name="weeks">How many of the last weeks to show, or 0 for its whole life.</param>
        /// <param name="marks">Week and number of each thing pointed out on the bars.</param>
        public static void Full(RectTransform parent, Recording r, float width, float height, int weeks, IReadOnlyList<(int week, int number)> marks)
        {
            const float top = 44f;
            var strips = Strips(r);
            float foot = strips.Count * StripStep + 46f, barsHeight = height - top - foot, floor = top + barsHeight;
            int total = r.WeeklyListens.Count;
            int from = weeks == 0 ? 0 : Math.Max(0, total - weeks);
            int count = total - from;
            int bucket = Math.Max(1, (int) Math.Ceiling(count / (double) WholeLifeBars));
            var values = new List<double>();
            for (int i = from; i < total; i += bucket) values.Add(r.WeeklyListens.Skip(i).Take(bucket).Average());
            double highest = Math.Max(1, values.DefaultIfEmpty(0).Max());
            float left = Axis, inner = width - Axis - Names;
            float slot = inner / Math.Max(26, values.Count);
            float X(int week) => left + (week - 1 - from) / bucket * slot;

            Label(parent, CareerText.Number((int) Math.Round(highest)), 0f, top - 16f, Axis - 16f, TextAlignmentOptions.Right);
            Label(parent, CareerText.Number((int) Math.Round(highest / 2)), 0f, top + barsHeight / 2f - 16f, Axis - 16f, TextAlignmentOptions.Right);
            Label(parent, "0", 0f, floor - 24f, Axis - 16f, TextAlignmentOptions.Right);
            Ui.Box(parent, "Half", CareerTheme.PanelEdge).rectTransform.Place(left, top + barsHeight / 2f, inner, 1f);
            Ui.Box(parent, "Base", CareerTheme.PanelEdge).rectTransform.Place(left, floor, inner, 2f);

            int peak = values.IndexOf(values.DefaultIfEmpty(0).Max());
            for (int i = 0; i < values.Count; i++)
            {
                float h = BarHeight(values[i], highest, barsHeight);
                var color = i == values.Count - 1 ? CareerTheme.Cyan : i == peak ? Bars : new Color(Bars.r, Bars.g, Bars.b, 0.72f);
                Ui.Box(parent, "Bar", color, slot > 8f ? 2f : 0f).rectTransform.Place(left + slot * i + slot * 0.08f, floor - h, slot * 0.84f, h);
            }

            // What was going on each week, under the bars.
            float y = floor + 10f;
            foreach (var (name, on, color) in strips)
            {
                foreach (int bar in on.Where(w => w > from && w <= total).Select(w => (w - 1 - from) / bucket).Distinct())
                    Ui.Box(parent, "Strip", color).rectTransform.Place(left + slot * bar + slot * 0.08f, y, slot * 0.84f, Strip);
                Ui.Text(parent, "StripName", name, new TextStyle("Barlow-Medium", 19f), color).rectTransform.Place(left + inner + 10f, y - 9f, Names, 28f);
                y += StripStep;
            }

            // Weeks along the bottom. The first one carries its date.
            y += 4f;
            Label(parent, "Week " + (from + 1) + " (" + CareerRecords.MondayOf(r, from + 1).Calendar.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture) + ")",
                left, y, 260f, TextAlignmentOptions.Left);
            float nowAt = values.Count == 0 ? left : left + slot * (values.Count - 1);
            int step = 13 * bucket;
            for (int week = from + step; week <= total - bucket; week += step)
                if (X(week) > left + 250f && X(week) < nowAt - 130f) Label(parent, "Week " + week, X(week), y, 140f, TextAlignmentOptions.Left);
            if (nowAt > left + 250f) Label(parent, "Now", nowAt + slot - 80f, y, 80f, TextAlignmentOptions.Right);

            var taken = new HashSet<(int, int)>();
            foreach (var (week, number) in marks.Where(m => m.week > from && m.week <= total))
            {
                int bar = (week - 1 - from) / bucket;
                int up = 0;
                while (!taken.Add((bar, up))) up++;
                float h = BarHeight(values[bar], highest, barsHeight);
                var dot = Ui.Box(parent, "Mark", CareerTheme.Amber, Marker / 2f).rectTransform;
                dot.Place(left + slot * (bar + 0.5f) - Marker / 2f, floor - h - 4f - (up + 1) * (Marker + 2f), Marker, Marker);
                Ui.Text(dot, "Number", number.ToString(), new TextStyle("Barlow-Bold", 20f), Color.black, TextAlignmentOptions.Center).rectTransform.Fill();
            }
        }

        /// <summary>The weeks it was on the radio, promoted and played live. Left out when there were none.</summary>
        private static List<(string name, HashSet<int> weeks, Color color)> Strips(Recording r)
        {
            var radio = new HashSet<int>();
            foreach (var air in CareerRecords.Airplay(r))
                for (int w = 0; w < air.Weeks; w++) radio.Add(CareerRecords.WeekOf(r, air.AddedOn) + w);
            var pushed = new HashSet<int>();
            foreach (var p in CareerRecords.Promotions(r).Where(p => p.Kind != PromotionKind.Radio && p.Kind != PromotionKind.RadioPitch))
                for (int w = 0; w < CareerRecords.WeeksOf(p.Kind); w++) pushed.Add(CareerRecords.WeekOf(r, p.Start) + w);
            var played = new HashSet<int>(CareerApp.State.Gigs.Where(g => g.Date >= r.ReleasedOn.Value && CareerRecords.WasPlayed(g, r.SongKey))
                .Select(g => CareerRecords.WeekOf(r, g.Date.AddDays(1)))); // a gig shows in the next Monday's figure
            return new List<(string, HashSet<int>, Color)> { ("radio", radio, Radio), ("promotion", pushed, Promotion), ("live", played, Live) }
                .Where(x => x.Item2.Count > 0).ToList();
        }

        private static float BarHeight(double value, double highest, float height) => value <= 0 ? 0f : Mathf.Max(2f, (float) (value / highest) * height);

        private static void Label(RectTransform parent, string text, float x, float y, float width, TextAlignmentOptions align) =>
            Ui.Text(parent, "Label", text, new TextStyle("Barlow-Medium", 20f), CareerTheme.Muted, align).rectTransform.Place(x, y, width, 30f);
    }
}
