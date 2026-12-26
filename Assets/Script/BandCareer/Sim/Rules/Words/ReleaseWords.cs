using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Turns release events into inbox messages (S2). Only events reach the inbox; weekly numbers live on the song page.
    /// Wording steers away from the band's last few release messages (<see cref="WordVariety"/>).
    /// </summary>
    public static class ReleaseWords
    {
        public static (string title, string body)? For(World world, CareerState s, ListeningEvent ev)
        {
            var rec = s.Recordings.FirstOrDefault(r => r.Id == ev.RecordingId);
            if (rec == null) return null;
            var rng = Rng.For(s.Seed, "release-words", ev.Kind, ev.RecordingId, ev.SceneId ?? "", s.Today.Day);
            string song = s.Repertoire.TryGetValue(rec.SongKey, out var e) ? e.Song.Title : rec.SongKey;
            string scene = SceneName(world, ev.SceneId);
            var recent = WordVariety.Recent(s, m => m.Kind == "release", WordVariety.OtherMemory);
            string Say(string[] pool, string n = null, string source = null, string weeks = null) =>
                Fill(WordVariety.Pick(pool, ref rng, recent), song, scene, n, source, weeks);
            switch (ev.Kind)
            {
                case ListeningEventKind.Released:
                {
                    int band = FirstWeekBand(world, rec);
                    string n = rec.LastListens.ToString("N0", CultureInfo.InvariantCulture);
                    string title = Say(ReleaseWordTemplates.ReleasedTitle, n);
                    return (title, Say(ReleaseWordTemplates.ReleasedBody[band], n));
                }
                case ListeningEventKind.CatchingOn:
                {
                    // T176: name the channels it is moving in, hottest first.
                    var names = Heat.HotChannels(rec, world.Tuning.Release.HeatCatchingOn).Select(c => ReleaseWordTemplates.Channel(c)).ToList();
                    string where = names.Count <= 1 ? string.Join("", names) : string.Join(", ", names.Take(names.Count - 1)) + " and " + names.Last();
                    return (Say(ReleaseWordTemplates.CatchingOnTitle), Say(ReleaseWordTemplates.CatchingOnBody, source: where));
                }
                case ListeningEventKind.Spark:
                {
                    string source = WordVariety.Pick(ReleaseWordTemplates.SparkSource, ref rng, recent);
                    string title = Say(ReleaseWordTemplates.SparkTitle);
                    return (title, Say(ReleaseWordTemplates.SparkBody, source: source));
                }
                case ListeningEventKind.RadioAdded:
                {
                    var air = s.Airplay.LastOrDefault(a => a.RecordingId == rec.Id && a.SceneId == ev.SceneId);
                    var body = air != null && !air.Pitched ? ReleaseWordTemplates.RadioAddedUnpitchedBody : ReleaseWordTemplates.RadioAddedBody;
                    string title = Say(ReleaseWordTemplates.RadioAddedTitle);
                    return (title, Say(body));
                }
                case ListeningEventKind.RadioDropped:
                {
                    var air = s.Airplay.LastOrDefault(a => a.RecordingId == rec.Id && a.SceneId == ev.SceneId);
                    int w = air?.Weeks ?? 1;
                    string n = w.ToString(CultureInfo.InvariantCulture);
                    string weeks = w == 1 ? "one week" : n + " weeks";
                    string title = Say(ReleaseWordTemplates.RadioDroppedTitle, n, weeks: weeks);
                    return (title, Say(ReleaseWordTemplates.RadioDroppedBody, n, weeks: weeks));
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

        private static string Fill(string template, string song, string scene, string n, string source = null, string weeks = null)
        {
            string text = template.Replace("{song}", song).Replace("{scene}", scene).Replace("{n}", n).Replace("{source}", source)
                .Replace("{weeks}", weeks);
            return text.Length > 0 ? char.ToUpperInvariant(text[0]) + text.Substring(1) : text;
        }
    }
}
