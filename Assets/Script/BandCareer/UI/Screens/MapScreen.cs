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
        private sealed class Area
        {
            public string Name;
            public double West, East, South, North;
            public Func<CityDef, bool> Has;
        }

        private static readonly Area[] Areas =
        {
            new Area { Name = "Britain and Ireland", West = -10.8, East = 2.2, South = 49.8, North = 58.9, Has = c => (c.Country ?? "GB") == "GB" || c.Country == "IE" },
            new Area { Name = "Europe", West = -10.5, East = 30, South = 36, North = 64.5, Has = c => c.Country != "US" && c.Country != "IL" },
            new Area { Name = "America", West = -125, East = -68, South = 24.5, North = 49.5, Has = c => c.Country == "US" },
        };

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
            // Plain lat and lon, the longitude squeezed by the middle latitude so places keep their shape.
            double squeeze = Math.Cos((area.South + area.North) / 2 * Math.PI / 180);
            double w = (area.East - area.West) * squeeze, h = area.North - area.South;
            float scale = (float) Math.Min((mapW - 2 * pad) / w, (mapH - 2 * pad) / h);
            float offX = (float) (mapW - w * scale) / 2f, offY = (float) (mapH - h * scale) / 2f;
            CareerLand.Draw(panel, area.Name, mapW, mapH, (lon, lat) => new Vector2(offX + (float) ((lon - area.West) * squeeze * scale), offY + (float) ((area.North - lat) * scale)));

            // Small dots first, so the big ones sit on top.
            foreach (var (city, fans) in cities.OrderBy(x => x.fans))
            {
                float x = offX + (float) ((city.Lon - area.West) * squeeze * scale);
                float y = offY + (float) ((area.North - city.Lat) * scale);
                double share = Math.Sqrt(fans / most);
                bool any = fans >= 1;
                float size = any ? 14f + 46f * (float) share : 8f;
                var color = !any ? CareerTheme.PanelEdge : city == world.City ? CareerTheme.Cyan : Color.Lerp(CareerTheme.Muted, CareerTheme.Pink, (float) Math.Max(0.35, share));
                var dot = Ui.Box(panel, city.Id, color, size / 2f);
                dot.rectTransform.Place(x - size / 2f, y - size / 2f, size, size);
                if (!any && area.Name == "Europe") continue;
                Ui.Text(panel, city.Id + "-name", city.Name + (any ? "  " + CareerText.Number((int) fans) : ""), CareerTheme.Small,
                    any ? CareerTheme.Title : CareerTheme.Muted).rectTransform.Place(x + size / 2f + 4f, y - 14f, 260f, 28f);
            }

            var side = Ui.Panel(body, "List");
            float sideW = CareerTheme.Width - 2f * CareerTheme.Margin - mapW - 40f;
            side.Place(mapW + 40f, 0f, sideW, mapH);
            var stack = new CareerStack(side, CareerTheme.PanelPadding, 36f, sideW - 2f * CareerTheme.PanelPadding);
            double total = cities.Sum(x => x.fans);
            stack.Eyebrow(Areas[_area].Name, CareerTheme.Pink).Title(total >= 1 ? CareerText.Number((int) total) + " fans" : "No fans here yet");
            foreach (var (city, fans) in cities.Where(x => x.fans >= 1).OrderByDescending(x => x.fans).Take(12))
                stack.Fact(city.Name, CareerText.Number((int) fans), city == world.City ? CareerTheme.Cyan : CareerTheme.Pink);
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
