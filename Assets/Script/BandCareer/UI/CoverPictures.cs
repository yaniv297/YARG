using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using YARG.Core.Logging;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The library of free pictures a cover can be made from: StreamingAssets/BandCareer/covers, a catalog.json that sorts
    /// them into categories, the pictures themselves (id.jpg) and square thumbnails (t/id.jpg). The game works without it.
    /// </summary>
    public static class CoverPictures
    {
        public sealed class Picture
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("cat")] public string Category;
            [JsonProperty("kind")] public string Kind;
            [JsonProperty("w")] public int Width;
            [JsonProperty("h")] public int Height;
            [JsonProperty("focus")] public float Focus = 0.5f;
            [JsonProperty("colours")] public List<string> Colours = new List<string>();
            [JsonProperty("about")] public List<string> About = new List<string>();
        }

        public sealed class Category
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("name")] public string Name;
            [JsonIgnore] public List<Picture> Pictures = new List<Picture>();
        }

        private sealed class Catalog
        {
            [JsonProperty("categories")] public List<Category> Categories = new List<Category>();
            [JsonProperty("pictures")] public List<Picture> Pictures = new List<Picture>();
        }

        private static List<Category> _categories;
        private static Dictionary<string, Picture> _byId;

        public static string Folder => Path.Combine(Application.streamingAssetsPath, "BandCareer", "covers");

        /// <summary>The categories that have pictures in them, in the catalogue's order. Empty if the library isn't there.</summary>
        public static List<Category> Categories
        {
            get
            {
                if (_categories == null) Read();
                return _categories;
            }
        }

        public static Picture Find(string id)
        {
            if (_byId == null) Read();
            return id != null && _byId.TryGetValue(id, out var picture) ? picture : null;
        }

        public static string CategoryName(Picture picture) => Categories.FirstOrDefault(c => c.Id == picture.Category)?.Name ?? "";

        /// <summary>A plain id only, so a save can't point anywhere outside the library.</summary>
        public static string PathOf(string id, bool thumbnail)
        {
            if (string.IsNullOrEmpty(id) || Path.GetFileName(id) != id || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
            return thumbnail ? Path.Combine(Folder, "t", id + ".jpg") : Path.Combine(Folder, id + ".jpg");
        }

        private static void Read()
        {
            _categories = new List<Category>();
            _byId = new Dictionary<string, Picture>();
            try
            {
                string path = Path.Combine(Folder, "catalog.json");
                if (!File.Exists(path)) return;
                var catalog = JsonConvert.DeserializeObject<Catalog>(File.ReadAllText(path));
                if (catalog == null) return;
                foreach (var picture in catalog.Pictures.Where(p => !string.IsNullOrEmpty(p.Id)))
                    _byId[picture.Id] = picture;
                foreach (var category in catalog.Categories)
                {
                    category.Pictures = catalog.Pictures.Where(p => p.Category == category.Id).ToList();
                    if (category.Pictures.Count > 0) _categories.Add(category);
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the cover pictures couldn't be read");
                _categories.Clear();
                _byId.Clear();
            }
        }
    }
}
