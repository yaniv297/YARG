using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// FANS-devotion T93: what the audience screen shows. Rough numbers and a rough split (in tenths), plus a few sentences
    /// on why the fans are attached. Never exact tier counts, percentages or scores.
    /// </summary>
    public sealed class AudienceView
    {
        /// <summary>"About 12,000 fans".</summary>
        public string Headline;
        /// <summary>A rough split for the bar, in tenths that add up to 10: casual following, regular listeners, devoted.</summary>
        public int CasualTenths, RegularTenths, DevotedTenths;
        /// <summary>Two to four sentences, in the game's voice.</summary>
        public List<string> Lines = new List<string>();
    }

    public sealed partial class Career
    {
        public AudienceView Audience(CareerState state)
        {
            var view = new AudienceView();
            var fans = state.Fans.Values.Where(f => f != null).ToList();
            int total = fans.Sum(f => f.Everywhere);
            int devoted = fans.Sum(f => f.AllDevoted), established = fans.Sum(f => f.AllEstablished), dormant = fans.Sum(f => f.AllDormant);
            var rng = Rng.For(state.Seed, "audience", state.Today.Day / 7);
            string Say(string[] pool) => pool[rng.Int(0, pool.Length)];
            string Cap(string x) => string.IsNullOrEmpty(x) ? x : char.ToUpperInvariant(x[0]) + x.Substring(1);

            view.Headline = total < 10 ? "Hardly any fans yet" : Say(AudienceWordTemplates.Headline).Replace("{n}", Rough(total));
            if (total > 0)
            {
                view.DevotedTenths = (int) Math.Round(10.0 * devoted / total);
                view.RegularTenths = Math.Min(10 - view.DevotedTenths, (int) Math.Round(10.0 * established / total));
                view.CasualTenths = 10 - view.DevotedTenths - view.RegularTenths;
            }

            view.Headline = Cap(view.Headline);
            if (total < 10) return view;
            view.Lines.Add(devoted >= 10 ? Say(AudienceWordTemplates.DevotedCore).Replace("{n}", Rough(devoted)) : Say(AudienceWordTemplates.DevotedFew));

            // The era most fans are attached to, when the band has more than one.
            var eraCounts = new Dictionary<int, int>();
            foreach (var f in fans)
                foreach (var kv in f.EraAttachment ?? new Dictionary<int, int>())
                    eraCounts[kv.Key] = (eraCounts.TryGetValue(kv.Key, out var v) ? v : 0) + kv.Value;
            var eras = state.Identity?.Eras ?? new List<Era>();
            if (eras.Count > 1 && eraCounts.Count > 0)
            {
                var top = eraCounts.OrderByDescending(kv => kv.Value).First();
                var era = eras.FirstOrDefault(e => e.Id == top.Key);
                if (era != null && !string.IsNullOrEmpty(era.Name)) view.Lines.Add(Say(AudienceWordTemplates.EraFound).Replace("{era}", era.Name));
            }

            // The song the home scene's gig regulars love most.
            var home = state.Fans.Where(kv => kv.Value != null).OrderByDescending(kv => kv.Value.Total).Select(kv => kv.Key).FirstOrDefault();
            var loved = state.Reputation
                .Select(kv => (key: kv.Key, mem: home != null && kv.Value.Scenes.TryGetValue(home, out var m) ? m : null))
                .Where(x => x.mem != null && x.mem.Attachment >= 0.4 && x.mem.Evidence >= 3)
                .OrderByDescending(x => x.mem.Attachment).ThenBy(x => x.key, StringComparer.Ordinal).FirstOrDefault();
            if (loved.mem != null && state.Repertoire.TryGetValue(loved.key, out var entry))
                view.Lines.Add(Say(AudienceWordTemplates.LiveFavourite).Replace("{song}", entry.Song.Title));

            int homeFans = home != null ? state.Fans[home].Everywhere : 0;
            if (home != null && total > 0 && homeFans < 0.7 * total)
                view.Lines.Add(Say(AudienceWordTemplates.BeyondScene).Replace("{scene}", World.Scene(home)?.Name?.ToLowerInvariant() ?? home));
            if (dormant > 0.3 * total) view.Lines.Add(Say(AudienceWordTemplates.GoneQuiet));
            else if (total - devoted - established > 0.6 * total) view.Lines.Add(Say(AudienceWordTemplates.MostlyCasual));
            if (view.Lines.Count > 4) view.Lines = view.Lines.Take(4).ToList();
            view.Headline = Cap(view.Headline);
            view.Lines = view.Lines.Select(Cap).ToList();
            return view;
        }

        /// <summary>A rough number in words: "a handful", "a few dozen", "about 300", "about 12,000" (two figures at most).</summary>
        internal static string Rough(int n)
        {
            if (n < 10) return "a handful of";
            if (n < 50) return "a few dozen";
            if (n < 100) return "nearly a hundred";
            int digits = (int) Math.Floor(Math.Log10(n));
            int step = (int) Math.Pow(10, Math.Max(0, digits - 1));
            int rounded = (int) Math.Round(n / (double) step) * step;
            return "about " + rounded.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
