using System.Collections.Generic;
using System.IO;
using BandCareer.Sim;
using Newtonsoft.Json;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>Music news in words: lines from world_news.json by kind, with {artist} and {song}, or a plain line without the file.</summary>
    public static class CareerWorldNews
    {
        private static Dictionary<string, List<string>> _lines;

        public static string Say(WorldNews n)
        {
            if (_lines == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "BandCareer", "world_news.json");
                _lines = File.Exists(path) ? JsonConvert.DeserializeObject<Dictionary<string, List<string>>>(File.ReadAllText(path))
                    : new Dictionary<string, List<string>>();
            }

            string artist = CareerApp.World.RealArtist(n.ArtistKey)?.Name ?? n.ArtistKey;
            string line = _lines.TryGetValue(n.Kind, out var all) && all.Count > 0 ? all[n.Id % all.Count] : Plain(n.Kind);
            return line.Replace("{artist}", artist).Replace("{song}", n.Title ?? "");
        }

        private static string Plain(string kind)
        {
            switch (kind)
            {
                case WorldNewsKinds.Single: return "{artist} have a new single out: {song}.";
                case WorldNewsKinds.Hit: return "{song} by {artist} is doing far better than anyone expected.";
                case WorldNewsKinds.NumberOne: return "{artist} are number one with {song}.";
                case WorldNewsKinds.Break: return "{artist} are taking a break.";
                case WorldNewsKinds.Comeback: return "{artist} are back.";
                case WorldNewsKinds.Split: return "{artist} have split up.";
                default: return "{artist} are in the papers for the wrong reasons.";
            }
        }
    }
}
