using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>T175: one achievement from achievements.json. What it says is data; when it's earned is its trigger over the band's facts.</summary>
    public sealed class AchievementDef
    {
        public string Id, Name, Description, Category;
        /// <summary>Not shown until earned.</summary>
        public bool Hidden;
        public AchievementTrigger Trigger;
    }

    /// <summary>A fact compared with a value, or All: every part must hold.</summary>
    public sealed class AchievementTrigger
    {
        public string Fact, Op;
        public double Value;
        public List<AchievementTrigger> All;

        public IEnumerable<string> Facts() => All == null ? new[] { Fact } : All.SelectMany(t => t.Facts());

        /// <summary>A fact the game doesn't keep (yet) never holds, so an achievement that needs it is never earned.</summary>
        public bool Holds(IReadOnlyDictionary<string, double> facts)
        {
            if (All != null) return All.All(t => t.Holds(facts));
            if (!facts.TryGetValue(Fact, out var v)) return false;
            switch (Op)
            {
                case ">=": return v >= Value;
                case "<=": return v <= Value;
                case ">": return v > Value;
                case "<": return v < Value;
                case "==": return Math.Abs(v - Value) < 1e-9;
                default: return v != 0; // "true"
            }
        }
    }

    public static class AchievementData
    {
        private static readonly string[] Ops = { ">=", "<=", ">", "<", "==", "true" };
        private static readonly string[] Categories =
            { "first_steps", "live", "road", "records", "fans", "money", "craft", "scene", "career_shape", "hidden" };

        /// <summary>achievements.json (a list). Null or empty = no achievements. Unknown facts, ops, categories or a repeated id throw.</summary>
        public static List<AchievementDef> Parse(string json)
        {
            var list = new List<AchievementDef>();
            if (string.IsNullOrWhiteSpace(json)) return list;
            foreach (var t in JArray.Parse(json))
            {
                var o = (JObject) t;
                string id = (string) o["id"] ?? throw new FormatException("achievements.json: an achievement without an id");
                var a = new AchievementDef
                {
                    Id = id, Name = Need(o, "name", id), Description = Need(o, "description", id), Category = Need(o, "category", id),
                    Hidden = (bool?) o["hidden"] ?? false, Trigger = Trigger(o["trigger"] as JObject, id),
                };
                if (!Categories.Contains(a.Category)) throw new FormatException("achievement " + id + ": unknown category '" + a.Category + "'");
                if (list.Any(x => x.Id == id)) throw new FormatException("achievement " + id + " twice");
                list.Add(a);
            }

            return list;
        }

        private static string Need(JObject o, string key, string id) =>
            (string) o[key] is string s && s.Length > 0 ? s : throw new FormatException("achievement " + id + ": needs " + key);

        private static AchievementTrigger Trigger(JObject o, string id)
        {
            if (o == null) throw new FormatException("achievement " + id + ": needs a trigger");
            if (o["all"] is JArray all)
                return new AchievementTrigger { All = all.Select(x => Trigger(x as JObject, id)).ToList() };
            var t = new AchievementTrigger { Fact = (string) o["fact"], Op = (string) o["op"], Value = (double?) o["value"] ?? 0 };
            if (!AchievementFacts.Known.Contains(t.Fact ?? "")) throw new FormatException("achievement " + id + ": unknown fact '" + t.Fact + "'");
            if (!Ops.Contains(t.Op ?? "")) throw new FormatException("achievement " + id + ": unknown op '" + t.Op + "'");
            if (t.Op != "true" && o["value"] == null) throw new FormatException("achievement " + id + ": " + t.Op + " needs a value");
            return t;
        }
    }
}
