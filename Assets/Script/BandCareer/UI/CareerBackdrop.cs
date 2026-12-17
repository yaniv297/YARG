using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The colour behind the career screens: a soft wash, and the soft glow a cover throws on
    /// the panel it's in.
    /// </summary>
    public static class CareerBackdrop
    {
        private const int Width = 480, Height = 270, GlowSize = 6;
        private const float GlowStrength = 0.22f;

        private static readonly Dictionary<CareerMood, Texture2D> _washes = new Dictionary<CareerMood, Texture2D>();
        private static readonly Dictionary<int, Texture2D> _glows = new Dictionary<int, Texture2D>();

        /// <summary>Fills the screen with a wash.</summary>
        public static void Draw(RectTransform root, CareerMood mood)
        {
            var image = Ui.Rect(root, "Background").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = Wash(mood);
            image.rectTransform.Fill();
        }

        private static Texture2D Wash(CareerMood mood)
        {
            if (_washes.TryGetValue(mood, out var known) && known != null) return known;
            var pixels = new Color32[Width * Height];
            var random = new System.Random(7);
            for (int y = 0; y < Height; y++)
            {
                float down = 1f - (y + 0.5f) / Height;
                for (int x = 0; x < Width; x++)
                {
                    float across = (x + 0.5f) / Width;
                    var color = Color.Lerp(mood.Top, mood.Bottom, Mathf.SmoothStep(0f, 1f, down));
                    color = Color.Lerp(color, mood.Glow, 0.40f * Pool(across - 0.92f, down + 0.05f, 0.75f, 0.8f));
                    color = Color.Lerp(color, mood.Second, 0.30f * Pool(across - 0.02f, down - 1.05f, 0.7f, 0.75f));
                    // A little noise, or a wash this dark shows its steps on a television.
                    float grain = ((float) random.NextDouble() - 0.5f) / 128f;
                    pixels[y * Width + x] = new Color(color.r + grain, color.g + grain, color.b + grain, 1f);
                }
            }

            var texture = New(Width, Height, "CareerWash");
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _washes[mood] = texture;
            return texture;
        }

        /// <summary>A soft pool of light: 1 in its middle and 0 from its edge on.</summary>
        private static float Pool(float x, float y, float width, float height)
        {
            float far = Mathf.Clamp01(1f - Mathf.Sqrt(x * x / (width * width) + y * y / (height * height)));
            return far * far * (3f - 2f * far);
        }

        /// <summary>Lets a picture's colours spill over the panel it's in. Does nothing until there's a picture.</summary>
        public static void Glow(RawImage picture)
        {
            if (picture == null || picture.texture == null || !(picture.transform.parent is RectTransform panel)) return;
            var old = panel.Find("Glow");
            if (old != null)
            {
                old.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(old.gameObject);
            }

            // Masked by the panel's own shape, so the colour stops at its round corners.
            var shape = Ui.Box(panel, "Glow", Color.white, CareerTheme.PanelRadius);
            shape.rectTransform.Fill(2f, 2f, 2f, 2f);
            shape.transform.SetAsFirstSibling();
            shape.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var light = Ui.Rect(shape.transform, "Light").gameObject.AddComponent<RawImage>();
            light.raycastTarget = false;
            light.texture = Blurred(picture.texture);
            light.uvRect = picture.uvRect;
            light.color = new Color(1f, 1f, 1f, GlowStrength);
            light.rectTransform.Fill();
        }

        /// <summary>A picture's colours, blended into each other.</summary>
        public static Texture2D Soft(Texture picture) => Blurred(picture);

        /// <summary>The picture as a handful of colours, which the screen then blends into each other.</summary>
        private static Texture2D Blurred(Texture source)
        {
            int id = source.GetInstanceID();
            if (_glows.TryGetValue(id, out var known) && known != null) return known;
            if (_glows.Count >= 24)
            {
                foreach (var old in _glows.Values) UnityEngine.Object.Destroy(old);
                _glows.Clear();
            }

            // Halved again and again, so every part of the picture counts and not just a few of its pixels.
            var active = RenderTexture.active;
            RenderTexture from = null;
            for (int size = 192; size >= GlowSize; size /= 2)
            {
                var to = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
                to.filterMode = FilterMode.Bilinear;
                Graphics.Blit(from == null ? source : from, to);
                if (from != null) RenderTexture.ReleaseTemporary(from);
                from = to;
            }

            var texture = New(GlowSize, GlowSize, "CareerGlow");
            RenderTexture.active = from;
            texture.ReadPixels(new Rect(0, 0, GlowSize, GlowSize), 0, 0);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(from);
            var pixels = texture.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                // White, grey and black would only dull the panel, so a colour counts for as much as there is of it.
                Color.RGBToHSV(pixels[i], out float hue, out float strength, out float bright);
                var color = Color.HSVToRGB(hue, Mathf.Min(1f, strength * 1.2f), Mathf.Lerp(0.2f, 0.55f, bright));
                color.a = Mathf.SmoothStep(0.05f, 1f, strength * bright * 2.2f);
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _glows[id] = texture;
            return texture;
        }

        private static Texture2D New(int width, int height, string name) =>
            new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
            };
    }
}
