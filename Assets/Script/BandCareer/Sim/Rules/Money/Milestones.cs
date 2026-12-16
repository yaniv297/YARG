using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>MONEY T132: what one release cost the band and what it has made.</summary>
    public sealed class ReleaseMoney
    {
        /// <summary>Pounds the band itself paid: every take of its recordings, and every campaign for it or its songs.</summary>
        public int Recording, Promotion;
        /// <summary>Pounds paid in so far.</summary>
        public int Streaming, Sales;
        public int Cost => Recording + Promotion;
        public int Earned => Streaming + Sales;
        public int Net => Earned - Cost;
    }

    /// <summary>MONEY T132: one calendar month. In and out add up to the ledger.</summary>
    public sealed class MoneyMonth
    {
        public int Year, Month;
        /// <summary>Pounds by LedgerKinds, biggest first. Out is positive.</summary>
        public List<KeyValuePair<string, int>> In = new List<KeyValuePair<string, int>>(), Out = new List<KeyValuePair<string, int>>();
        public int Opening, Closing;
        public int Net => Closing - Opening;
    }

    public static class MilestoneKinds
    {
        public const string Single = "single", Record = "record", BasicAlbum = "basic album", ProAlbum = "pro album", BeatsJobs = "beats jobs";
    }

    /// <summary>MONEY T132: the first time the band's money grows up a little, said once in the inbox. At most one a week.</summary>
    internal static class Milestones
    {
        public static void Week(World world, CareerState s)
        {
            var t = world.Tuning.Money;
            foreach (var kind in new[] { MilestoneKinds.Single, MilestoneKinds.Record, MilestoneKinds.BasicAlbum, MilestoneKinds.ProAlbum, MilestoneKinds.BeatsJobs })
            {
                if (s.Milestones.Contains(kind) || !Reached(t, s, kind, out var rel)) continue;
                s.Milestones.Add(kind);
                Tell(s, kind, rel);
                return;
            }
        }

        private static bool Reached(MoneyTuning t, CareerState s, string kind, out Release rel)
        {
            rel = null;
            switch (kind)
            {
                case MilestoneKinds.Single:
                case MilestoneKinds.Record:
                    rel = s.Releases.Where(r => r.Date <= s.Today && (r.Kind == ReleaseKind.Single) == (kind == MilestoneKinds.Single) && r.Income != null && r.Income.Total > 0)
                        .OrderBy(r => r.Date).ThenBy(r => r.Id).FirstOrDefault(r =>
                        {
                            var m = Of(s, r);
                            return m.Cost > 0 && m.Net >= 0;
                        });
                    return rel != null;
                case MilestoneKinds.BasicAlbum: return Money.CatalogueIncome(s) >= t.AlbumSongs * t.StudioPricePerSong[StudioMoney.Index(StudioLevel.Basic)];
                case MilestoneKinds.ProAlbum: return Money.CatalogueIncome(s) >= t.AlbumSongs * t.StudioPricePerSong[StudioMoney.Index(StudioLevel.Professional)];
                default: return t.DayJobsPerWeek > 0 && Music(s) >= t.BeatsJobsBy * 52 * t.DayJobsPerWeek;
            }
        }

        /// <summary>A year of the band's own money from music: gigs after their costs, merch, records. Making and promoting records is what it's for, so that isn't taken off.</summary>
        private static int Music(CareerState s) =>
            s.Ledger.Where(e => s.Today.DaysSince(e.Date) < 365 && (e.Kind == LedgerKinds.GigFee || e.Kind == LedgerKinds.GigCosts || e.Kind == LedgerKinds.Cancellation || e.Kind == LedgerKinds.Merch
                || e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales || e.Kind == LedgerKinds.Event)).Sum(e => e.Amount);

        public static ReleaseMoney Of(CareerState s, Release rel)
        {
            var songs = new HashSet<int>(s.Recordings.Where(r => r.FirstReleaseId == rel.Id).Select(r => r.Id));
            bool Its(LedgerEntry e) => e.ReleaseId == rel.Id || (e.RecordingId.HasValue && songs.Contains(e.RecordingId.Value));
            return new ReleaseMoney
            {
                Recording = -s.Ledger.Where(e => e.Kind == LedgerKinds.Recording && Its(e)).Sum(e => e.Amount),
                Promotion = -s.Ledger.Where(e => e.Kind == LedgerKinds.Promotion && Its(e)).Sum(e => e.Amount),
                Streaming = rel.Income?.Streaming ?? 0,
                Sales = rel.Income?.Sales ?? 0,
            };
        }

        private static void Tell(CareerState s, string kind, Release rel)
        {
            var (titles, bodies) = kind == MilestoneKinds.Single ? (MoneyWordTemplates.SingleTitle, MoneyWordTemplates.SingleBody)
                : kind == MilestoneKinds.Record ? (MoneyWordTemplates.RecordTitle, MoneyWordTemplates.RecordBody)
                : kind == MilestoneKinds.BasicAlbum ? (MoneyWordTemplates.BasicTitle, MoneyWordTemplates.BasicBody)
                : kind == MilestoneKinds.ProAlbum ? (MoneyWordTemplates.ProTitle, MoneyWordTemplates.ProBody)
                : (MoneyWordTemplates.JobsTitle, MoneyWordTemplates.JobsBody);
            var rng = Rng.For(s.Seed, "words", "money", kind);
            string name = rel == null ? "" : rel.Title ?? SongTitle(s, rel);
            s.Inbox.Add(new Message
            {
                // Money news has its own ids, below zero: the shared counter (and everything drawn from its ids) never notices it.
                Id = -s.TakeMoneyId(), Date = s.Today, Kind = "money", ReleaseId = rel != null && rel.Kind != ReleaseKind.Single ? rel.Id : (int?) null,
                RecordingId = rel != null && rel.Kind == ReleaseKind.Single ? rel.ASide : (int?) null,
                Title = titles[rng.Int(0, titles.Length)].Replace("{title}", name), Body = bodies[rng.Int(0, bodies.Length)].Replace("{title}", name),
            });
        }

        private static string SongTitle(CareerState s, Release rel)
        {
            var key = s.Recordings.FirstOrDefault(r => r.Id == rel.ASide)?.SongKey;
            return key != null && s.Repertoire.TryGetValue(key, out var e) ? e.Song.Title : "The single";
        }
    }

    public sealed partial class Career
    {
        /// <summary>MONEY T132: what this release cost the band and what it has made so far.</summary>
        public ReleaseMoney ReleaseMoney(CareerState state, int releaseId) =>
            Milestones.Of(state, state.Releases.FirstOrDefault(r => r.Id == releaseId) ?? throw new ArgumentException("unknown release", nameof(releaseId)));

        /// <summary>MONEY T132: every month so far, the current one last. What's reserved is state.Commitments.</summary>
        public List<MoneyMonth> MoneyHistory(CareerState state)
        {
            var months = new List<MoneyMonth>();
            int funds = 0;
            foreach (var g in state.Ledger.GroupBy(e => (e.Date.Calendar.Year, e.Date.Calendar.Month)).OrderBy(g => g.Key))
            {
                List<KeyValuePair<string, int>> Side(int sign) => g.Where(e => Math.Sign(e.Amount) == sign).GroupBy(e => e.Kind)
                    .Select(k => new KeyValuePair<string, int>(k.Key, sign * k.Sum(e => e.Amount))).OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal).ToList();
                var m = new MoneyMonth { Year = g.Key.Year, Month = g.Key.Month, Opening = funds, In = Side(1), Out = Side(-1) };
                funds += g.Sum(e => e.Amount);
                m.Closing = funds;
                months.Add(m);
            }

            return months;
        }
    }
}
