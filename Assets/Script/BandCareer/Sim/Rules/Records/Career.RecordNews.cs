using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>A week's listens this many times the week before, and at least so many, is news.</summary>
        private const int JumpTimes = 3, JumpLeast = 200;

        /// <summary>
        /// Monday's news about the band's records: a song whose listens jumped, with what likely did it, and how a
        /// promotion went once it has had two weeks. Ids count down from their own places, so no other id moves.
        /// </summary>
        internal void RecordNews(CareerState s)
        {
            StatusNews(s);
            foreach (var rec in s.Recordings.Where(r => r.WeeklyListens.Count >= 2))
            {
                int now = rec.WeeklyListens[rec.WeeklyListens.Count - 1], was = rec.WeeklyListens[rec.WeeklyListens.Count - 2];
                if (now < JumpLeast || now < JumpTimes * was || !s.Repertoire.TryGetValue(rec.SongKey, out var entry)) continue;
                var paid = s.Promotions.Where(p => p.RecordingId == rec.Id && p.Start <= s.Today && s.Today.DaysSince(p.Start) < 14)
                    .OrderByDescending(p => p.Cost).FirstOrDefault();
                var moment = rec.Moments.LastOrDefault(m => s.Today.DaysSince(m.Date) < 8 && (m.Kind == RecordingMomentKind.RadioAdded || m.Kind == RecordingMomentKind.Spark));
                string why = paid != null ? "That's the " + ChannelName(paid.Kind) + " you paid for."
                    : moment?.Kind == RecordingMomentKind.RadioAdded ? "A station has started playing it."
                    : moment != null ? "Somebody passed it on, and it spread."
                    : "Word is getting round.";
                Post(s, "release", entry.Song.Title + " is taking off",
                    now.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " listens this week, up from "
                    + was.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + ". " + why,
                    recordingId: rec.Id, id: -(2000000 + rec.Id * 1000 + rec.WeeklyListens.Count));
            }

            foreach (var p in s.Promotions)
            {
                // Told once, the Monday after it ends. A push from before lengths were chosen is told after two weeks.
                int length = p.Weeks > 0 ? p.Weeks : 2, days = s.Today.DaysSince(p.Start);
                if (p.Start > s.Today || days < 7 * length || days >= 7 * length + 7) continue;
                List<int> weeks;
                string name;
                int? song = null;
                if (p.ReleaseId.HasValue)
                {
                    var release = s.Releases.FirstOrDefault(r => r.Id == p.ReleaseId.Value);
                    if (p.Weeks == 0 || release?.Album == null) continue;
                    weeks = release.Album.WeeklyListens;
                    name = release.Title;
                }
                else
                {
                    var rec = s.Recordings.FirstOrDefault(r => r.Id == p.RecordingId);
                    if (rec == null || !s.Repertoire.TryGetValue(rec.SongKey, out var entry)) continue;
                    weeks = rec.WeeklyListens;
                    name = entry.Song.Title;
                    song = rec.Id;
                }

                // One count a week: "since" of them have had the push in them. The weeks it ran are the first of those,
                // set against as many just before it.
                int since = (days + 6) / 7, first = weeks.Count - since;
                if (first < 0 || since < length) continue;
                int during = weeks.Skip(first).Take(length).Sum();
                int before = weeks.Skip(Math.Max(0, first - length)).Take(Math.Min(length, first)).Sum();
                string verdict = during >= 2 * before + 50 * length ? "Money well spent." : during > before + 10 * length ? "It helped a bit." : "It barely moved.";
                var culture = System.Globalization.CultureInfo.InvariantCulture;
                string span = p.Weeks == 0 ? "" : ", " + p.Start.Calendar.ToString("d MMM", culture) + " to " + p.Start.AddDays(7 * length).Calendar.ToString("d MMM", culture);
                string over = p.Weeks == 0 || length == 2 ? "its two weeks" : length == 1 ? "its week" : "those " + length + " weeks";
                string seen = "";
                if (p.Kind == PromotionKind.Video && World.Publications.Count > 0)
                {
                    var rng = Rng.For(s.Seed, "video-review", p.Id);
                    var pub = World.Publications[rng.Int(0, World.Publications.Count)];
                    string quote = ReviewQuotes.Pick(World, s, rng.NextULong(), "video",
                        verdict == "Money well spent." ? "rave" : verdict == "It helped a bit." ? "warm" : "mixed", null, name);
                    if (quote != null) seen = " " + pub.Name + " on the video: " + quote;
                }

                Post(s, "release", "How the push for " + name + " went",
                    "£" + p.Cost.ToString("N0", culture) + " on " + ChannelName(p.Kind) + span + ". " + during.ToString("N0", culture) + " listens in " + over
                    + (before > 0 ? ", against " + before.ToString("N0", culture) + " before. " : ". ") + verdict + seen,
                    recordingId: song, id: -(3000000 + p.Id));
            }
        }

        /// <summary>A new rung on the ladder of fans is told once. Its id is the rung's, so it never comes twice.</summary>
        private void StatusNews(CareerState s)
        {
            int rung = BandStatus.Rung(BandStatus.Fans(s)), id = -(4000000 + rung);
            if (rung <= 0 || s.Inbox.Any(m => m.Id <= id && m.Id > -5000000)) return;
            var next = rung + 1 < BandStatus.Ladder.Length ? BandStatus.Ladder[rung + 1] : default;
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            Post(s, "milestone", "You're a " + Called(BandStatus.Ladder[rung].Name) + " now",
                BandStatus.Ladder[rung].Fans.ToString("N0", culture) + " fans and counting."
                + (next.Name == null ? "" : " Next up: " + Called(next.Name) + ", at " + next.Fans.ToString("N0", culture) + "."), id: id);
        }

        private static string Called(string name) => name.ToLowerInvariant();

        private static string ChannelName(PromotionKind kind) =>
            kind == PromotionKind.Local ? "local push" : kind == PromotionKind.Press ? "music press"
            : kind == PromotionKind.Radio || kind == PromotionKind.RadioPitch ? "radio plugging"
            : kind == PromotionKind.National ? "national publicity" : kind == PromotionKind.Video ? "music video" : "campaign";
    }
}
