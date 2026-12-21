using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json;
using YARG.Core.Logging;
using YARG.Helpers;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// What the player has planned and the rules don't know about yet: sets for gigs still to play, and songs still to record
    /// for a record. It's kept in a small file of its own for each band, so closing the game doesn't lose it. The career
    /// itself never depends on it: without the file there are just no plans.
    /// </summary>
    public static class CareerPlans
    {
        private sealed class Plans
        {
            /// <summary>Booking id -> the set for it.</summary>
            public Dictionary<int, List<SlotPlan>> Sets = new Dictionary<int, List<SlotPlan>>();
            /// <summary>Project id -> song keys.</summary>
            public Dictionary<int, List<string>> ToRecord = new Dictionary<int, List<string>>();
            /// <summary>Nudge id -> the day it was last shown.</summary>
            public Dictionary<string, int> Nudged = new Dictionary<string, int>();
            /// <summary>Tour id -> the tour's main set.</summary>
            public Dictionary<int, List<SlotPlan>> TourSets = new Dictionary<int, List<SlotPlan>>();
            /// <summary>Tour id -> the songs in its set that take turns.</summary>
            public Dictionary<int, List<string>> TourTurns = new Dictionary<int, List<string>>();
        }

        private static Plans _plans;
        private static string _band, _written;

        /// <summary>The set for a gig, to be changed in place. Empty until something's been added.</summary>
        public static List<SlotPlan> Set(int bookingId) => For(Current.Sets, bookingId);

        /// <summary>The songs still to record for a record in the works, to be changed in place.</summary>
        public static List<string> ToRecord(int projectId) => For(Current.ToRecord, projectId);

        /// <summary>A tour's main set, to be changed in place. Empty until something's been added.</summary>
        public static List<SlotPlan> TourSet(int tourId) => For(Current.TourSets, tourId);

        /// <summary>The songs in a tour's set that take turns, to be changed in place.</summary>
        public static List<string> TourTurns(int tourId) => For(Current.TourTurns, tourId);

        /// <summary>When each nudge was last shown, to be changed in place.</summary>
        public static Dictionary<string, int> Nudged => Current.Nudged;

        private static List<T> For<T>(Dictionary<int, List<T>> all, int id)
        {
            if (!all.TryGetValue(id, out var list)) all[id] = list = new List<T>();
            return list;
        }

        private static Plans Current
        {
            get
            {
                if (_plans == null || _band != CareerApp.Save.Path) Read();
                return _plans;
            }
        }

        private static string PathOf(string band) =>
            Path.Combine(PathHelper.PersistentDataPath, "bandcareer", "plans", Path.GetFileNameWithoutExtension(band) + ".json");

        private static void Read()
        {
            _band = CareerApp.Save.Path;
            _plans = null;
            _written = null;
            try
            {
                string path = PathOf(_band);
                if (File.Exists(path)) _plans = JsonConvert.DeserializeObject<Plans>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the plans for a band couldn't be read");
            }

            _plans ??= new Plans();
            _plans.Sets ??= new Dictionary<int, List<SlotPlan>>();
            _plans.ToRecord ??= new Dictionary<int, List<string>>();
            _plans.Nudged ??= new Dictionary<string, int>();
            _plans.TourSets ??= new Dictionary<int, List<SlotPlan>>();
            _plans.TourTurns ??= new Dictionary<int, List<string>>();
            // Only songs the band still plays: everything that uses a set counts on it.
            var songs = CareerApp.State.Repertoire;
            foreach (int id in _plans.Sets.Keys.ToList())
                _plans.Sets[id] = (_plans.Sets[id] ?? new List<SlotPlan>()).Where(s => s?.SongKey != null && songs.ContainsKey(s.SongKey)).ToList();
            foreach (int id in _plans.TourSets.Keys.ToList())
                _plans.TourSets[id] = (_plans.TourSets[id] ?? new List<SlotPlan>()).Where(s => s?.SongKey != null && songs.ContainsKey(s.SongKey)).ToList();
            foreach (int id in _plans.ToRecord.Keys.ToList())
                _plans.ToRecord[id] = (_plans.ToRecord[id] ?? new List<string>()).Where(k => k != null && songs.ContainsKey(k)).ToList();
        }

        /// <summary>Writes the plans down if they've changed. Plans for gigs that are over and records that are done go.</summary>
        public static void Keep()
        {
            if (_plans == null || CareerApp.Save == null || _band != CareerApp.Save.Path) return;
            var state = CareerApp.State;
            var booked = new HashSet<int>(state.Bookings.Where(b => b.Status == BookingStatus.Booked).Select(b => b.Id));
            var works = new HashSet<int>(state.Projects.Where(CareerAlbums.InTheWorks).Select(p => p.Id));
            var touring = new HashSet<int>(state.Bookings.Where(b => b.Status == BookingStatus.Booked && b.TourId.HasValue).Select(b => b.TourId.Value));
            var kept = new Plans
            {
                Sets = _plans.Sets.Where(x => x.Value.Count > 0 && booked.Contains(x.Key)).ToDictionary(x => x.Key, x => x.Value),
                ToRecord = _plans.ToRecord.Where(x => x.Value.Count > 0 && works.Contains(x.Key)).ToDictionary(x => x.Key, x => x.Value),
                Nudged = _plans.Nudged,
                TourSets = _plans.TourSets.Where(x => x.Value.Count > 0 && touring.Contains(x.Key)).ToDictionary(x => x.Key, x => x.Value),
                TourTurns = _plans.TourTurns.Where(x => x.Value.Count > 0 && touring.Contains(x.Key)).ToDictionary(x => x.Key, x => x.Value),
            };
            string text = JsonConvert.SerializeObject(kept);
            if (text == _written) return;
            _written = text;
            try
            {
                string path = PathOf(_band);
                if (kept.Sets.Count == 0 && kept.ToRecord.Count == 0 && kept.Nudged.Count == 0 && kept.TourSets.Count == 0 && !File.Exists(path)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path + ".tmp", text);
                if (File.Exists(path)) File.Delete(path);
                File.Move(path + ".tmp", path);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the plans for a band couldn't be written down");
            }
        }

        /// <summary>The band is closing: its plans are written down and forgotten.</summary>
        public static void Close()
        {
            Keep();
            _plans = null;
        }
    }
}
