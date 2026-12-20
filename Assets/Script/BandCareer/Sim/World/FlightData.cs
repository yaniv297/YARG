using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Touring abroad, step three (2026-12-21): what flying costs, year by year (flights.json, researched by ChatGPT for Yaniv).
    /// Return fares from London per person by place; the band's instruments as luggage, van hire and fuel, gear hire for a show
    /// and a cheap room a night, by region ("america", "israel", "iceland"). All pounds at the time; after the last year the
    /// last figure carries on, before the first the first.
    /// </summary>
    public sealed class FlightData
    {
        public readonly HashSet<string> BigCities = new HashSet<string>();
        public readonly Dictionary<string, Dictionary<int, double>> Fares = new Dictionary<string, Dictionary<int, double>>();
        private readonly Dictionary<string, Dictionary<string, Dictionary<int, double>>> _byRegion = new Dictionary<string, Dictionary<string, Dictionary<int, double>>>();

        public static FlightData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var root = JObject.Parse(json);
            var d = new FlightData();
            foreach (var c in root["bigCities"] as JArray ?? new JArray()) d.BigCities.Add((string) c);
            foreach (var p in (root["flights"] as JObject ?? new JObject()).Properties())
                d.Fares[p.Name] = Years(p.Value["fares"]);
            foreach (var table in new[] { "luggage", "backline", "backlineBigCity", "rooms", "roomsBigCity" })
                foreach (var p in (root[table] as JObject ?? new JObject()).Properties())
                    d.Put(table, p.Name, Years(p.Value));
            foreach (var p in (root["vehicle"] as JObject ?? new JObject()).Properties())
            {
                d.Put("vanDay", p.Name, Years(p.Value["perDay"]));
                d.Put("fuelPerKm", p.Name, Years(p.Value["fuelPerKm"]));
            }

            return d;
        }

        private void Put(string table, string region, Dictionary<int, double> years)
        {
            if (!_byRegion.TryGetValue(table, out var t)) _byRegion[table] = t = new Dictionary<string, Dictionary<int, double>>();
            t[region] = years;
        }

        /// <summary>The numbers of a year table; other fields (notes) are skipped.</summary>
        private static Dictionary<int, double> Years(JToken t)
        {
            var result = new Dictionary<int, double>();
            if (t is JObject o)
                foreach (var p in o.Properties())
                    if (int.TryParse(p.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out int y) && (p.Value.Type == JTokenType.Integer || p.Value.Type == JTokenType.Float))
                        result[y] = (double) p.Value;
            return result;
        }

        /// <summary>A year's figure; the nearest year there is outside the table; 0 without one.</summary>
        public static double In(Dictionary<int, double> years, int year)
        {
            if (years == null || years.Count == 0) return 0;
            if (years.TryGetValue(year, out double v)) return v;
            int last = years.Keys.Max(), first = years.Keys.Min();
            return years[year > last ? last : first];
        }

        /// <summary>A region's figure for a year from one of the tables (luggage, backline, rooms, vanDay, fuelPerKm, and the BigCity ones).</summary>
        public double Get(string table, string region, int year) =>
            region != null && _byRegion.TryGetValue(table, out var t) && t.TryGetValue(region, out var years) ? In(years, year) : 0;

        public bool Has(string table, string region) => region != null && _byRegion.TryGetValue(table, out var t) && t.ContainsKey(region);
    }
}
