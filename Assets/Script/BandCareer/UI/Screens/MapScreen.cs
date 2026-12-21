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
        private static double Fans(CityDef c) => c.Id == CareerApp.World.City.Id
            ? CareerApp.State.Fans.Values.Sum(f => f?.Total ?? 0)
            : CareerApp.Career.FansKnownIn(CareerApp.State, c);

        protected override void Build(RectTransform body)
        {
            var area = Areas[_area];
            var world = CareerApp.World;
            var cities = world.AllCities.Where(area.Has).Select(c => (city: c, fans: Fans(c))).ToList();
            double most = Math.Max(1, cities.Select(x => x.fans).DefaultIfEmpty(0).Max());

            const float mapW = 1180f, mapH = 760f, pad = 40f;
            var panel = Ui.Panel(body, "Map");
            panel.Place(0f, 0f, mapW, mapH);
            var project = CareerMap.Draw(panel, area, mapW, mapH, pad);

            // Small dots first, so the big ones sit on top; names on the places with the most fans.
            var named = new HashSet<CityDef>(cities.Where(x => x.fans >= 1).OrderByDescending(x => x.fans).Take(8).Select(x => x.city));
            var labels = new List<(Vector2 at, float size, CityDef city, double fans)>();
            foreach (var (city, fans) in cities.OrderBy(x => x.fans))
            {
                var at = CareerMap.At(project, city);
                double share = Math.Sqrt(fans / most);
                bool any = fans >= 1;
                float size = any ? 12f + 22f * (float) share : 8f;
                var color = !any ? CareerTheme.PanelEdge : city == world.City ? CareerTheme.Cyan : Color.Lerp(CareerTheme.Muted, CareerTheme.Pink, (float) Math.Max(0.35, share));
                CareerMap.Dot(panel, at, size, color, any ? 60f * (float) share : 0f);
                if (named.Contains(city)) labels.Add((at, size, city, fans));
            }

            // Biggest first, so when two names would overlap, the smaller place gives way.
            var taken = new List<Rect>();
            foreach (var (at, size, city, fans) in Enumerable.Reverse(labels))
                CareerMap.Label(panel, at, size / 2f + 6f, city.Name, city == world.City ? CareerTheme.Cyan : CareerTheme.Title, mapW, false, taken);

            var side = Ui.Panel(body, "List");
            float sideW = CareerTheme.Width - 2f * CareerTheme.Margin - mapW - 40f;
            side.Place(mapW + 40f, 0f, sideW, mapH);
            var stack = new CareerStack(side, CareerTheme.PanelPadding, 36f, sideW - 2f * CareerTheme.PanelPadding);
            double total = cities.Sum(x => x.fans);
            stack.Eyebrow(Areas[_area].Name, CareerTheme.Pink).Title(total >= 1 ? CareerText.Number((int) total) + " fans" : "No fans here yet");
            foreach (var (city, fans) in cities.Where(x => x.fans >= 1).OrderByDescending(x => x.fans).Take(10))
            {
                stack.Fact(city.Name, CareerText.Number((int) fans), city == world.City ? CareerTheme.Cyan : CareerTheme.Pink);
                // A bar under each against the biggest, so the spread shows.
                float w = (sideW - 2f * CareerTheme.PanelPadding) * (float) (fans / most);
                Ui.Box(side, "Share", city == world.City ? CareerTheme.Cyan : CareerTheme.Pink, 2f).rectTransform.Place(CareerTheme.PanelPadding, stack.Y - 8f, Mathf.Max(4f, w), 4f);
                stack.Space(6f);
            }
            if (total < 1) stack.Small("Play here, or get your records heard here, and the map fills in.");
            var elsewhere = world.AllCities.Where(c => !Areas.Any(a => a.Has(c)) || c.Country == "IL").Where(c => Fans(c) >= 1).ToList();
            if (_area == 1 && elsewhere.Count > 0)
                stack.Space(8f).Small("Further afield: " + string.Join(", ", elsewhere.Select(c => c.Name + " " + CareerText.Number((int) Fans(c)))) + ".");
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
