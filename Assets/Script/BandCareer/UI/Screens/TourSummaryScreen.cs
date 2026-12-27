using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>How a tour went: every night, then what stood out. Facts to judge it by, never a verdict.</summary>
    public sealed class TourSummaryScreen : CareerScreen
    {
        private readonly int _tourId;

        public TourSummaryScreen(int tourId) => _tourId = tourId;

        private Tour TheTour => CareerApp.State.Tours.FirstOrDefault(t => t.Id == _tourId);
        public override string Title => TheTour?.Name ?? "The tour";
        public override string Eyebrow => TheTour is Tour t ? "On the road · " + CareerApp.ShortDate(t.First) + " to " + CareerApp.LongDate(t.Last) : CareerApp.State.BandName;

        protected override void Build(RectTransform body)
        {
            if (TheTour == null) return;
            var sum = CareerApp.Career.TourSummary(CareerApp.State, _tourId);
            var world = CareerApp.World;

            var left = Ui.Panel(body, "Nights");
            left.Place(0f, 0f, 1000f, 760f);
            // The nights on the left of the panel, the route on its map on the right.
            const float mapX = 560f, mapW = 1000f - mapX - 24f;
            var nights = new CareerStack(left, CareerTheme.PanelPadding, 36f, mapX - 2f * CareerTheme.PanelPadding);
            DrawRoute(left, sum, mapX, 24f, mapW, 760f - 48f);
            nights.Eyebrow("Night by night", CareerTheme.Pink);
            foreach (var n in sum.Nights)
            {
                string crowd = CareerText.Crowd(n.Gig.Attendance, n.Gig.Capacity) + (n.Gig.SoldOut ? ", sold out" : "");
                if (n.Forecast is int f) crowd += " (" + CareerText.Number(f) + " expected)";
                nights.Fact(CareerApp.ShortDate(n.Gig.Date), (n.City?.Name ?? "") + ", " + n.Venue.Name, n == sum.Surprise ? CareerTheme.Green : CareerTheme.Cyan);
                nights.Small(crowd + " · " + CareerText.Profit(n.Money) + (n.Gig.NewFans > 0 ? " · " + CareerText.Number(n.Gig.NewFans) + " new fans" : ""));
            }

            if (sum.Cancelled > 0) nights.Space(6f).Small(sum.Cancelled == 1 ? "One date was cancelled." : CareerText.Number(sum.Cancelled) + " dates were cancelled.");

            var right = Ui.Panel(body, "Facts");
            right.Place(1040f, 0f, CareerTheme.Width - 2f * CareerTheme.Margin - 1040f, 760f);
            var facts = new CareerStack(right, CareerTheme.PanelPadding, 36f, CareerTheme.Width - 2f * CareerTheme.Margin - 1040f - 2f * CareerTheme.PanelPadding);
            facts.Eyebrow("The tour", CareerTheme.Pink).Space(6f);
            string came = CareerText.Crowd(sum.Crowd, sum.Capacity);
            facts.Figures(
                (Glyph.Gig, CareerText.Number(sum.Nights.Count), sum.SoldOut > 0 ? "Nights, " + CareerText.Number(sum.SoldOut) + " sold out" : "Nights", CareerTheme.Bright),
                (Glyph.Fans, came.StartsWith("about ") ? came.Substring(6) : CareerText.Number(sum.Crowd), "Came, of " + CareerText.Number(sum.Capacity), CareerTheme.Bright));
            facts.Figures(
                (Glyph.NewFans, sum.Fans > 0 ? "+" + CareerText.Number(sum.Fans) : "None", "New fans", CareerTheme.FansColor),
                (Glyph.Money, CareerText.Signed(sum.Money), sum.Expected is int expected ? "Expected " + CareerText.Signed(expected) : "Money", sum.Money < 0 ? CareerTheme.Amber : CareerTheme.Green));
            if (sum.Surprise != null)
                facts.Space(6f).Eyebrow("The surprise", CareerTheme.Gold).Facts((Glyph.Star, sum.Surprise.City.Name + ": " + CareerText.Number(sum.Surprise.Gig.Attendance) + " came, "
                    + CareerText.Number(sum.Surprise.Forecast ?? 0) + " were expected"));
            if (sum.Standout != null && CareerApp.State.Repertoire.TryGetValue(sum.Standout, out var song))
                facts.Space(6f).Eyebrow("Went down best", CareerTheme.Green).Facts((Glyph.Song, song.Song.Title));
            var firsts = sum.FirstCountries.Select(c => "your first gigs in " + BandCareer.Sim.World.CountryName(c)).ToList();
            if (sum.FirstCities.Count > 0)
                firsts.Add("first nights in " + Join(sum.FirstCities.Where(c => sum.FirstCountries.All(x => x != (c.Country ?? "GB"))).Select(c => c.Name).ToList()));
            firsts = firsts.Where(x => !x.EndsWith(" in ")).ToList();
            if (firsts.Count > 0) facts.Space(6f).Eyebrow("Firsts", CareerTheme.Gold).Pills(firsts.Select(f => (Capital(f), CareerTheme.Gold, true)));
        }

        /// <summary>
        /// The tour's road on its map: each night a ring that's as full as the room was, numbered in order, the surprise starred
        /// in gold.
        /// </summary>
        private static void DrawRoute(RectTransform panel, BandCareer.Sim.TourSummary sum, float x, float y, float width, float height)
        {
            var cities = sum.Nights.Select(n => n.City).Where(c => c != null).ToList();
            if (cities.Count == 0) return;
            var area = CareerMap.Around(CareerMap.For(cities), cities.Append(CareerApp.World.City), width, height);
            var box = Ui.Rect(panel, "Map");
            box.Place(x, y, width, height);
            Ui.Box(box, "Sea", new Color(0f, 0f, 0f, 0.18f), 10f).rectTransform.Fill();
            var project = CareerMap.Draw(box, area, width, height, 24f);
            var home = CareerApp.World.City;
            Vector2? last = area.Has(home) ? CareerMap.At(project, home) : (Vector2?) null;
            foreach (var c in cities)
            {
                if (!area.Has(c)) continue;
                var at = CareerMap.At(project, c);
                if (last != null) CareerMap.Line(box, last.Value, at, CareerTheme.LiveColor, 4f);
                last = at;
            }

            if (area.Has(home)) CareerMap.Dot(box, CareerMap.At(project, home), 14f, CareerTheme.Cyan, 16f);
            for (int i = 0; i < sum.Nights.Count; i++)
            {
                var n = sum.Nights[i];
                if (n.City == null || !area.Has(n.City)) continue;
                var at = CareerMap.At(project, n.City);
                // How full: the ring's fill rises with the crowd.
                const float size = 34f;
                float full = n.Gig.Capacity <= 0 ? 0f : Mathf.Clamp01(n.Gig.Attendance / (float) n.Gig.Capacity);
                var back = Ui.Box(box, "Night", CareerTheme.Background, size / 2f);
                back.rectTransform.Place(at.x - size / 2f, at.y - size / 2f, size, size);
                var fill = Ui.Box(back.transform, "Full", n.Gig.SoldOut ? CareerTheme.Pink : CareerTheme.LiveColor, size / 2f);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Vertical;
                fill.fillOrigin = (int) Image.OriginVertical.Bottom;
                fill.fillAmount = Mathf.Max(0.08f, full);
                fill.rectTransform.Fill();
                Ui.Outline(back.transform, "Edge", n.Gig.SoldOut ? CareerTheme.Pink : CareerTheme.LiveColor, size / 2f, 2).rectTransform.Fill();
                Ui.Text(back.transform, "Number", (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), new TextStyle("Barlow-Bold", 20f), CareerTheme.Bright,
                    TMPro.TextAlignmentOptions.Center).rectTransform.Fill();
                if (n == sum.Surprise) CareerIcons.Draw(box, Glyph.Star, at.x + size / 2f - 6f, at.y - size / 2f - 20f, 30f, CareerTheme.Gold);
            }
        }

        private static string Join(List<string> parts) =>
            parts.Count == 0 ? "" : parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        public override IEnumerable<CareerButton> Buttons()
        {
            yield break;
        }
    }
}
