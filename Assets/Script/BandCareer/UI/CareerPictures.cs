using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Pictures from files for the career screens, such as the venue renders in StreamingAssets/BandCareer/venues. The last few
    /// are kept, so moving about a list doesn't load the same one again.
    /// </summary>
    public static class CareerPictures
    {
        private const int Kept = 12;
        private static readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private static readonly List<string> _used = new List<string>();

        /// <summary>The picture in a file, or null when there's none (the screen then goes without).</summary>
        public static Texture2D Load(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (_textures.TryGetValue(path, out var known) && known != null)
            {
                _used.Remove(path);
                _used.Add(path);
                return known;
            }

            Texture2D made = null;
            try
            {
                if (File.Exists(path))
                {
                    made = new Texture2D(2, 2, TextureFormat.RGB24, true)
                    {
                        name = "CareerPicture", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                    };
                    if (!made.LoadImage(File.ReadAllBytes(path), true))
                    {
                        UnityEngine.Object.Destroy(made);
                        made = null;
                    }
                }
            }
            catch (Exception e)
            {
                YargLogger.LogWarning($"Band Career picture couldn't be loaded: {e.Message}");
                made = null;
            }

            if (made == null) return null;
            _textures[path] = made;
            _used.Add(path);
            while (_used.Count > Kept)
            {
                UnityEngine.Object.Destroy(_textures[_used[0]]);
                _textures.Remove(_used[0]);
                _used.RemoveAt(0);
            }

            return made;
        }

        /// <summary>
        /// A picture filling a box, cut to the box's shape from its middle, with a dark fade at the bottom so words can sit on it.
        /// Null when there's no picture.
        /// </summary>
        public static RawImage Draw(RectTransform parent, string path, float x, float y, float width, float height, float fade = 0f, float radius = 10f)
        {
            var texture = Load(path);
            if (texture == null) return null;
            var mask = Ui.Box(parent, "Picture", Color.white, radius);
            mask.rectTransform.Place(x, y, width, height);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var image = Ui.Rect(mask.transform, "Image").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = texture;
            image.rectTransform.Fill();
            // Cut to the box: the picture's middle, as wide or as tall as it fits.
            float box = width / height, picture = (float) texture.width / texture.height;
            image.uvRect = box > picture
                ? new Rect(0f, (1f - picture / box) / 2f, 1f, picture / box)
                : new Rect((1f - box / picture) / 2f, 0f, box / picture, 1f);
            if (fade > 0f) Fade(mask.rectTransform, fade);
            return image;
        }

        private static Texture2D _fade;

        /// <summary>Dark at the bottom, clear at the top, over the lower part of a picture.</summary>
        private static void Fade(RectTransform parent, float share)
        {
            if (_fade == null)
            {
                _fade = new Texture2D(1, 64, TextureFormat.RGBA32, false)
                {
                    name = "CareerFade", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                for (int i = 0; i < 64; i++)
                {
                    float t = 1f - i / 63f;
                    _fade.SetPixel(0, i, new Color(0.02f, 0.06f, 0.14f, Mathf.SmoothStep(0f, 0.85f, t)));
                }

                _fade.Apply(false, true);
            }

            var fade = Ui.Rect(parent, "Fade").gameObject.AddComponent<RawImage>();
            fade.raycastTarget = false;
            fade.texture = _fade;
            fade.rectTransform.anchorMin = Vector2.zero;
            fade.rectTransform.anchorMax = new Vector2(1f, share);
            fade.rectTransform.offsetMin = fade.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
