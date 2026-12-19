using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace BandCareer.Game
{
    /// <summary>The other bands' made-up songs and what they sound like (band_songs.json). Words only.</summary>
    public static class CareerBandSongs
    {
        public sealed class Band
        {
            public string key, sound, scene;
            public List<string> songs = new List<string>();
        }

        private static Dictionary<string, Band> _bands;

        public static Band Of(string key)
        {
            if (_bands == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "BandCareer", "band_songs.json");
                _bands = File.Exists(path) ? JsonConvert.DeserializeObject<List<Band>>(File.ReadAllText(path)).ToDictionary(b => b.key)
                    : new Dictionary<string, Band>();
            }

            return key != null && _bands.TryGetValue(key, out var band) ? band : null;
        }
    }
}
