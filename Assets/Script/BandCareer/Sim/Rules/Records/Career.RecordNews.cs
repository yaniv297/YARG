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

            foreach (var p in s.Promotions.Where(p => p.RecordingId != 0 && !p.ReleaseId.HasValue && p.Start <= s.Today
                                                      && s.Today.DaysSince(p.Start) >= 14 && s.Today.DaysSince(p.Start) < 21))
            {
                var rec = s.Recordings.FirstOrDefault(r => r.Id == p.RecordingId);
                if (rec == null || !s.Repertoire.TryGetValue(rec.SongKey, out var entry)) continue;
                // One count a week: "since" of them have had the push in them. The two weeks are the first two of those,
                // set against the two just before it, however late in the fortnight the news is.
                var weeks = rec.WeeklyListens;
                int since = (s.Today.DaysSince(p.Start) + 6) / 7, first = weeks.Count - since;
                if (first < 0 || since < 2) continue;
                int during = weeks[first] + weeks[first + 1], before = (first >= 1 ? weeks[first - 1] : 0) + (first >= 2 ? weeks[first - 2] : 0);
                string verdict = during >= 2 * before + 100 ? "Money well spent." : during > before + 20 ? "It helped a bit." : "It barely moved.";
                var culture = System.Globalization.CultureInfo.InvariantCulture;
                Post(s, "release", "How the push for " + entry.Song.Title + " went",
                    "£" + p.Cost.ToString("N0", culture) + " on " + ChannelName(p.Kind) + ". " + during.ToString("N0", culture) + " listens in its two weeks"
                    + (before > 0 ? ", against " + before.ToString("N0", culture) + " before. " : ". ") + verdict,
                    recordingId: rec.Id, id: -(3000000 + p.Id));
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
