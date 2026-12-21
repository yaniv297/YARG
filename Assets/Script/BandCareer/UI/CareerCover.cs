using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;
using YARG.Helpers;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Record covers: the band's own, never a song's real artwork. A cover is a short text in the save, either
    /// "design:style:colours:number" for one of the designs drawn here, "file:name" for a picture in the covers folder, or
    /// "photo:id" for one of the free pictures that come with the game (see CoverPictures).
    /// </summary>
    public static partial class CareerCover
    {
        private const string DesignPrefix = "design:", FilePrefix = "file:", PhotoPrefix = "photo:", ThumbPrefix = "thumb:";
        private const int Size = 384, Kept = 64, LargestFile = 30 * 1024 * 1024;

        public static readonly string[] Styles =
        {
            "Stripes", "Sunset", "Ridges", "Blocks", "Dots", "Rings", "Photocopy", "Windows", "Hills", "Just the words",
        };

        private sealed class Palette
        {
            public readonly string Name;
            public readonly Color Back, Main, Second, Words;

            public Palette(string name, int back, int main, int second, int words)
            {
                Name = name;
                Back = Rgb(back);
                Main = Rgb(main);
                Second = Rgb(second);
                Words = Rgb(words);
            }
        }

        private static readonly Palette[] Palettes =
        {
            new Palette("Midnight", 0x10182B, 0xE8DCC4, 0xC8553D, 0xFFFFFF), new Palette("Newsprint", 0xEDE6D6, 0x1C1B1A, 0xC22B26, 0x1C1B1A),
            new Palette("Seaside", 0x0E4C5A, 0xF2B632, 0xE9E3D0, 0xFFF8E7), new Palette("Rust", 0x2A1512, 0xD9622B, 0xF0B67F, 0xFFE9D2),
            new Palette("Bubblegum", 0xF5B5C8, 0x2B2D6E, 0xF7F3E8, 0x2B2D6E), new Palette("Moss", 0x1D2B1F, 0x8FA65A, 0xE6D9A8, 0xF4EFD8),
            new Palette("Lemon", 0xF4D93E, 0x171717, 0xFFFFFF, 0x171717), new Palette("Violet", 0x1E1035, 0x9A5BD6, 0xF06CA8, 0xFFFFFF),
            new Palette("Ice", 0xDCE9EF, 0x24577A, 0x8DB9CC, 0x153247), new Palette("Black and white", 0x0A0A0A, 0xF2F2F2, 0x8C8C8C, 0xFFFFFF),
        };

        private static readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private static readonly List<string> _used = new List<string>();

        /// <summary>The player's own pictures go in here.</summary>
        public static string Folder => Path.Combine(PathHelper.PersistentDataPath, "bandcareer", "covers");

        public static int Colours => Palettes.Length;

        // ---- The text in the save ----

        public static string Design(int style, int palette, int number) => DesignPrefix + style + ":" + palette + ":" + number;
        public static string File(string name) => FilePrefix + name;
        public static string Photo(string id) => PhotoPrefix + id;

        /// <summary>
        /// A cover for a record nobody has chosen one for. The same record always gets the same one, and records made one
        /// after the other never share a design or its colours.
        /// </summary>
        public static string Default(int id, CareerState of = null)
        {
            var seed = (of ?? CareerApp.State).Seed;
            unchecked
            {
                uint mixed = (uint) id * 2654435761u ^ (uint) seed;
                uint band = (uint) (seed % 9973), record = (uint) id;
                return Design((int) ((band + 4 * record) % (uint) (Styles.Length - 1)), (int) ((band / 9 + 3 * record) % (uint) Palettes.Length), (int) (mixed / 7919u % 1000u));
            }
        }

        public static bool IsFile(string artwork) => artwork != null && artwork.StartsWith(FilePrefix, StringComparison.Ordinal);
        public static bool IsPhoto(string artwork) => artwork != null && artwork.StartsWith(PhotoPrefix, StringComparison.Ordinal);

        /// <summary>The id of one of the game's free pictures, or null.</summary>
        public static string PhotoId(string artwork) => IsPhoto(artwork) ? Picture(artwork).Substring(PhotoPrefix.Length) : null;

        /// <summary>A square thumbnail of one of the game's free pictures, for browsing. Null if it isn't there.</summary>
        public static Texture2D Thumbnail(string id) => Texture(ThumbPrefix + id);

        /// <summary>The style, colours and number of a design.</summary>
        public static bool TryDesign(string artwork, out int style, out int palette, out int number)
        {
            style = palette = number = 0;
            if (artwork == null || !artwork.StartsWith(DesignPrefix, StringComparison.Ordinal)) return false;
            var parts = artwork.Substring(DesignPrefix.Length).Split(':');
            return parts.Length == 3 && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out style) && style < Styles.Length
                && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out palette) && palette < Palettes.Length
                && int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out number);
        }

        public static string NameOf(string artwork) =>
            IsFile(artwork) ? Path.GetFileNameWithoutExtension(Picture(artwork).Substring(FilePrefix.Length))
            : IsPhoto(artwork) ? (CoverPictures.Find(PhotoId(artwork)) is { } picture ? CoverPictures.CategoryName(picture) : "")
            : TryDesign(artwork, out int style, out int palette, out _) ? Styles[style] + ", " + Palettes[palette].Name.ToLowerInvariant() : "";

        public static string ColourName(int palette) => Palettes[palette].Name;

        /// <summary>The pictures in the covers folder, by name. The folder is made the first time anybody looks.</summary>
        public static List<string> OwnPictures()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                return Directory.EnumerateFiles(Folder).Where(f => IsPicture(f) && new FileInfo(f).Length <= LargestFile)
                    .Select(Path.GetFileName).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the covers folder couldn't be read");
                return new List<string>();
            }
        }

        private static bool IsPicture(string file)
        {
            string type = Path.GetExtension(file).ToLowerInvariant();
            return type == ".png" || type == ".jpg" || type == ".jpeg";
        }

        // ---- Drawing ----

        /// <summary>Draws a record's cover as a square. A design also carries the title and the name of the band it's of.</summary>
        public static RawImage Draw(RectTransform parent, float x, float y, float size, string artwork, int id, string title, CareerState of)
        {
            string band = of.BandName;
            string worded = artwork;
            artwork = Picture(artwork);
            var texture = IsFile(artwork) || IsPhoto(artwork) ? Texture(artwork) : null;
            if (texture == null && !TryDesign(artwork, out _, out _, out _)) artwork = Default(id, of);
            TryDesign(artwork, out int style, out int colours, out int number);
            bool design = texture == null;
            if (design) texture = Texture(artwork);

            var image = Ui.Rect(parent, "Cover").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = texture;
            image.rectTransform.Place(x, y, size, size);
            if (!design) DrawLabels(image.rectTransform, size, worded, title, band);
            if (!design || size < 60f) return image;

            // The words sit on a band of the cover's own back colour, so they can be read over any pattern.
            var palette = Palettes[colours];
            bool words = style == Styles.Length - 1;
            float pad = size * 0.06f, inner = size - 2f * pad;
            float height = size * (words ? 0.62f : 0.3f), top = words ? size * 0.12f : number % 2 == 0 ? 0f : size - height;
            if (!words) Ui.Box(image.transform, "Band", palette.Back).rectTransform.Place(0f, top, size, height);
            bool bandFirst = number % 3 == 0;
            float bandHeight = size * 0.075f, titleHeight = height - 2.2f * pad - bandHeight;
            var name = Ui.Text(image.transform, "BandName", band, new TextStyle("Barlow-SemiBold", size * 0.055f, 10f, true), words ? palette.Second : palette.Main);
            name.rectTransform.Place(pad, top + (bandFirst ? pad : height - pad - bandHeight), inner, bandHeight);
            var heading = Ui.Text(image.transform, "Title", title, new TextStyle("Barlow-Bold", size * 0.1f), palette.Words, TextAlignmentOptions.TopLeft, true);
            heading.enableAutoSizing = true;
            heading.fontSizeMin = size * 0.05f;
            heading.fontSizeMax = size * (words ? 0.2f : 0.13f);
            heading.lineSpacing = -18f;
            heading.rectTransform.Place(pad, top + pad * 0.7f + (bandFirst ? bandHeight + pad * 0.5f : 0f), inner, titleHeight);
            return image;
        }

        /// <summary>Just a cover's picture, without the words a design carries: for a thumbnail in a list.</summary>
        public static Texture2D Small(string artwork, int id, CareerState of)
        {
            artwork = Picture(artwork);
            var texture = IsFile(artwork) || IsPhoto(artwork) ? Texture(artwork) : null;
            if (texture != null) return texture;
            return Texture(TryDesign(artwork, out _, out _, out _) ? artwork : Default(id, of));
        }

        private static Texture2D Texture(string artwork)
        {
            if (_textures.TryGetValue(artwork, out var known) && known != null)
            {
                _used.Remove(artwork);
                _used.Add(artwork);
                return known;
            }

            Texture2D made = null;
            try
            {
                made = IsFile(artwork) ? Load(artwork.Substring(FilePrefix.Length))
                    : IsPhoto(artwork) ? LoadPhoto(PhotoId(artwork))
                    : artwork.StartsWith(ThumbPrefix, StringComparison.Ordinal) ? LoadThumbnail(artwork.Substring(ThumbPrefix.Length))
                    : Paint(artwork);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a cover couldn't be shown");
            }

            if (made == null) return null;
            made.name = "CareerCover";
            made.hideFlags = HideFlags.HideAndDontSave;
            _textures[artwork] = made;
            _used.Add(artwork);
            while (_used.Count > Kept)
            {
                UnityEngine.Object.Destroy(_textures[_used[0]]);
                _textures.Remove(_used[0]);
                _used.RemoveAt(0);
            }

            return made;
        }

        /// <summary>One of the player's pictures, cut to a square from its middle and made smaller. Null if it isn't there.</summary>
        private static Texture2D Load(string name)
        {
            // Only a plain file name in the covers folder: a save can't point anywhere else.
            if (Path.GetFileName(name) != name) return null;
            string path = Path.Combine(Folder, name);
            if (!System.IO.File.Exists(path) || new FileInfo(path).Length > LargestFile) return null;
            return Square(path, 0.5f);
        }

        /// <summary>One of the game's free pictures, cut square round the part of it that matters. Null if it isn't there.</summary>
        private static Texture2D LoadPhoto(string id)
        {
            var picture = CoverPictures.Find(id);
            string path = CoverPictures.PathOf(id, false);
            if (picture == null || path == null || !System.IO.File.Exists(path)) return null;
            return Square(path, Mathf.Clamp01(picture.Focus));
        }

        private static Texture2D LoadThumbnail(string id)
        {
            string path = CoverPictures.PathOf(id, true);
            if (path == null || !System.IO.File.Exists(path)) return null;
            var thumbnail = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (thumbnail.LoadImage(System.IO.File.ReadAllBytes(path), true)) return thumbnail;
            UnityEngine.Object.Destroy(thumbnail);
            return null;
        }

        /// <summary>
        /// A picture cut to a square and made smaller. Focus says where along its long side the square sits: 0 the top or
        /// left, 0.5 the middle, 1 the bottom or right.
        /// </summary>
        private static Texture2D Square(string path, float focus)
        {
            var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!full.LoadImage(System.IO.File.ReadAllBytes(path))) return null;
                int side = Mathf.Min(full.width, full.height);
                var scale = new Vector2((float) side / full.width, (float) side / full.height);
                // Texture coordinates start at the bottom, so a tall picture's top is the high end.
                var offset = new Vector2(Mathf.Clamp(focus - scale.x / 2f, 0f, 1f - scale.x),
                    1f - scale.y - Mathf.Clamp(focus - scale.y / 2f, 0f, 1f - scale.y));
                var target = RenderTexture.GetTemporary(Size * 2, Size * 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var before = RenderTexture.active;
                Graphics.Blit(full, target, scale, offset);
                RenderTexture.active = target;
                var square = new Texture2D(Size * 2, Size * 2, TextureFormat.RGB24, false);
                square.ReadPixels(new UnityEngine.Rect(0, 0, Size * 2, Size * 2), 0, 0);
                square.Apply(false, true);
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(target);
                return square;
            }
            finally
            {
                UnityEngine.Object.Destroy(full);
            }
        }

        // ---- The designs ----

        private static Texture2D Paint(string artwork)
        {
            if (!TryDesign(artwork, out int style, out int colours, out int number)) return null;
            var palette = Palettes[colours];
            var random = new System.Random(number * 31 + style);
            var draw = Designs[style](palette, random);
            var pixels = new Color32[Size * Size];
            for (int row = 0; row < Size; row++)
                for (int column = 0; column < Size; column++)
                    pixels[row * Size + column] = draw((column + 0.5f) / Size, 1f - (row + 0.5f) / Size);
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>The colour at a place on the cover, from the top left corner (0, 0) to the bottom right (1, 1).</summary>
        private delegate Color Pattern(float x, float y);

        private static readonly Func<Palette, System.Random, Pattern>[] Designs =
        {
            Stripes, Sunset, Ridges, Blocks, Dots, Rings, Photocopy, Windows, Hills, (p, r) => (x, y) => p.Back,
        };

        private static float Between(System.Random r, float from, float to) => from + (float) r.NextDouble() * (to - from);

        /// <summary>0 to 1 across one pixel of an edge, so it isn't jagged. Distance is in cover widths.</summary>
        private static float Edge(float distance) => Mathf.Clamp01(distance * Size + 0.5f);

        private static Pattern Stripes(Palette p, System.Random r)
        {
            float angle = Between(r, 0.2f, 1.35f) * (r.Next(2) == 0 ? 1f : -1f), count = r.Next(3, 9), share = Between(r, 0.35f, 0.65f), shift = Between(r, 0f, 1f);
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            return (x, y) =>
            {
                float at = (x * cos + y * sin + 2f) * count + shift, part = at - Mathf.Floor(at);
                var stripe = Mathf.FloorToInt(at) % 3 == 0 ? p.Second : p.Main;
                return Color.Lerp(p.Back, stripe, Edge(Mathf.Min(part, share - part) / count));
            };
        }

        private static Pattern Sunset(Palette p, System.Random r)
        {
            float size = Between(r, 0.26f, 0.36f), cx = Between(r, 0.42f, 0.58f), cy = Between(r, 0.44f, 0.54f);
            return (x, y) =>
            {
                var sky = Color.Lerp(p.Back, Color.Lerp(p.Back, p.Second, 0.55f), y);
                float inside = size - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                var sun = Color.Lerp(p.Main, p.Second, Mathf.InverseLerp(cy - size, cy + size, y));
                // Gaps that grow towards the bottom of the sun.
                float down = (y - cy) / size;
                if (down > 0f)
                {
                    float bar = down * 6f, part = bar - Mathf.Floor(bar);
                    inside = Mathf.Min(inside, (part - 0.12f - down * 0.4f) * size / 6f);
                }

                return Color.Lerp(sky, sun, Edge(inside));
            };
        }

        private static Pattern Ridges(Palette p, System.Random r)
        {
            const int lines = 22;
            float seed = Between(r, 0f, 500f), tall = Between(r, 0.07f, 0.13f);
            return (x, y) =>
            {
                var color = p.Back;
                float middle = Mathf.Exp(-Mathf.Pow((x - 0.5f) / 0.2f, 2f));
                for (int i = 0; i < lines; i++)
                {
                    float foot = 0.2f + i * 0.62f / lines;
                    if (y < foot - tall * 1.4f || y > foot + 0.02f) continue;
                    float top = foot - middle * tall * 1.3f * Mathf.PerlinNoise(x * 16f + seed, i * 7.3f + seed) - 0.004f * Mathf.PerlinNoise(x * 40f, i * 3.1f);
                    if (y > top) color = p.Back;
                    float line = 0.0042f - Mathf.Abs(y - top);
                    if (x > 0.14f && x < 0.86f) color = Color.Lerp(color, i % 7 == 3 ? p.Second : p.Main, Edge(line));
                }

                return color;
            };
        }

        private static Pattern Blocks(Palette p, System.Random r)
        {
            var areas = new List<(float x, float y, float w, float h)> { (0f, 0f, 1f, 1f) };
            for (int i = 0; i < 9; i++)
            {
                int at = areas.IndexOf(areas.OrderByDescending(a => a.w * a.h).ElementAt(Math.Min(areas.Count - 1, r.Next(2))));
                var (x, y, w, h) = areas[at];
                float cut = Between(r, 0.3f, 0.7f);
                areas[at] = w > h ? (x, y, w * cut, h) : (x, y, w, h * cut);
                areas.Add(w > h ? (x + w * cut, y, w * (1f - cut), h) : (x, y + h * cut, w, h * (1f - cut)));
            }

            var colors = areas.Select((_, i) => new[] { p.Main, p.Second, p.Back, Color.Lerp(p.Main, p.Back, 0.5f), Color.Lerp(p.Second, p.Back, 0.4f) }[(i + r.Next(2)) % 5]).ToArray();
            return (x, y) =>
            {
                for (int i = 0; i < areas.Count; i++)
                {
                    var a = areas[i];
                    if (x < a.x || x > a.x + a.w || y < a.y || y > a.y + a.h) continue;
                    float inside = Mathf.Min(Mathf.Min(x - a.x, a.x + a.w - x), Mathf.Min(y - a.y, a.y + a.h - y)) - 0.007f;
                    return Color.Lerp(p.Back, colors[i], Edge(inside));
                }

                return p.Back;
            };
        }

        private static Pattern Dots(Palette p, System.Random r)
        {
            int count = r.Next(12, 22);
            float cx = Between(r, 0.2f, 0.8f), cy = Between(r, 0.25f, 0.75f), reach = Between(r, 0.6f, 0.95f);
            return (x, y) =>
            {
                float column = Mathf.Floor(x * count), row = Mathf.Floor(y * count);
                float mx = (column + 0.5f) / count, my = (row + 0.5f) / count;
                float far = Mathf.Sqrt((mx - cx) * (mx - cx) + (my - cy) * (my - cy)) / reach;
                float size = Mathf.Clamp(0.56f * (1f - far), 0.05f, 0.5f) / count;
                float inside = size - Mathf.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my));
                return Color.Lerp(p.Back, far < 0.28f ? p.Second : p.Main, Edge(inside));
            };
        }

        private static Pattern Rings(Palette p, System.Random r)
        {
            float cx = Between(r, 0.1f, 0.9f), cy = Between(r, 0.2f, 0.8f), count = r.Next(7, 15);
            return (x, y) =>
            {
                float at = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) * count, part = at - Mathf.Floor(at);
                int ring = Mathf.FloorToInt(at);
                return Color.Lerp(p.Back, ring == 0 || ring % 4 == 3 ? p.Second : p.Main, Edge(Mathf.Min(part, 0.55f - part) / count));
            };
        }

        private static Pattern Photocopy(Palette p, System.Random r)
        {
            float seed = Between(r, 0f, 900f), turn = Between(r, 1.6f, 3f);
            return (x, y) =>
            {
                float big = Mathf.PerlinNoise(x * turn + seed, y * turn + seed), mid = Mathf.PerlinNoise(x * 9f + seed, y * 9f);
                float fine = Mathf.PerlinNoise(x * 190f + seed, y * 190f), dirt = Mathf.PerlinNoise(x * 60f, y * 60f + seed);
                float value = big * 0.75f + mid * 0.25f + (fine - 0.5f) * 0.34f;
                var color = Color.Lerp(p.Back, p.Main, Mathf.Clamp01((value - 0.5f) * 14f));
                return dirt > 0.86f ? p.Second : color;
            };
        }

        private static Pattern Windows(Palette p, System.Random r)
        {
            int columns = r.Next(6, 10), rows = columns + 2;
            var lit = new int[columns * rows];
            for (int i = 0; i < lit.Length; i++)
            {
                int n = r.Next(10);
                lit[i] = n < 3 ? 1 : n == 3 ? 2 : 0;
            }

            var dark = Color.Lerp(p.Back, p.Main, 0.14f);
            return (x, y) =>
            {
                float across = x * columns, down = y * rows;
                int at = Mathf.Min(rows - 1, (int) down) * columns + Mathf.Min(columns - 1, (int) across);
                float px = across - Mathf.Floor(across), py = down - Mathf.Floor(down);
                float inside = Mathf.Min(Mathf.Min(px - 0.2f, 0.8f - px) / columns, Mathf.Min(py - 0.16f, 0.84f - py) / rows);
                return Color.Lerp(p.Back, lit[at] == 1 ? p.Main : lit[at] == 2 ? p.Second : dark, Edge(inside));
            };
        }

        private static Pattern Hills(Palette p, System.Random r)
        {
            const int layers = 5;
            var waves = Enumerable.Range(0, layers).Select(_ => (a: Between(r, 2f, 5f), b: Between(r, 0f, 6.3f), c: Between(r, 6f, 11f), d: Between(r, 0f, 6.3f))).ToArray();
            float moonX = Between(r, 0.2f, 0.8f), moonY = Between(r, 0.34f, 0.42f);
            return (x, y) =>
            {
                var color = Color.Lerp(p.Back, Color.Lerp(p.Back, p.Main, 0.35f), y * 1.3f);
                color = Color.Lerp(color, p.Second, Edge(0.075f - Mathf.Sqrt((x - moonX) * (x - moonX) + (y - moonY) * (y - moonY))));
                for (int i = 0; i < layers; i++)
                {
                    var w = waves[i];
                    float top = 0.46f + i * 0.1f + 0.045f * Mathf.Sin(x * w.a + w.b) + 0.018f * Mathf.Sin(x * w.c + w.d);
                    color = Color.Lerp(color, Color.Lerp(p.Main, p.Back, i / (layers - 1f) * 0.85f), Edge(y - top));
                }

                return color;
            };
        }

        private static Color Rgb(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
