using System.Collections.Generic;
using System.IO;
using BandCareer.Sim;
using Newtonsoft.Json;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>The words round a music video: its style's name, and what people say under it (video_comments.json, words only).</summary>
    public static class CareerVideos
    {
        private static List<string> _comments;

        public static string Style(VideoStyle style) =>
            style == VideoStyle.Story ? "A little story" : style == VideoStyle.Odd ? "Something odd and home-made" : "The band playing";

        /// <summary>Up to <paramref name="count"/> comments, the same ones every time for one video. None until the file is there.</summary>
        public static List<string> Comments(int videoId, int count)
        {
            if (_comments == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "BandCareer", "video_comments.json");
                _comments = File.Exists(path) ? JsonConvert.DeserializeObject<List<string>>(File.ReadAllText(path)) : new List<string>();
            }

            var picked = new List<string>();
            for (int i = 0; i < count && i < _comments.Count; i++) picked.Add(_comments[(videoId * 7 + i * 13) % _comments.Count]);
            return picked;
        }
    }
}
