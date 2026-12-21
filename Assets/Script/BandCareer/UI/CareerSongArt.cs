using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YARG.Core.Logging;
using YARG.Helpers.Extensions;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Small album-art thumbnails for list rows. Art is read from the song files one at a time, off the main thread, the
    /// latest asked for first (the rows on screen), and kept small: a list asks again when <see cref="Version"/> changes.
    /// </summary>
    public static class CareerSongArt
    {
        private const int Size = 128, Kept = 80;
        private static readonly Dictionary<string, Texture> _art = new Dictionary<string, Texture>();
        private static readonly List<string> _used = new List<string>();
        /// <summary>Songs with no art, so they aren't read again.</summary>
        private static readonly HashSet<string> _none = new HashSet<string>();
        private static readonly List<string> _wanted = new List<string>();
        private static bool _loading;

        /// <summary>Goes up each time a picture arrives.</summary>
        public static int Version { get; private set; }

        /// <summary>The song's art if it's ready; otherwise null, and it's fetched.</summary>
        public static Texture Of(string songKey)
        {
            if (string.IsNullOrEmpty(songKey) || _none.Contains(songKey)) return null;
            if (_art.TryGetValue(songKey, out var art) && art != null)
            {
                _used.Remove(songKey);
                _used.Add(songKey);
                return art;
            }

            _wanted.Remove(songKey);
            _wanted.Add(songKey);
            if (!_loading) Work().Forget(e => YargLogger.LogWarning($"Band Career song art failed: {e.Message}"));
            return null;
        }

        private static async UniTask Work()
        {
            _loading = true;
            try
            {
                while (_wanted.Count > 0)
                {
                    string key = _wanted[_wanted.Count - 1];
                    _wanted.RemoveAt(_wanted.Count - 1);
                    if (_art.ContainsKey(key) || _none.Contains(key)) continue;
                    var song = CareerApp.Song(key);
                    if (song == null)
                    {
                        _none.Add(key);
                        continue;
                    }

                    Texture made = null;
                    try
                    {
                        using var image = await UniTask.RunOnThreadPool(song.LoadAlbumData);
                        if (image != null) made = Shrink(image.LoadTexture(false));
                    }
                    catch (Exception e)
                    {
                        YargLogger.LogWarning($"Band Career: no art for {key}: {e.Message}");
                    }

                    if (made == null)
                    {
                        _none.Add(key);
                        continue;
                    }

                    _art[key] = made;
                    _used.Add(key);
                    while (_used.Count > Kept)
                    {
                        UnityEngine.Object.Destroy(_art[_used[0]]);
                        _art.Remove(_used[0]);
                        _used.RemoveAt(0);
                    }

                    Version++;
                    // Only the last few asked for matter: the rest scrolled past.
                    if (_wanted.Count > 24) _wanted.RemoveRange(0, _wanted.Count - 24);
                }
            }
            finally
            {
                _loading = false;
            }
        }

        /// <summary>The art made small and turned the right way up (YARG loads it upside down), halved a step at a time so it stays smooth.</summary>
        private static Texture Shrink(Texture2D full)
        {
            if (full == null) return null;
            var active = RenderTexture.active;
            full.filterMode = FilterMode.Bilinear;
            Texture source = full;
            RenderTexture step = null;
            int w = full.width, h = full.height;
            while (w > Size * 2 || h > Size * 2)
            {
                w = Mathf.Max(Size, w / 2);
                h = Mathf.Max(Size, h / 2);
                var half = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                half.filterMode = FilterMode.Bilinear;
                Graphics.Blit(source, half);
                if (step != null) RenderTexture.ReleaseTemporary(step);
                step = half;
                source = half;
            }

            var small = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32)
            {
                name = "CareerSongArt", hideFlags = HideFlags.HideAndDontSave, useMipMap = false,
            };
            small.Create();
            Graphics.Blit(source, small, new Vector2(1f, -1f), new Vector2(0f, 1f));
            if (step != null) RenderTexture.ReleaseTemporary(step);
            RenderTexture.active = active;
            UnityEngine.Object.Destroy(full);
            return small;
        }
    }
}
