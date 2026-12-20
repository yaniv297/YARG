using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    /// <summary>A festival (festivals.json, exported from the drafts by data-drafts/festivals/tools/export_festivals.py).</summary>
    public sealed class FestivalDef
    {
        public string Id;
        public string Name;
        public string Country;
        public string Region;
        /// <summary>The town or field it's in, for words.</summary>
        public string Place;
        public double Lat, Lon;
        /// <summary>The months it can fall in, 1..12.</summary>
        public List<int> Months = new List<int>();
        public int Days;
        public int DailyAttendance;
        public string Identity;
        public List<string> Vibes = new List<string>();
        /// <summary>The crowd's taste over the seven scenes. Fixed: festivals never change taste.</summary>
        public Dictionary<string, double> SceneMix = new Dictionary<string, double>();
        public List<FestivalStageDef> Stages = new List<FestivalStageDef>();
        /// <summary>Real artists who headlined it (keys): an affinity hint, never the lineup.</summary>
        public List<string> HeadlinerPool = new List<string>();
        /// <summary>Real artists who fit it lower down (keys).</summary>
        public List<string> FitPool = new List<string>();
        /// <summary>The years it ran, each [from, to], to 0 while it still runs. Empty: every year.</summary>
        public List<List<int>> Years = new List<List<int>>();

        /// <summary>Whether there's an edition this year.</summary>
        public bool Runs(int year) =>
            Years == null || Years.Count == 0 || Years.Any(r => r.Count > 0 && year >= r[0] && (r.Count < 2 || r[1] == 0 || year <= r[1]));

        /// <summary>The field itself, as a place on the map: travel to a festival goes here, not to the city it's near (set by World).</summary>
        [JsonIgnore] public CityDef Site;

        /// <summary>The nearest playable city (set by World): travel and the fans won go there.</summary>
        [JsonIgnore] public string CityId;

        public FestivalStageDef Stage(string id) => Stages.FirstOrDefault(s => s.Id == id);
    }

    public sealed class FestivalStageDef
    {
        public string Id;
        public string Name;
        /// <summary>main, second, specialist, tent, club or discovery.</summary>
        public string Kind;
        public int Capacity;

        /// <summary>The stage as a place to play (set by World).</summary>
        [JsonIgnore] public VenueDef Venue;

        /// <summary>Billing order of a stage kind: the main stage first, the discovery stage last.</summary>
        public static int Rank(string kind)
        {
            switch (kind)
            {
                case "main": return 0;
                case "second": return 1;
                case "specialist": return 2;
                case "tent": return 3;
                case "club": return 4;
                default: return 5;
            }
        }
    }

    public sealed class FestivalFile
    {
        public int Format;
        public List<FestivalDef> Festivals = new List<FestivalDef>();

        public static List<FestivalDef> Parse(string json) =>
            string.IsNullOrEmpty(json) ? new List<FestivalDef>() : JsonConvert.DeserializeObject<FestivalFile>(json)?.Festivals ?? new List<FestivalDef>();
    }
}
