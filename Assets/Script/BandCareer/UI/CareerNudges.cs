using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json;
using UnityEngine;
using YARG.Core.Logging;

namespace BandCareer.Game.UI
{
    /// <summary>Something the band could do now, in words, and where to go to do it.</summary>
    public sealed class Nudge
    {
        public string Id, Text, ButtonKey;
        public Action<CareerMenu> Open;
    }

    /// <summary>
    /// "You could do this": one idea at a time, offered when days go by. The words, urgency and rest between showings are in
    /// StreamingAssets/BandCareer/nudges.json; what makes each one true is here. An entry with no rule here is never shown
    /// (the game doesn't have what it talks about yet). Reads the save and changes nothing in it.
    /// </summary>
    public static class CareerNudges
    {
        private sealed class Entry
        {
            public string Id, Urgency;
            public int CooldownWeeks;
            public List<string> Texts;
        }

        private sealed class File_
        {
            public List<Entry> Nudges;
        }

        private static List<Entry> _entries;
        private static CareerState State => CareerApp.State;

        private static List<Entry> Entries
        {
            get
            {
                if (_entries != null) return _entries;
                try
                {
                    string path = Path.Combine(Application.streamingAssetsPath, "BandCareer", "nudges.json");
                    _entries = JsonConvert.DeserializeObject<File_>(File.ReadAllText(path)).Nudges;
                }
                catch (Exception e)
                {
                    YargLogger.LogException(e, "Band Career: the nudges couldn't be read");
                }

                return _entries ??= new List<Entry>();
            }
        }

        /// <summary>The most pressing idea that's true today and hasn't been said lately, or null.</summary>
        public static Nudge Pick()
        {
            int today = State.Today.Day;
            var shown = CareerPlans.Nudged;
            // A save wound back keeps later days: those don't count.
            int Last(Entry e) => shown.TryGetValue(e.Id, out int day) && day <= today ? day : int.MinValue / 2;
            foreach (var entry in Entries.Where(e => today - Last(e) >= 7 * e.CooldownWeeks)
                         .OrderByDescending(e => e.Urgency == "high" ? 2 : e.Urgency == "medium" ? 1 : 0).ThenBy(Last))
            {
                if (!(Rule(entry.Id) is var (buttonKey, open, song, venue))) continue;
                var texts = entry.Texts.Where(t => Fills(t, "{song}", song) && Fills(t, "{venue}", venue)).ToList();
                if (texts.Count == 0) continue;
                string text = texts[today % texts.Count].Replace("{song}", song).Replace("{venue}", venue);
                if (text.Contains("{")) continue;
                return new Nudge { Id = entry.Id, Text = text, ButtonKey = buttonKey, Open = open };
            }

            return null;
        }

        /// <summary>It has been on screen: it rests for its weeks.</summary>
        public static void Said(Nudge nudge)
        {
            CareerPlans.Nudged[nudge.Id] = State.Today.Day;
            CareerPlans.Keep();
        }

        private static bool Fills(string text, string slot, string value) => value != null || !text.Contains(slot);

        /// <summary>Where to go and what to name, if the nudge is true now; else null.</summary>
        private static (string, Action<CareerMenu>, string, string)? Rule(string id)
        {
            var state = State;
            var today = state.Today;
            var tuning = CareerApp.World.Tuning;
            var next = state.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= today).OrderBy(b => b.Date).FirstOrDefault();
            var gigs = state.Gigs;
            var ready = state.Repertoire.Values.Where(e => RepertoireRules.IsMastered(e, tuning) && state.Recordings.All(r => r.SongKey != e.Song.Key)).ToList();
            int money = Math.Max(0, BandCareer.Sim.Money.Available(state));
            bool studioFree = !state.StudioSessions.Any(s => s != null && s.Last >= today);
            bool Affords(RepertoireEntry e) => CareerApp.Career.RecordingCost(state, e.Song.Key) <= money;
            bool Promoting(int releaseId) => state.Promotions.Any(p => p.ReleaseId == releaseId && (p.Start > today || CareerRecords.IsRunning(p)));

            (string, Action<CareerMenu>, string, string)? To(string button, Action<CareerMenu> open, string song = null, string venue = null) => (button, open, song, venue);
            var live = (Action<CareerMenu>) (h => h.GoTab(CareerTab.Live));
            var records = (Action<CareerMenu>) (h => h.GoTab(CareerTab.Records));
            var songs = (Action<CareerMenu>) (h => h.GoTab(CareerTab.Repertoire));

            switch (id)
            {
                case "empty-diary":
                    return next == null && gigs.Count > 0 ? To("NudgeGig", live) : null;
                case "gap-between-gigs":
                    return next != null && next.Date.DaysSince(today) > 42 ? To("NudgeGig", live) : null;
                case "quiet-single-promotion":
                {
                    var quiet = state.Recordings.Where(r => CareerRecords.IsOut(r) && today.DaysSince(r.ReleasedOn.Value) >= 21 && r.LastListens < 100
                                                            && !CareerRecords.Promotions(r).Any(CareerRecords.IsRunning))
                        .OrderByDescending(r => r.ReleasedOn).FirstOrDefault();
                    return quiet == null ? null : To("Promote", h => h.Go(new PromoteScreen(quiet.Id)), CareerRecords.Song(quiet).Title);
                }
                case "upcoming-release-promotion":
                {
                    var due = state.Releases.FirstOrDefault(r => r.Date.DaysSince(today) >= 7 && r.Date.DaysSince(today) <= 14 && !Promoting(r.Id));
                    if (due == null) return null;
                    return To("Promote", h => h.Go(CareerAlbums.IsAlbum(due) ? PromoteScreen.ForRecord(due.Id) : new PromoteScreen(due.ASide)), CareerMoney.Title(due));
                }
                case "record-ready-song":
                {
                    var one = ready.Where(Affords).OrderByDescending(e => e.MasteryPoints).FirstOrDefault();
                    return one != null && studioFree ? To("NudgeStudio", records, one.Song.Title) : null;
                }
                case "record-rehearsed-batch":
                    return ready.Count >= 4 && studioFree && ready.Any(Affords) ? To("NudgeStudio", records) : null;
                case "recording-without-release":
                {
                    var waiting = state.Recordings.FirstOrDefault(r => r.FirstReleaseId == null && r.ProjectId == null && today.DaysSince(r.RecordedOn) >= 14);
                    return waiting == null ? null : To("NudgeSong", h => h.Go(new SongPageScreen(waiting.Id)), CareerRecords.Song(waiting).Title);
                }
                case "nearly-mastered-song":
                {
                    int goal = tuning.Mastery.MasteredAt;
                    var close = state.Repertoire.Values.Where(e => e.MasteryPoints < goal && e.MasteryPoints >= 0.75 * goal)
                        .OrderByDescending(e => e.MasteryPoints).FirstOrDefault();
                    return close == null ? null : To("NudgeSongs", songs, close.Song.Title);
                }
                case "short-repertoire":
                    return next != null && CareerText.IsShort(state.Repertoire.Values.Sum(e => e.Song.LengthSeconds), CareerText.SetMinutes(next) * 60.0)
                        ? To("NudgeSongs", songs) : null;
                case "unused-rehearsed-song":
                {
                    if (next == null || gigs.Count == 0) return null;
                    var planned = CareerPlans.Set(next.Id).Select(s => s.SongKey).ToHashSet();
                    var fresh = state.Repertoire.Values.FirstOrDefault(e => RepertoireRules.IsMastered(e, tuning) && !e.Debuted && !planned.Contains(e.Song.Key));
                    return fresh == null ? null : To("NudgeSet", h => h.Go(new SetlistScreen(next)), fresh.Song.Title);
                }
                case "repeated-set":
                {
                    if (next == null || gigs.Count < 4) return null;
                    var last = gigs.Skip(gigs.Count - 4).Select(g => g.SongKeys.ToHashSet()).ToList();
                    bool same = last.All(s => s.SetEquals(last[0]));
                    return same && state.Repertoire.Keys.Any(k => !last[0].Contains(k)) ? To("NudgeSet", h => h.Go(new SetlistScreen(next))) : null;
                }
                case "rebook-after-good-gig":
                case "return-to-venue":
                {
                    bool recent = id == "rebook-after-good-gig";
                    foreach (var gig in gigs.AsEnumerable().Reverse())
                    {
                        int ago = today.DaysSince(gig.Date);
                        if (gig.CutShort || gig.Reaction < 0.15 || (recent ? ago < 7 || ago > 21 : ago < 84)) continue;
                        // Not if the band has been back since, or is due to.
                        if (gigs.Any(g => g.VenueId == gig.VenueId && g.Date > gig.Date) || state.Bookings.Any(b => b.VenueId == gig.VenueId && b.Status == BookingStatus.Booked && b.Date >= today)) continue;
                        var venue = CareerApp.World.City.Venue(gig.VenueId);
                        if (venue == null) continue;
                        return To("NudgeGig", h => h.ShowVenue(venue.Id), venue: venue.Name);
                    }

                    return null;
                }
                case "low-money-cheap-gigs":
                    return next == null && gigs.Count > 0 && money < 30 ? To("NudgeGig", live) : null;
                default:
                    return null;
            }
        }
    }
}
