using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>A gig to remember, on its own under the lights before the report: a first sell-out, a first singalong, a crowd like never before.</summary>
    public sealed class BigNightScreen : CareerScreen
    {
        private const float Width = CareerTheme.Width - 2f * CareerTheme.Margin, CountSeconds = 1.6f, ArtSize = 250f;

        private static readonly (float x, float lean, float sway, float speed, Color color)[] Lights =
        {
            (0.12f, 20f, 7f, 0.37f, CareerTheme.Cyan), (0.36f, 6f, 9f, 0.29f, CareerTheme.Pink), (0.64f, -6f, 9f, 0.33f, CareerTheme.Cyan), (0.88f, -20f, 7f, 0.41f, CareerTheme.Pink),
        };

        private static Sprite _beam;

        private readonly GigResult _gig;
        private readonly List<BigNews> _news;
        private readonly List<RectTransform> _lights = new List<RectTransform>();
        private float? _start;
        private TextMeshProUGUI _count;
        private CareerMedia _media;

        public override string Title => CareerApp.World.City.Venue(_gig.Record.VenueId)?.Name ?? "";
        public override string Eyebrow => CareerApp.LongDate(_gig.Record.Date) + ", Year " + _gig.Record.Date.Year;

        public BigNightScreen(GigResult gig, List<BigNews> news)
        {
            _gig = gig;
            _news = news;
        }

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
            var main = _news[0];
            var title = Line(body, main.Title, new TextStyle("Barlow-Bold", 112f), CareerTheme.Pink, 40f, 140f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 60f;
            title.fontSizeMax = 112f;
            Line(body, main.Body, new TextStyle(CareerTheme.Quote.Font, 34f), CareerTheme.Title, 196f, 130f, 1300f);

            // The crowd, beside the song when it's about one.
            string song = _news.Select(n => n.SongKey).FirstOrDefault(k => k != null);
            float shift = 0f;
            if (song != null && CareerApp.State.Repertoire.TryGetValue(song, out var entry))
            {
                shift = 190f;
                float x = Width / 2f - shift - ArtSize;
                var art = Ui.Rect(body, "Art").gameObject.AddComponent<RawImage>();
                art.raycastTarget = false;
                art.rectTransform.Place(x, 352f, ArtSize, ArtSize);
                _media.ShowArt(CareerApp.Song(song), art);
                Ui.Text(body, "Song", entry.Song.Title, CareerTheme.Heading, CareerTheme.Bright, TextAlignmentOptions.Top).rectTransform.Place(x - 120f, 352f + ArtSize + 10f, ArtSize + 240f, 42f);
            }

            _count = Line(body, "", new TextStyle("Barlow-Bold", 190f), CareerTheme.Bright, 336f, 230f, 800f, shift);
            _count.overflowMode = TextOverflowModes.Overflow;
            Line(body, (_gig.Record.SoldOut ? "people, and not a ticket left" : _gig.Record.Attendance == 1 ? "person came" : "people came"),
                CareerTheme.Heading, CareerTheme.Text, 566f, 44f, 900f, shift);

            float y = 690f;
            foreach (var other in _news.Skip(1).Take(2))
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
            yield return new CareerButton(MenuAction.Green, "GigReport", Back);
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

        /// <summary>The crowd comes in, quickly at first.</summary>
        private void Count()
        {
            if (_count == null || _start == null) return;
            float left = 1f - Mathf.Clamp01((Time.unscaledTime - _start.Value) / CountSeconds);
            string text = CareerText.Number(Mathf.RoundToInt(_gig.Record.Attendance * (1f - left * left * left)));
            if (_count.text != text) _count.text = text;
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
