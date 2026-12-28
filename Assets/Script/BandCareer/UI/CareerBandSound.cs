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
    /// What the band sounds like, in words: style tags and song ratings, joined into ready-made phrases from
    /// StreamingAssets/BandCareer/band_sound.json. Songs played live count twice, released ones more again.
    /// </summary>
    public static class CareerBandSound
    {
        public sealed class Reading
        {
            public string Press;
            public List<string> Styles = new List<string>(), Ties = new List<string>(), Stretch = new List<string>();
            public List<(string Role, string Song)> Roles = new List<(string, string)>();
        }

        private sealed class TagWords
        {
            public List<string> Place;
            public string Noun, Gap;
        }

        private sealed class AttributeWords
        {
            public List<string> Lead, Trait, Closer, Tie, Missing, Role;
        }

        private sealed class Phrases
        {
            public Dictionary<string, TagWords> Tags;
            public Dictionary<string, AttributeWords> Attributes;
            public Dictionary<string, List<string>> Openings;
        }

        private static Phrases _phrases;
        private static Dictionary<string, List<string>> _tags;

        private static T Load<T>(string file) =>
            JsonConvert.DeserializeObject<T>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "BandCareer", file)));

        /// <summary>Null if the phrase files can't be read.</summary>
        public static Reading Read()
        {
            try
            {
                _phrases ??= Load<Phrases>("band_sound.json");
                if (_tags == null)
                {
                    var tags = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                    foreach (var song in Load<Dictionary<string, List<string>>>("song_tags.json")) tags[song.Key] = song.Value;
                    _tags = tags;
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the band sound phrases couldn't be read");
                return null;
            }

            var state = CareerApp.State;
            // The same band reads the same way twice: phrases are picked by the save, not by chance.
            int pick = (int) (state.Seed % 9973);
            string From(IList<string> list, int shift = 0) => list == null || list.Count == 0 ? null : list[(pick + shift) % list.Count];

            var reading = new Reading();
            var songs = state.Repertoire.Values.Select(e => (Entry: e, Profile: CareerApp.World.Songs.Profile(e.Song),
                Weight: 1.0 + (e.Debuted ? 1 : 0) + (state.Recordings.Any(r => r.SongKey == e.Song.Key && CareerRecords.IsOut(r)) ? 2 : 0))).ToList();
            if (songs.Count < 3)
            {
                reading.Press = From(_phrases.Openings["too_early"]);
                return reading;
            }

            var styles = new Dictionary<string, double>();
            var carry = new Dictionary<string, int>();
            int tagged = 0;
            foreach (var s in songs)
            {
                if (!_tags.TryGetValue(s.Entry.Song.Artist + "|" + s.Entry.Song.Title, out var tags)) continue;
                tagged++;
                for (int i = 0; i < tags.Count; i++)
                    styles[tags[i]] = (styles.TryGetValue(tags[i], out var v) ? v : 0) + s.Weight / (i + 1);
                foreach (var tag in tags.Distinct()) carry[tag] = (carry.TryGetValue(tag, out var c) ? c : 0) + 1;
            }

            var top = styles.Where(t => _phrases.Tags.ContainsKey(t.Key)).OrderByDescending(t => t.Value).ThenBy(t => t.Key).ToList();
            double total = top.Sum(t => t.Value);
            // 12-29: how many of the band's songs carry each style (Yaniv: shares of every tag added up to 45%, a long tail
            // nobody saw). These overlap, so they never add to 100, and the line says so.
            reading.Styles = top.Take(4).Select(t => _phrases.Tags[t.Key].Noun + " · in " + Math.Round(100.0 * carry[t.Key] / Math.Max(1, tagged)) + "% of your songs").ToList();

            // 5 is typical of popular music as a whole, so the distance from it is what marks a band out.
            var lean = _phrases.Attributes.Keys
                .Select(id => (Id: id, Value: songs.Sum(s => s.Weight * s.Profile[id]) / songs.Sum(s => s.Weight) - 5))
                .OrderByDescending(a => a.Value).ThenBy(a => a.Id).ToList();
            var strong = lean.Where(a => a.Value > 0.5).Select(a => _phrases.Attributes[a.Id]).ToList();

            var parts = new List<string>();
            if (top.Count > 0)
            {
                string lead = strong.Count > 0 ? From(strong[0].Lead) : "new";
                string shape = top.Count == 1 || (top[0].Value >= 0.35 * total && top[1].Value < 0.12 * total) ? "one_style"
                    : top[0].Value + top[1].Value >= 0.18 * total ? "two_styles" : "wide_mix";
                string opening = From(_phrases.Openings[shape]).Replace("{lead}", lead).Replace("{placeA}", From(_phrases.Tags[top[0].Key].Place));
                if (top.Count > 1) opening = opening.Replace("{placeB}", From(_phrases.Tags[top[1].Key].Place, 1));
                parts.Add(opening);
            }

            var traits = strong.Skip(1).Take(2).Select((a, i) => From(a.Trait, i)).ToList();
            if (strong.Count > 3) traits.Add("and " + From(strong[3].Closer));
            if (traits.Count > 0)
            {
                string line = string.Join(", ", traits);
                parts.Add(char.ToUpperInvariant(line[0]) + line.Substring(1) + ".");
            }

            reading.Press = string.Join(" ", parts);
            reading.Ties = strong.Take(2).Select((a, i) => From(a.Tie, i)).ToList();

            reading.Stretch = lean.AsEnumerable().Reverse().Where(a => a.Value < -0.5).Take(2).Select(a => From(_phrases.Attributes[a.Id].Missing)).ToList();
            var untried = _phrases.Tags.Keys.Where(t => !styles.ContainsKey(t)).OrderBy(t => t).ToList();
            if (untried.Count > 0) reading.Stretch.Add(_phrases.Tags[From(untried)].Gap);

            // A job for the song that has the most of each thing the band leans to.
            var given = new HashSet<string>();
            foreach (var a in lean.Where(a => a.Value > 0))
            {
                // Only songs the crowd has heard (played live or out on a record), and a song that goes down well counts for more.
                var heard = songs.Where(s => s.Weight > 1.0).ToList();
                var pool = heard.Count >= 4 ? heard : songs;
                var best = pool.OrderByDescending(s => s.Profile[a.Id] + (state.Reputation.TryGetValue(s.Entry.Song.Key, out var rep) ? Math.Max(0, rep.BestReaction) : 0)).First();
                if (!given.Add(best.Entry.Song.Key)) continue;
                reading.Roles.Add((From(_phrases.Attributes[a.Id].Role), best.Entry.Song.Title));
                if (reading.Roles.Count == 4) break;
            }

            return reading;
        }
    }
}
