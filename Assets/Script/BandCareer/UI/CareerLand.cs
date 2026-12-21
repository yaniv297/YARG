using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The land under the fan map: StreamingAssets/BandCareer/land.json (Natural Earth, public domain, made by land.py),
    /// filled in as a faint shape with a brighter coast. Drawn once per map and kept while it's the one on show.
    /// </summary>
    public static class CareerLand
    {
        private sealed class File_
        {
            [JsonProperty("areas")] public Dictionary<string, List<float[]>> Areas = new Dictionary<string, List<float[]>>();
        }

        /// <summary>Pixels per canvas unit: a little over the screen's own, so the coast stays crisp.</summary>
        private const float Detail = 1.5f;
        private static readonly Color32 Sea = new Color32(0, 0, 0, 0), Land = new Color32(153, 217, 255, 24), Coast = new Color32(153, 217, 255, 92);

        private static File_ _file;
        private static string _key;
        private static Texture2D _texture;

        /// <summary>
        /// Fills a map with its land. <paramref name="project"/> turns longitude and latitude into a place on the map, from its
        /// top left, in canvas units. Nothing is drawn when there's no outline for the area.
        /// </summary>
        public static void Draw(RectTransform map, string area, float width, float height, Func<double, double, Vector2> project)
        {
            // Two corners say where the map is: the same area zoomed elsewhere is a new picture.
            var a = project(0, 50);
            var b = project(10, 40);
            var texture = Texture(area, width, height, project, a.x + "," + a.y + "," + b.x + "," + b.y);
            if (texture == null) return;
            var image = Ui.Rect(map, "Land").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = texture;
            image.rectTransform.Place(0f, 0f, width, height);
        }

        private static Texture2D Texture(string area, float width, float height, Func<double, double, Vector2> project, string frame)
        {
            string key = area + "|" + width + "x" + height + "|" + frame;
            if (key == _key && _texture != null) return _texture;
            try
            {
                if (_file == null)
                {
                    string path = Path.Combine(Application.streamingAssetsPath, "BandCareer", "land.json");
                    _file = File.Exists(path) ? JsonConvert.DeserializeObject<File_>(File.ReadAllText(path)) : null;
                    _file ??= new File_();
                }

                if (!_file.Areas.TryGetValue(area, out var rings) || rings.Count == 0) return null;
                int w = Mathf.CeilToInt(width * Detail), h = Mathf.CeilToInt(height * Detail);
                var land = Fill(rings, w, h, project);
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (!land[i]) continue;
                        bool coast = x == 0 || x == w - 1 || y == 0 || y == h - 1 || !land[i - 1] || !land[i + 1] || !land[i - w] || !land[i + w];
                        // The texture's first row is the bottom one.
                        pixels[(h - 1 - y) * w + x] = coast && x > 0 && y > 0 && x < w - 1 && y < h - 1 ? Coast : Land;
                    }
                }

                if (_texture != null) UnityEngine.Object.Destroy(_texture);
                _texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    name = "CareerLand", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
                };
                _texture.SetPixels32(pixels);
                _texture.Apply(false, true);
                _key = key;
                return _texture;
            }
            catch (Exception e)
            {
                YargLogger.LogWarning($"Band Career map outline failed: {e.Message}");
                return null;
            }
        }

        /// <summary>Which pixels are land, row by row from the top: every outline filled, even-odd, at the pixels' middles.</summary>
        private static bool[] Fill(List<float[]> rings, int w, int h, Func<double, double, Vector2> project)
        {
            var edges = new List<(float x0, float y0, float x1, float y1)>();
            foreach (var ring in rings)
            {
                int n = ring.Length / 2;
                Vector2 Point(int i) => project(ring[2 * i], ring[2 * i + 1]) * Detail;
                var last = Point(n - 1);
                for (int i = 0; i < n; i++)
                {
                    var p = Point(i);
                    if (!Mathf.Approximately(p.y, last.y)) edges.Add((last.x, last.y, p.x, p.y));
                    last = p;
                }
            }

            var land = new bool[w * h];
            var crossings = new List<float>();
            for (int y = 0; y < h; y++)
            {
                float cy = y + 0.5f;
                crossings.Clear();
                foreach (var (x0, y0, x1, y1) in edges)
                {
                    if ((y0 <= cy && cy < y1) || (y1 <= cy && cy < y0))
                        crossings.Add(x0 + (cy - y0) * (x1 - x0) / (y1 - y0));
                }

                crossings.Sort();
                for (int c = 0; c + 1 < crossings.Count; c += 2)
                {
                    int from = Mathf.Max(0, Mathf.CeilToInt(crossings[c] - 0.5f)), to = Mathf.Min(w - 1, Mathf.FloorToInt(crossings[c + 1] - 0.5f));
                    for (int x = from; x <= to; x++) land[y * w + x] = true;
                }
            }

            return land;
        }
    }
}
