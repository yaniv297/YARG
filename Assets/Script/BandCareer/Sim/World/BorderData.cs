using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    /// <summary>
    /// Touring abroad, step two (2026-12-20): what a British band needed at each border, year by year, and each country's money
    /// (borders.json, researched by ChatGPT for Yaniv). Dates are "YYYY-MM-DD"; a period with no "to" carries on.
    /// </summary>
    public sealed class BordersData
    {
        public List<VanRule> Van = new List<VanRule>();
        public Dictionary<string, CountryBorders> Countries = new Dictionary<string, CountryBorders>();

        public static BordersData Parse(string json) =>
            string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<BordersData>(json);

        private static string Iso(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        internal static bool Covers(string from, string to, string day) =>
            string.CompareOrdinal(from ?? "", day) <= 0 && (to == null || string.CompareOrdinal(day, to) <= 0);

        /// <summary>The paperwork for a country on a day, or null when the file doesn't know the country.</summary>
        public BorderRule Rule(string country, DateTime day)
        {
            if (country == null || !Countries.TryGetValue(country, out var c)) return null;
            string d = Iso(day);
            return c.Rules.FirstOrDefault(r => Covers(r.From, r.To, d)) ?? c.Rules.LastOrDefault();
        }

        /// <summary>The money a country used on a day, or null.</summary>
        public CurrencyPeriod Currency(string country, DateTime day)
        {
            if (country == null || !Countries.TryGetValue(country, out var c)) return null;
            string d = Iso(day);
            return c.Money.FirstOrDefault(m => Covers(m.From, m.To, d)) ?? c.Money.LastOrDefault();
        }

        /// <summary>About how much of a country's money a pound bought that year; the nearest year the file has, else 0.</summary>
        public double Rate(string country, int year)
        {
            if (country == null || !Countries.TryGetValue(country, out var c) || c.PerPound == null || c.PerPound.Count == 0) return 0;
            var years = c.PerPound.Keys.Select(k => int.TryParse(k, out int y) ? y : 0).Where(y => y > 0).ToList();
            int pick = years.Contains(year) ? year : year > years.Max() ? years.Max() : years.Min();
            return c.PerPound[pick.ToString(CultureInfo.InvariantCulture)];
        }

        /// <summary>The van's rule on a day, or null.</summary>
        public VanRule VanOn(DateTime day)
        {
            string d = Iso(day);
            return Van.FirstOrDefault(v => Covers(v.From, v.To, d));
        }
    }

    public sealed class CountryBorders
    {
        public string Name;
        public List<BorderRule> Rules = new List<BorderRule>();
        public List<CurrencyPeriod> Money = new List<CurrencyPeriod>();
        public Dictionary<string, double> PerPound = new Dictionary<string, double>();
    }

    public sealed class BorderRule
    {
        public string From, To;
        /// <summary>A work permit or visa for paid shows.</summary>
        public bool WorkPermit;
        /// <summary>What the papers cost the whole band, in pounds; null where nobody could find the fee.</summary>
        [JsonProperty("permitCostGBP")] public int? PermitCost;
        /// <summary>How many days ahead the papers have to be started.</summary>
        public int LeadDays;
        public bool Carnet;
        /// <summary>One line for the player; null when there's nothing to do.</summary>
        public string Note;

        /// <summary>Whether there's anything to pay or wait for.</summary>
        [JsonIgnore] public bool Anything => WorkPermit || (PermitCost ?? 0) > 0 || LeadDays > 0 || Carnet;
    }

    public sealed class CurrencyPeriod
    {
        public string From, To, Code, Symbol, Name;
    }

    public sealed class VanRule
    {
        public string From, To;
        public int? MaxStopsPerTrip;
        public string Note;
    }
}
