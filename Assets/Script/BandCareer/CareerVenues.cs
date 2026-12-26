using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Game.UI;
using BandCareer.Sim;
using Newtonsoft.Json;
using UnityEngine;
using YARG.Core.Logging;

namespace BandCareer.Game
{
    /// <summary>
    /// Picks one of the generated Band Career venues (StreamingAssets/BandCareer/venues/catalog.json, made by
    /// Assets/Editor/BandCareerVenues) for a booking, by the venue's size and kind of music. The same venue always gets
    /// the same room. <see cref="File"/> is null when there is no catalogue or no fit; the gig then keeps
    /// <see cref="CareerGig.Look"/> as before.
    /// </summary>
    public static class CareerVenues
    {
        private sealed class Entry
        {
            [JsonProperty("file")] public string FileName;
            [JsonProperty("capacityMin")] public int CapMin;
            [JsonProperty("capacityMax")] public int CapMax;
            [JsonProperty("scenes")] public string[] Scenes = Array.Empty<string>();
            [JsonProperty("festival")] public bool Festival;
            [JsonProperty("preview")] public string Preview;
            [JsonProperty("places")] public string[] Places = Array.Empty<string>();   // venue ids (city json) this room was made for
        }

        private sealed class Catalogue
        {
            [JsonProperty("venues")] public List<Entry> Venues = new List<Entry>();
        }

        private static string Folder => Path.Combine(Application.streamingAssetsPath, "BandCareer", "venues");
        private static List<Entry> _entries;

        /// <summary>Full path of the .yarground for the gig being started, or null.</summary>
        public static string File { get; private set; }

        /// <summary>Name of the booked place, written on the venue's CareerSign at load (CareerVenueDresser), or null.</summary>
        public static string VenueName { get; private set; }

        /// <summary>Called when a gig starts. Never throws: a missing or broken catalogue just means no local venue.</summary>
        public static void Choose(Booking booking)
        {
            File = null;
            VenueName = null;
            try
            {
                if (booking == null) return;
                var def = Place(booking);
                if (def == null) return;
                var entry = Pick(def, booking.VenueId == null);
                if (entry == null) return;
                string path = Path.Combine(Folder, entry.FileName);
                if (System.IO.File.Exists(path)) File = path;
                VenueName = def.Name;
            }
            catch (Exception e)
            {
                YargLogger.LogWarning($"Band Career venue choice failed: {e.Message}");
            }
        }

        /// <summary>The place a booking is at: a venue, or a special date's place.</summary>
        private static VenueDef Place(Booking booking)
        {
            var city = CareerApp.World?.City;
            if (city == null || booking == null) return null;
            return booking.VenueId != null
                ? city.Find(booking.VenueId)
                : booking.Special?.PlaceId != null ? city.Places?.FirstOrDefault(v => v.Id == booking.Special.PlaceId) : null;
        }

        private static Entry Pick(VenueDef def, bool special) =>
            Pick(def.Id, def.Capacity, def.Scenes, festival: def.FestivalId != null || (special && def.Capacity >= 2000));

        /// <summary>
        /// The picture of the room a booking will be played in: the same one the gig loads. Null when there isn't one.
        /// For the screens; it never throws.
        /// </summary>
        public static string Preview(Booking booking)
        {
            try
            {
                var def = Place(booking);
                return def == null ? null : Preview(Pick(def, booking.VenueId == null));
            }
            catch (Exception e)
            {
                YargLogger.LogWarning($"Band Career venue picture failed: {e.Message}");
                return null;
            }
        }

        /// <summary>The picture of the room a venue's gigs are played in, or null.</summary>
        public static string Preview(VenueDef def)
        {
            try
            {
                return def == null ? null : Preview(Pick(def, false));
            }
            catch (Exception e)
            {
                YargLogger.LogWarning($"Band Career venue picture failed: {e.Message}");
                return null;
            }
        }

        private static string Preview(Entry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.Preview) || Path.GetFileName(entry.Preview) != entry.Preview) return null;
            string path = Path.Combine(Folder, entry.Preview);
            return System.IO.File.Exists(path) ? path : null;
        }

        private static Entry Pick(string id, int capacity, Dictionary<string, double> scenes, bool festival)
        {
            var all = Load().Where(e => e.Festival == festival).ToList();
            if (all.Count == 0) return null;
            // A room made for this very venue wins. Otherwise best fit: capacity inside the room's range first, then the share of the venue's music it suits;
            // ties broken by a stable hash of the venue id, so one venue always looks the same.
            int seed = id.Aggregate(17, (h, ch) => unchecked(h * 31 + ch));
            return all
                .Select((e, i) => (e, score: (e.Places != null && e.Places.Contains(id) ? 10 : 0) + SizeFit(e, capacity) + 0.5 * SceneFit(e, scenes), tie: unchecked((uint) (seed * 7919 + i * 104729)) % 1000))
                .OrderByDescending(x => x.score).ThenBy(x => x.tie)
                .Select(x => x.e).First();
        }

        /// <summary>1 inside the room's range, falling off with how many times too big or small it is.</summary>
        private static double SizeFit(Entry e, int capacity)
        {
            if (capacity >= e.CapMin && capacity <= e.CapMax) return 1;
            double ratio = capacity < e.CapMin ? (double) e.CapMin / Math.Max(1, capacity) : (double) capacity / Math.Max(1, e.CapMax);
            return 1 - Math.Log(ratio, 2);
        }

        private static double SceneFit(Entry e, Dictionary<string, double> scenes) =>
            scenes == null || scenes.Count == 0 ? 0.5 : scenes.Where(kv => e.Scenes.Contains(kv.Key)).Sum(kv => kv.Value);

        private static List<Entry> Load()
        {
            if (_entries != null) return _entries;
            _entries = new List<Entry>();
            string path = Path.Combine(Folder, "catalog.json");
            if (!System.IO.File.Exists(path)) return _entries;
            _entries = JsonConvert.DeserializeObject<Catalogue>(System.IO.File.ReadAllText(path))?.Venues?
                .Where(e => !string.IsNullOrEmpty(e.FileName)).ToList() ?? new List<Entry>();
            return _entries;
        }
    }
}
