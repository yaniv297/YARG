using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Something to remember, on its own under the lights: a first sell-out or singalong, a crowd like never before, a record
    /// the papers liked, the first time on the radio. What's underneath it, a gig's report or the week, comes after.
    /// </summary>
    public sealed class BigNewsScreen : CareerScreen
    {
        private const float Width = CareerTheme.Width - 2f * CareerTheme.Margin, CountSeconds = 1.6f, ArtSize = 250f;

        private static readonly (float x, float lean, float sway, float speed, Color color)[] Lights =
        {
            (0.12f, 20f, 7f, 0.37f, CareerTheme.Cyan), (0.36f, 6f, 9f, 0.29f, CareerTheme.Pink), (0.64f, -6f, 9f, 0.33f, CareerTheme.Cyan), (0.88f, -20f, 7f, 0.41f, CareerTheme.Pink),
        };

        private static Sprite _beam;

        private readonly BigStory _story;
        private readonly List<RectTransform> _lights = new List<RectTransform>();
        private float? _start;
        private TextMeshProUGUI _count;
        private CareerMedia _media;

        public override string Title => _story.Where;
        public override CareerMood Mood => CareerTheme.Stage;
        public override string Eyebrow => _story.When;

        public BigNewsScreen(BigStory story) => _story = story;

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _lights.Clear();
            var stage = Ui.Rect(body, "Lights").Fill();
            foreach (var light in Lights)
            {
                var color = light.color;
                color.a = 0.2f;
                var beam = Ui.Box(stage, "Light", color);
                beam.sprite = Beam();
                var rect = beam.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(light.x, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(620f, 1050f);
                rect.anchoredPosition = new Vector2(0f, 24f);
                _lights.Add(rect);
            }

            Sway();
            var main = _story.News[0];
            // What it's about, over the title in its colour.
            const float icon = 64f;
            CareerIcons.Draw(body, main.Icon, (Width - icon) / 2f, -6f, icon);
            var title = Line(body, main.Title, new TextStyle("Barlow-Bold", 112f), CareerTheme.Pink, 62f, 140f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 60f;
            title.fontSizeMax = 104f;
            Line(body, main.Body, new TextStyle(CareerTheme.Quote.Font, 34f), CareerTheme.Title, 212f, 130f, 1300f);

            // The number, beside the cover or the song when it's about one. A single picture of its own stands in the middle.
            var about = _story.News.FirstOrDefault(n => n.Album != null || n.SongKey != null);
            string song = about?.SongKey;
            float shift = _story.Number != null && about != null ? 190f : 0f, x = shift > 0f ? Width / 2f - shift - ArtSize : (Width - ArtSize) / 2f;
            if (about == null && _story.Number == null && main.Award)
            {
                // A milestone with nothing of its own to show gets its award: a gold disc.
                var disc = Ui.Rect(body, "Award").gameObject.AddComponent<RawImage>();
                disc.raycastTarget = false;
                disc.texture = Disc();
                disc.rectTransform.Place((Width - ArtSize - 40f) / 2f, 352f, ArtSize + 40f, ArtSize + 40f);
            }
            else if (about?.Album != null) CareerAlbums.Cover(body, x, 352f, ArtSize, about.Album);
            else if (song != null && CareerApp.State.Repertoire.TryGetValue(song, out var entry))
            {
                var art = Ui.Rect(body, "Art").gameObject.AddComponent<RawImage>();
                art.raycastTarget = false;
                art.rectTransform.Place(x, 352f, ArtSize, ArtSize);
                _media.ShowArt(CareerApp.Song(song), art, false);
                Ui.Text(body, "Song", entry.Song.Title, CareerTheme.Heading, CareerTheme.Bright, TextAlignmentOptions.Top).rectTransform.Place(x - 120f, 352f + ArtSize + 10f, ArtSize + 240f, 42f);
            }

            if (_story.Number != null)
            {
                _count = Line(body, "", new TextStyle("Barlow-Bold", 190f), CareerTheme.Bright, 336f, 230f, 800f, shift);
                _count.overflowMode = TextOverflowModes.Overflow;
                Line(body, _story.Counted, CareerTheme.Heading, CareerTheme.Text, 566f, 44f, 900f, shift);
            }

            float y = 690f;
            foreach (var other in _story.News.Skip(1).Take(2))
            {
                Line(body, other.Title + ". " + other.Body, CareerTheme.Body, CareerTheme.Cyan, y, 72f, 1500f);
                y += 76f;
            }

            _start ??= Time.unscaledTime;
            Count();
        }

        private static TextMeshProUGUI Line(RectTransform body, string text, TextStyle style, Color color, float y, float height, float width = 1700f, float shift = 0f)
        {
            var line = Ui.Text(body, "Line", text, style, color, TextAlignmentOptions.Top, true);
            line.rectTransform.Place((Width - width) / 2f + shift, y, width, height);
            return line;
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            _lights.Clear();
            _count = null;
            base.Detach();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_story.Opens == null) yield return new CareerButton(MenuAction.Green, _story.ButtonLabel ?? "Done", Back);
            else yield return new CareerButton(MenuAction.Green, _story.ButtonLabel, () => Host.Replace(_story.Opens()));
        }

        public override void Tick()
        {
            Sway();
            Count();
        }

        private void Sway()
        {
            for (int i = 0; i < _lights.Count; i++)
                _lights[i].localRotation = Quaternion.Euler(0f, 0f, Lights[i].lean + Lights[i].sway * Mathf.Sin(Time.unscaledTime * Lights[i].speed * 2f + i * 1.7f));
        }

        /// <summary>The number comes in, quickly at first.</summary>
        private void Count()
        {
            if (_count == null || _start == null) return;
            float left = 1f - Mathf.Clamp01((Time.unscaledTime - _start.Value) / CountSeconds);
            string text = CareerText.Number(Mathf.RoundToInt(_story.Number.Value * (1f - left * left * left)));
            if (_count.text != text) _count.text = text;
        }

        private static Texture2D _disc;

        /// <summary>A gold record: a rim, fine grooves that catch the light, a darker label and the hole.</summary>
        private static Texture2D Disc()
        {
            if (_disc != null) return _disc;
            const int size = 512;
            var pixels = new Color32[size * size];
            var gold = new Color(1f, 0.82f, 0.36f);
            var deep = new Color(0.72f, 0.5f, 0.12f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01((1f - r) * size / 2f);
                    if (edge <= 0f) continue;
                    // Light from the top left, as a band across the grooves.
                    float angle = Mathf.Atan2(dy, dx), shine = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle - 2.3f)), 6f);
                    Color c;
                    if (r < 0.04f) c = new Color(0.08f, 0.08f, 0.1f, 1f);
                    else if (r < 0.3f) c = Color.Lerp(new Color(0.95f, 0.93f, 0.86f), Color.white, shine * 0.4f);
                    else if (r < 0.32f || r > 0.96f) c = deep;
                    else
                    {
                        float groove = 0.5f + 0.5f * Mathf.Sin(r * 420f);
                        c = Color.Lerp(deep, gold, 0.45f + 0.25f * groove + 0.4f * shine);
                    }

                    c.a = edge;
                    pixels[y * size + x] = c;
                }
            }

            _disc = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "CareerAward", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            _disc.SetPixels32(pixels);
            _disc.Apply(true, true);
            return _disc;
        }

        /// <summary>A soft cone of light, from its lamp at the top.</summary>
        private static Sprite Beam()
        {
            if (_beam != null) return _beam;
            const int width = 128, height = 256;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float down = 1f - (y + 0.5f) / height, half = Mathf.Lerp(0.04f, 0.46f, down);
                for (int x = 0; x < width; x++)
                {
                    float across = Mathf.Abs((x + 0.5f) / width - 0.5f) / half;
                    float alpha = Mathf.Clamp01(1f - across * across) * Mathf.Pow(1f - down, 1.3f) * Mathf.Clamp01(down * 14f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte) Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "CareerLight", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _beam = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 1f));
            _beam.hideFlags = HideFlags.HideAndDontSave;
            return _beam;
        }
    }
}
