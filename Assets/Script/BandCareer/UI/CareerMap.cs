using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// A map of Britain and Ireland, Europe or America with its coastline, and what goes on it: dots, routes and numbered stops.
    /// Shared by the fan map and the tour screens.
    /// </summary>
    public static class CareerMap
    {
        public sealed class Area
        {
            public string Name;
            public double West, East, South, North;
            public Func<CityDef, bool> Has;
        }

        public static readonly Area[] Areas =
        {
            new Area { Name = "Britain and Ireland", West = -10.8, East = 2.2, South = 49.8, North = 58.9, Has = c => (c.Country ?? "GB") == "GB" || c.Country == "IE" },
            new Area { Name = "Europe", West = -10.5, East = 30, South = 36, North = 64.5, Has = c => c.Country != "US" && c.Country != "IL" },
            new Area { Name = "America", West = -125, East = -68, South = 24.5, North = 49.5, Has = c => c.Country == "US" },
        };

        /// <summary>The smallest of the maps that has every one of these cities on it.</summary>
        public static Area For(IEnumerable<CityDef> cities)
        {
            var list = cities.Where(c => c != null).ToList();
            if (list.All(Areas[0].Has)) return Areas[0];
            if (list.Any(Areas[2].Has)) return Areas[2];
            return Areas[1];
        }

        /// <summary>
        /// The part of an area round these cities, with room at the edges and never closer in than a few degrees, so a short
        /// tour still shows where it is. The land is the area's.
        /// </summary>
        public static Area Around(Area area, IEnumerable<CityDef> cities, float boxWidth, float boxHeight)
        {
            var list = cities.Where(c => c != null && area.Has(c)).ToList();
            if (list.Count == 0) return area;
            double west = list.Min(c => c.Lon), east = list.Max(c => c.Lon), south = list.Min(c => c.Lat), north = list.Max(c => c.Lat);
            double midLat = (south + north) / 2, squeeze = Math.Cos(midLat * Math.PI / 180);
            double tall = Math.Max(north - south, 2.2) * 1.5, wide = Math.Max((east - west) * squeeze, 2.2) * 1.3;
            // The box's own shape, so nothing is squashed.
            double aspect = boxWidth / boxHeight;
            if (wide / tall < aspect) wide = tall * aspect;
            else tall = wide / aspect;
            double midLon = (west + east) / 2;
            return new Area
            {
                Name = area.Name, Has = area.Has,
                West = midLon - wide / squeeze / 2, East = midLon + wide / squeeze / 2, South = midLat - tall / 2, North = midLat + tall / 2,
            };
        }

        /// <summary>
        /// Draws the land of an area to fill a box and returns where a longitude and latitude fall in it, from the box's top
        /// left. Plain lat and lon, the longitude squeezed by the middle latitude so places keep their shape.
        /// </summary>
        public static Func<double, double, Vector2> Draw(RectTransform box, Area area, float width, float height, float pad)
        {
            double squeeze = Math.Cos((area.South + area.North) / 2 * Math.PI / 180);
            double w = (area.East - area.West) * squeeze, h = area.North - area.South;
            float scale = (float) Math.Min((width - 2 * pad) / w, (height - 2 * pad) / h);
            float offX = (float) (width - w * scale) / 2f, offY = (float) (height - h * scale) / 2f;
            Vector2 Project(double lon, double lat) => new Vector2(offX + (float) ((lon - area.West) * squeeze * scale), offY + (float) ((area.North - lat) * scale));
            CareerLand.Draw(box, area.Name, width, height, Project);
            return Project;
        }

        public static Vector2 At(Func<double, double, Vector2> project, CityDef city) => project(city.Lon, city.Lat);

        /// <summary>A straight line from one place to another.</summary>
        public static void Line(RectTransform parent, Vector2 from, Vector2 to, Color color, float width = 4f)
        {
            var delta = to - from;
            var line = Ui.Box(parent, "Line", color).rectTransform;
            line.anchorMin = line.anchorMax = new Vector2(0f, 1f);
            line.pivot = new Vector2(0f, 0.5f);
            line.anchoredPosition = new Vector2(from.x, -from.y);
            line.sizeDelta = new Vector2(delta.magnitude, width);
            line.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        /// <summary>A round marker with a number in it (a tour's stops, in order).</summary>
        public static void Stop(RectTransform parent, Vector2 at, int number, Color color, float size = 34f, bool picked = false)
        {
            if (picked) Ui.Box(parent, "Ring", CareerTheme.Bright, (size + 10f) / 2f).rectTransform.Place(at.x - size / 2f - 5f, at.y - size / 2f - 5f, size + 10f, size + 10f);
            var dot = Ui.Box(parent, "Stop", color, size / 2f);
            dot.rectTransform.Place(at.x - size / 2f, at.y - size / 2f, size, size);
            Ui.Text(dot.transform, "Number", number.ToString(System.Globalization.CultureInfo.InvariantCulture), new TextStyle("Barlow-Bold", size * 0.6f), CareerTheme.Background,
                TMPro.TextAlignmentOptions.Center).rectTransform.Fill();
        }

        /// <summary>A plain dot with a soft glow round it, the glow sized by how much is there (fans).</summary>
        public static void Dot(RectTransform parent, Vector2 at, float size, Color color, float glow = 0f)
        {
            if (glow > 0f)
            {
                var soft = color;
                soft.a = 0.18f;
                float g = size + glow;
                Ui.Box(parent, "Glow", soft, g / 2f).rectTransform.Place(at.x - g / 2f, at.y - g / 2f, g, g);
            }

            Ui.Box(parent, "Dot", color, size / 2f).rectTransform.Place(at.x - size / 2f, at.y - size / 2f, size, size);
        }

        private static Texture2D _heat;

        /// <summary>A soft round glow, brightest in the middle and gone at the edge: where people are, on the fan map.</summary>
        public static void Heat(RectTransform parent, Vector2 at, float size, Color color)
        {
            if (_heat == null)
            {
                const int n = 64;
                _heat = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "CareerHeat", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    float dx = (i + 0.5f) / n * 2f - 1f, dy = (j + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = 1f - Mathf.SmoothStep(0f, 1f, r);
                    _heat.SetPixel(i, j, new Color(1f, 1f, 1f, a * a));
                }

                _heat.Apply(false, true);
            }

            var glow = Ui.Rect(parent, "Heat").gameObject.AddComponent<UnityEngine.UI.RawImage>();
            glow.raycastTarget = false;
            glow.texture = _heat;
            glow.color = color;
            glow.rectTransform.Place(at.x - size / 2f, at.y - size / 2f, size, size);
        }

        /// <summary>
        /// A label beside a place, kept inside the box; preferLeft puts it on the left when there's room.
        /// With taken, it also keeps clear of the labels already there: it tries the other side, and is left off if neither is free.
        /// </summary>
        public static bool Label(RectTransform parent, Vector2 at, float offset, string text, Color color, float boxWidth, bool preferLeft = false, List<Rect> taken = null)
        {
            const float width = 260f;
            var label = Ui.Text(parent, "Label", text, CareerTheme.Small, color);
            float used = Mathf.Min(width, Ui.WidthOf(label) + 4f);
            var leftRect = new Rect(at.x - offset - used, at.y - 13f, used, 26f);
            var rightRect = new Rect(at.x + offset, at.y - 13f, used, 26f);
            bool Free(Rect r) => r.xMin > 8f && r.xMax <= boxWidth - 8f && (taken == null || !taken.Any(t => t.Overlaps(r)));
            bool? left = preferLeft ? Free(leftRect) ? true : Free(rightRect) ? false : (bool?) null
                                    : Free(rightRect) ? false : Free(leftRect) ? true : (bool?) null;
            if (left == null)
            {
                if (taken != null)
                {
                    UnityEngine.Object.Destroy(label.gameObject);
                    return false;
                }

                left = rightRect.xMax > boxWidth - 8f;
            }

            label.alignment = left.Value ? TMPro.TextAlignmentOptions.TopRight : TMPro.TextAlignmentOptions.TopLeft;
            label.rectTransform.Place(left.Value ? at.x - offset - width : at.x + offset, at.y - 15f, width, 30f);
            taken?.Add(left.Value ? leftRect : rightRect);
            return true;
        }
    }
}
