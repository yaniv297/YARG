using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Turns release events into inbox messages (S2). Only events reach the inbox; weekly numbers live on the song page.</summary>
    public static class ReleaseWords
    {
        public static (string title, string body)? For(World world, CareerState s, ListeningEvent ev)
        {
            var rec = s.Recordings.FirstOrDefault(r => r.Id == ev.RecordingId);
            if (rec == null) return null;
            var rng = Rng.For(s.Seed, "release-words", ev.Kind, ev.RecordingId, ev.SceneId ?? "", s.Today.Day);
            string song = s.Repertoire.TryGetValue(rec.SongKey, out var e) ? e.Song.Title : rec.SongKey;
            string scene = SceneName(world, ev.SceneId);
            switch (ev.Kind)
            {
                case ListeningEventKind.Released:
                {
                    int band = FirstWeekBand(world, rec);
                    string n = rec.LastListens.ToString("N0", CultureInfo.InvariantCulture);
                    return (Fill(Pick(ReleaseWordTemplates.ReleasedTitle, ref rng), song, scene, n),
                        Fill(Pick(ReleaseWordTemplates.ReleasedBody[band], ref rng), song, scene, n));
                }
                case ListeningEventKind.Spark:
                {
                    string source = Pick(ReleaseWordTemplates.SparkSource, ref rng);
                    return (Fill(Pick(ReleaseWordTemplates.SparkTitle, ref rng), song, scene, null),
                        Fill(Pick(ReleaseWordTemplates.SparkBody, ref rng), song, scene, null, source));
                }
                case ListeningEventKind.RadioAdded:
                {
                    var air = s.Airplay.LastOrDefault(a => a.RecordingId == rec.Id && a.SceneId == ev.SceneId);
                    var body = air != null && !air.Pitched ? ReleaseWordTemplates.RadioAddedUnpitchedBody : ReleaseWordTemplates.RadioAddedBody;
                    return (Fill(Pick(ReleaseWordTemplates.RadioAddedTitle, ref rng), song, scene, null), Fill(Pick(body, ref rng), song, scene, null));
                }
                case ListeningEventKind.RadioDropped:
                {
                    var air = s.Airplay.LastOrDefault(a => a.RecordingId == rec.Id && a.SceneId == ev.SceneId);
                    string n = (air?.Weeks ?? 1).ToString(CultureInfo.InvariantCulture);
                    return (Fill(Pick(ReleaseWordTemplates.RadioDroppedTitle, ref rng), song, scene, n),
                        Fill(Pick(ReleaseWordTemplates.RadioDroppedBody, ref rng), song, scene, n));
                }
                default:
                    return null;
            }
        }

        /// <summary>0 loved, 1 liked, 2 unsure, 3 nobody bit: from the first week's listens per new listener (repeat plays mean people like it).</summary>
        private static int FirstWeekBand(World world, Recording rec)
        {
            int listens = rec.LastListens;
            int newPeople = rec.Scenes.Values.Sum(a => a.LastNewListeners);
            if (listens < 50) return 3;
            double repeat = newPeople <= 0 ? 0 : (double) (listens - newPeople) / newPeople;
            if (repeat >= 0.6) return 0;
            if (repeat >= 0.25) return 1;
            return 2;
        }

        private static string SceneName(World world, string sceneId)
        {
            if (sceneId == null) return "";
            var scene = world.Scenes.FirstOrDefault(x => x.Id == sceneId);
            string name = scene?.Name ?? sceneId;
            return name.Length > 1 && char.IsUpper(name[0]) && char.IsLower(name[1]) ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name;
        }

        private static string Pick(string[] variants, ref Rng rng) => variants.Length == 0 ? "" : variants[rng.Int(0, variants.Length)];

        private static string Fill(string template, string song, string scene, string n, string source = null)
        {
            string text = template.Replace("{song}", song).Replace("{scene}", scene).Replace("{n}", n).Replace("{source}", source);
            return text.Length > 0 ? char.ToUpperInvariant(text[0]) + text.Substring(1) : text;
        }
    }
}
