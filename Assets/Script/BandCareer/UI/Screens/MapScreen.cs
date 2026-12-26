using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Where your audience lives (S5, 2026-12-21): the band's fans city by city on a map of Britain and Ireland, Europe or
    /// America. Each city is a dot; the more fans there, the bigger and brighter it is. Left and Right change the map.
    /// </summary>
    public sealed class MapScreen : CareerScreen
    {
        private static CareerMap.Area[] Areas => CareerMap.Areas;

        private static int _area;

        public override CareerTab Tab => CareerTab.World;
        public override string Title => "Where your fans are";
        public override string Eyebrow => "Live · " + Areas[_area].Name;

        // T171: fans met there and fans its records won there.
        public static double Fans(CityDef c) => c.Id == CareerApp.World.City.Id
            ? CareerApp.State.Fans.Values.Sum(f => f?.Total ?? 0)
            : CareerApp.Career.FansKnownIn(CareerApp.State, c);

        private const float MapWidth = 1180f, Gap = 40f, RowHeight = 54f;

        protected override void Build(RectTransform body)
        {
            var area = Areas[_area];
            var world = CareerApp.World;
            var cities = world.AllCities.Where(area.Has).Select(c => (city: c, fans: Fans(c))).ToList();
            double most = Math.Max(1, cities.Select(x => x.fans).DefaultIfEmpty(0).Max());
            float full = body.rect.height > 0f ? body.rect.height : 760f;
            var (tour, stops, when) = ShownTour();
            var toured = new HashSet<CityDef>(stops.Select(x => x.City));

            var panel = Ui.Panel(body, "Map");
            panel.Place(0f, 0f, MapWidth, full);
            var project = CareerMap.Draw(panel, area, MapWidth, full, 44f);

            // Where the fans are, as heat: the more there, the wider and warmer.
            foreach (var (city, fans) in cities.Where(x => x.fans >= 1).OrderBy(x => x.fans))
            {
                float share = (float) Math.Sqrt(fans / most);
                var heat = CareerTheme.FansColor;
                heat.a = 0.22f + 0.5f * share;
                CareerMap.Heat(panel, CareerMap.At(project, city), 46f + 240f * share, heat);
            }

            // The tour: home, then each date in order along the road.
            var road = CareerTheme.LiveColor;
            if (when == "The last tour") road.a = 0.6f;
            var onMap = stops.Where(x => area.Has(x.City)).ToList();
            if (onMap.Count > 0)
            {
                Vector2? last = area.Has(world.City) ? CareerMap.At(project, world.City) : (Vector2?) null;
                foreach (var stop in onMap)
                {
                    var at = CareerMap.At(project, stop.City);
                    if (last != null) CareerMap.Line(panel, last.Value, at, road, 4f);
                    last = at;
                }
            }

            var labels = new List<(Vector2 at, float offset, CityDef city)>();
            var named = new HashSet<CityDef>(cities.Where(x => x.fans >= 1).OrderByDescending(x => x.fans).Take(8).Select(x => x.city));
            foreach (var (city, fans) in cities.OrderBy(x => x.fans))
            {
                var at = CareerMap.At(project, city);
                bool any = fans >= 1;
                float size = city == world.City ? 18f : any ? 9f + 7f * (float) Math.Sqrt(fans / most) : 6f;
                CareerMap.Dot(panel, at, size, city == world.City ? CareerTheme.Bright : any ? CareerTheme.Title : CareerTheme.PanelEdge);
                if (named.Contains(city) && !toured.Contains(city)) labels.Add((at, size / 2f + 6f, city));
            }

            for (int i = 0; i < onMap.Count; i++)
                CareerMap.Stop(panel, CareerMap.At(project, onMap[i].City), stops.IndexOf(onMap[i]) + 1, road, 30f);

            // Names: the tour's first, then the biggest places, each kept clear of the others.
            var taken = new List<Rect>(onMap.Select(x => { var at = CareerMap.At(project, x.City); return new Rect(at.x - 15f, at.y - 15f, 30f, 30f); }));
            if (area.Has(world.City))
            {
                var home = CareerMap.At(project, world.City);
                taken.Add(new Rect(home.x - 12f, home.y - 12f, 24f, 24f));
            }

            foreach (var stop in onMap.GroupBy(x => x.City).Select(g => g.First()))
                CareerMap.Label(panel, CareerMap.At(project, stop.City), 21f, stop.City.Name, CareerTheme.Title, MapWidth, false, taken);
            foreach (var (at, offset, city) in Enumerable.Reverse(labels))
                CareerMap.Label(panel, at, offset, city.Name, city == world.City ? CareerTheme.Cyan : CareerTheme.Title, MapWidth, false, taken);

            // The van, where the band is: on the road on the latest date played, or at home before it sets off.
            if (tour != null && when != "The last tour")
            {
                var here = stops.LastOrDefault(x => x.Date <= CareerApp.State.Today).City ?? world.City;
                if (area.Has(here))
                {
                    var at = CareerMap.At(project, here);
                    CareerIcons.Draw(panel, Glyph.Tour, at.x - 46f, at.y + 4f, 40f, CareerTheme.LiveColor);
                }
            }

            float pad = CareerTheme.PanelPadding;
            if (onMap.Count > 0)
            {
                int nights = stops.Count, days = tour.Last.Day - tour.First.Day + 1;
                Ui.Text(panel, "Tour", when + " · " + tour.Name + " · " + CareerApp.Count(nights, "night") + " · " + CareerApp.Count(days, "day"), CareerTheme.EyebrowStyle, CareerTheme.LiveColor)
                    .rectTransform.Place(pad, 26f, MapWidth - 2f * pad, 30f);
            }

            Legend(panel, pad, full - 54f, area.Has(world.City), onMap.Count > 0, road);
            BuildSide(body, cities, most, full, toured);
        }

        /// <summary>What the marks mean, small, at the foot of the map.</summary>
        private static void Legend(RectTransform panel, float x, float y, bool home, bool tour, Color road)
        {
            var heat = CareerTheme.FansColor;
            heat.a = 0.8f;
            CareerMap.Heat(panel, new Vector2(x + 16f, y + 16f), 40f, heat);
            CareerMap.Dot(panel, new Vector2(x + 16f, y + 16f), 10f, CareerTheme.Title);
            var fans = Ui.Text(panel, "Key", "Fans", CareerTheme.Small, CareerTheme.Muted);
            float w = Ui.WidthOf(fans) + 4f;
            fans.rectTransform.Place(x + 42f, y + 1f, w, 30f);
            x += 42f + w + 36f;
            if (home)
            {
                CareerMap.Dot(panel, new Vector2(x + 10f, y + 16f), 18f, CareerTheme.Bright);
                var key = Ui.Text(panel, "Key", "Home", CareerTheme.Small, CareerTheme.Muted);
                w = Ui.WidthOf(key) + 4f;
                key.rectTransform.Place(x + 30f, y + 1f, w, 30f);
                x += 30f + w + 36f;
            }

            if (!tour) return;
            CareerMap.Stop(panel, new Vector2(x + 12f, y + 16f), 1, road, 24f);
            Ui.Text(panel, "Key", "The tour", CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(x + 32f, y + 1f, 200f, 30f);
        }

        /// <summary>The area's fans in one big number, then its places, most first, each with a bar against the biggest.</summary>
        private void BuildSide(RectTransform body, List<(CityDef city, double fans)> cities, double most, float full, HashSet<CityDef> toured)
        {
            var world = CareerApp.World;
            float x = MapWidth + Gap, width = CareerTheme.Width - 2f * CareerTheme.Margin - x, pad = CareerTheme.PanelPadding, inner = width - 2f * pad;
            var side = Ui.Panel(body, "List");
            side.Place(x, 0f, width, full);
            double total = cities.Sum(c => c.fans);
            var places = cities.Where(c => c.fans >= 1).OrderByDescending(c => c.fans).ToList();
            Ui.Text(side, "Area", Areas[_area].Name, CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(pad, 30f, inner, 30f);
            var big = Ui.Text(side, "Total", total >= 1 ? CareerText.Number((int) total) + " fans" : "No fans here yet", new TextStyle("Barlow-Bold", total >= 1 ? 76f : 52f), CareerTheme.Bright);
            big.rectTransform.Place(pad, 54f, inner, 104f);
            if (total < 1)
            {
                Ui.Text(side, "Empty", "Play here, or get your records heard here, and the map fills in.", CareerTheme.Body, CareerTheme.Muted, TMPro.TextAlignmentOptions.TopLeft, true)
                    .rectTransform.Place(pad, 170f, inner, 120f);
                return;
            }

            Ui.Text(side, "Spread", "In " + CareerApp.Count(places.Count, "place") + (places.Count > 1 ? " · most in " + places[0].city.Name : ""), CareerTheme.Small, CareerTheme.Muted)
                .rectTransform.Place(pad, 156f, inner, 30f);

            var elsewhere = world.AllCities.Where(c => !Areas.Any(a => a.Has(c)) || c.Country == "IL").Where(c => Fans(c) >= 1).ToList();
            string afield = _area == 1 && elsewhere.Count > 0 ? "Further afield: " + string.Join(", ", elsewhere.Select(c => c.Name + " " + CareerText.Number((int) Fans(c)))) : null;
            float top = 214f, bottom = full - pad - (afield != null ? 40f : 0f);
            int rows = Math.Max(0, (int) ((bottom - top) / RowHeight));
            float barX = pad + inner * 0.42f, barW = inner * 0.36f;
            for (int i = 0; i < Math.Min(rows, places.Count); i++)
            {
                var (city, fans) = places[i];
                float y = top + i * RowHeight;
                bool home = city == world.City;
                var name = Ui.Text(side, "Name", city.Name, new TextStyle("Barlow-Medium", 30f), home ? CareerTheme.Cyan : CareerTheme.Title);
                while (Ui.WidthOf(name) > inner * 0.4f && name.fontSize > 22f) name.fontSize -= 1f;
                name.rectTransform.Place(pad, y, inner * 0.41f, 40f);
                Ui.Box(side, "Track", new Color(1f, 1f, 1f, 0.1f), 5f).rectTransform.Place(barX, y + 15f, barW, 10f);
                Ui.Box(side, "Bar", CareerTheme.FansColor, 5f).rectTransform.Place(barX, y + 15f, Mathf.Max(10f, barW * (float) (fans / most)), 10f);
                if (toured.Contains(city)) CareerIcons.Draw(side, Glyph.Tour, barX + barW + 14f, y + 5f, 30f, CareerTheme.LiveColor);
                Ui.Text(side, "Fans", CareerText.Number((int) fans), new TextStyle("Barlow-SemiBold", 30f), CareerTheme.Title, TMPro.TextAlignmentOptions.TopRight)
                    .rectTransform.Place(pad + inner - 110f, y, 110f, 40f);
            }

            if (afield != null)
                Ui.Text(side, "Afield", afield, CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(pad, full - pad - 34f, inner, 32f);
        }

        /// <summary>
        /// The tour to show on the map: the one the band is on, else the next one booked, else the last one played.
        /// Its dates in order, and words for which it is.
        /// </summary>
        private static (Tour Tour, List<(CityDef City, GameDate Date)> Stops, string When) ShownTour()
        {
            var state = CareerApp.State;
            var world = CareerApp.World;
            List<(CityDef City, GameDate Date)> Dates(Tour t) => state.Bookings
                .Where(b => (b.TourId == t.Id || t.BookingIds.Contains(b.Id)) && b.Status != BookingStatus.Cancelled)
                .OrderBy(b => b.Date.Day).Select(b => (City: world.CityOf(world.City.Find(b.VenueId)), b.Date)).Where(x => x.City != null).ToList();
            var tours = state.Tours.Select(t => (tour: t, dates: Dates(t))).Where(x => x.dates.Count > 0).ToList();
            var today = state.Today;
            foreach (var (pick, when) in new[]
                     {
                         (tours.FirstOrDefault(x => x.tour.Covers(today)), "On tour now"),
                         (tours.Where(x => x.tour.First > today).OrderBy(x => x.tour.First.Day).FirstOrDefault(), "The next tour"),
                         (tours.OrderByDescending(x => x.tour.Last.Day).FirstOrDefault(), "The last tour"),
                     })
                if (pick.tour != null) return (pick.tour, pick.dates, when);
            return (null, new List<(CityDef, GameDate)>(), null);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Left, "MapArea", () => Step(-1));
            yield return new CareerButton(MenuAction.Right, "MapArea", () => Step(1));
        }

        private void Step(int d)
        {
            _area = (_area + d + Areas.Length) % Areas.Length;
            Redraw();
        }
    }
}
