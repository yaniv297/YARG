using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;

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
            var nights = new CareerStack(left, CareerTheme.PanelPadding, 36f, 1000f - 2f * CareerTheme.PanelPadding);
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
            facts.Eyebrow("The tour", CareerTheme.Pink);
            facts.Fact("Nights", CareerText.Number(sum.Nights.Count) + (sum.SoldOut > 0 ? ", " + CareerText.Number(sum.SoldOut) + " sold out" : ""));
            facts.Fact("People", CareerText.Crowd(sum.Crowd, sum.Capacity));
            facts.Fact("New fans", CareerText.Number(sum.Fans));
            facts.Fact("Money", CareerText.Profit(sum.Money));
            if (sum.Expected is int expected) facts.Fact("Expected", CareerText.Profit(expected));
            if (sum.Surprise != null)
                facts.Space(10f).Eyebrow("The surprise", CareerTheme.Green).Title(sum.Surprise.City.Name)
                    .Small(CareerText.Number(sum.Surprise.Gig.Attendance) + " came, " + CareerText.Number(sum.Surprise.Forecast ?? 0) + " were expected.");
            if (sum.Standout != null && CareerApp.State.Repertoire.TryGetValue(sum.Standout, out var song))
                facts.Space(10f).Eyebrow("Went down best", CareerTheme.Green).Title(song.Song.Title);
            var firsts = sum.FirstCountries.Select(c => "your first gigs in " + BandCareer.Sim.World.CountryName(c)).ToList();
            if (sum.FirstCities.Count > 0)
                firsts.Add("first nights in " + Join(sum.FirstCities.Where(c => sum.FirstCountries.All(x => x != (c.Country ?? "GB"))).Select(c => c.Name).ToList()));
            firsts = firsts.Where(x => !x.EndsWith(" in ")).ToList();
            if (firsts.Count > 0) facts.Space(10f).Eyebrow("Firsts", CareerTheme.Cyan).Body(Capital(Join(firsts)) + ".");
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
