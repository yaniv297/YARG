using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// T133: whole careers with real money, one line of summary numbers per career (nothing kept after it), so hundreds fit in
    /// little memory and a run can be stopped and carried on: careers already in --out are skipped.
    ///   life --scenes indie,metal --strategies every18,q7-commercial --players excellent,average,careless --promos 0,0.05
    ///        --gigs weekly --years 5 --from 1 --seeds 5 --out life.tsv
    /// Players (SPIRIT 8): excellent = plays at 97%, picks its best-fitting songs, books what it can fill; average = 90%, songs from
    /// further down its library; careless = 78%, songs from much further down, books too big.
    /// </summary>
    static partial class CareerCmd
    {
        static int SongSkip;
        /// <summary>T133: the player learns 12 songs to start with and lets the band simulate every mastered song the rules allow (two a night played for real). False: 40 songs and every song played.</summary>
        static bool FewHands;
        static readonly int[] SongMarks = { 50, 100, 250, 500, 1000, 2000, 4000 };
        static Action<Player> EveryMonth;

        static readonly Dictionary<string, (double Pct, int Skip, string Booking)> PlayerKinds = new Dictionary<string, (double, int, string)>
        {
            ["excellent"] = (0.97, 0, "balanced"), ["average"] = (0.90, 80, "balanced"), ["careless"] = (0.78, 250, "ambitious"),
        };

        public static int Life(Rig rig, Dictionary<string, string> a)
        {
            var inv = CultureInfo.InvariantCulture;
            int years = a.Int("years", 5), from = a.Int("from", 1), seeds = a.Int("seeds", 2);
            string path = a.Get("out", "life.tsv");
            Override(rig.World, a.Get("set", ""));
            var kinds = new[] { LedgerKinds.GigFee, LedgerKinds.GigCosts, LedgerKinds.Merch, LedgerKinds.Recording, LedgerKinds.Promotion, LedgerKinds.Streaming, LedgerKinds.DirectSales, LedgerKinds.DayJobs };
            var head = new List<string> { "scene", "strategy", "player", "promo", "recpromo", "gigs", "hands", "seed" };
            for (int y = 1; y <= years; y++) head.AddRange(new[] { "fans" + y, "everywhere" + y, "funds" + y, "bigcrowd" + y, "ngigs" + y, "plays" + y });
            for (int y = 1; y <= years; y++) head.AddRange(kinds.Select(k => k.Replace(' ', '_') + y));
            head.AddRange(new[] { "minavail", "brokemonths", "singles", "eps", "albums", "peakweek", "bestsong", "totalplays", "home", "basic", "pro", "showpromo", "recordpromo", "promogigs", "selfgigs", "biggestcap", "reaction", "m_single", "m_record", "m_basic", "m_pro", "m_jobs", "firstalbum", "alb1y1", "alb1y2", "alb1y3", "bestalbum", "oldplays", "fansdevoted", "awayfans", "cancelled", "songsplayed", "gigplayed", "rehearsed", "takes" });
            foreach (int n in SongMarks) head.AddRange(new[] { "week@" + n, "releases@" + n, "bestweek@" + n, "gigs@" + n, "fans@" + n, "everywhere@" + n, "funds@" + n });
            head.AddRange(new[] { "error", "secs" });
            var done = new HashSet<string>();
            if (File.Exists(path)) foreach (var l in File.ReadLines(path).Skip(1)) done.Add(string.Join("|", l.Split('\t').Take(8)));
            else File.WriteAllText(path, string.Join("\t", head) + "\n");

            foreach (int seed in Enumerable.Range(from, seeds))
            foreach (var gigs in a.Get("gigs", "weekly").Split(','))
            foreach (var hands in a.Get("hands", "all").Split(','))
            foreach (var who in a.Get("players", "excellent,average,careless").Split(','))
            foreach (var promo in a.Get("promos", "0.05").Split(','))
            foreach (var rp in a.Get("recpromos", "0.2").Split(','))
            foreach (var st in ExpandStrategies(a.Get("strategies", "every18")))
            foreach (var sc in a.Get("scenes", "indie").Split(','))
            {
                var id = new[] { sc, st, who, promo, rp, gigs, hands, seed.ToString(inv) };
                if (done.Contains(string.Join("|", id))) continue;
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var k = PlayerKinds[who];
                SongSkip = k.Skip;
                FewHands = hands == "few";
                BookingStyle = k.Booking;
                GigPattern = gigs;
                Player.DefShowPromo = double.Parse(promo, inv);
                // 0.1 = the usual spread; 0.1:radio (local, press, national, noradio) = that channel; 0.1:smart = strategic, shows too
                var how = rp.Split(':');
                Player.DefRecordPromo = double.Parse(how[0], inv);
                Player.DefSmart = how.Length > 1 && how[1] == "smart";
                Player.DefChannel = how.Length > 1 && !Player.DefSmart ? how[1] : "sensible";
                var at = new string[SongMarks.Length];
                Player.DefProShare = 0.25;
                int[] fans = new int[years + 1], all = new int[years + 1], funds = new int[years + 1];
                int min = int.MaxValue;
                var broke = new HashSet<int>();
                void Look(Player q)
                {
                    int y = Math.Min(years, q.S.Today.Day / 364);
                    // the last look inside a year stands for its end
                    int slot = Math.Min(years, y + 1);
                    fans[slot] = q.Fans;
                    all[slot] = (int) q.S.Fans.Values.Sum(f => (double) f.Everywhere);
                    funds[slot] = q.S.Funds;
                    for (int i = 0; i < SongMarks.Length; i++) if (at[i] == null && q.SongsPlayed >= SongMarks[i]) at[i] = $"{q.S.Today.Day / 7}\t{q.S.Releases.Count(r => r.Date <= q.S.Today)}\t{q.S.Recordings.Select(r => r.PeakListens).DefaultIfEmpty(0).Max()}\t{q.S.Gigs.Count}\t{q.Fans}\t{all[slot]}\t{q.S.Funds}";
                    int av = Money.Available(q.S);
                    min = Math.Min(min, av);
                    if (av < 30) broke.Add(q.S.Today.Day / 30);
                }

                string error = "";
                Player p = null;
                EveryMonth = q => { p = q; Look(q); };
                try { p = Play(rig, sc, st, seed, years, k.Pct).P; Look(p); fans[years] = p.Fans; }
                catch (Exception e) { error = (e.InnerException ?? e).Message.Replace('\t', ' ').Replace('\n', ' '); }
                var row = new List<string>(id);
                var s = p.S;
                var cap = s.Gigs.Select(g => g.Capacity).DefaultIfEmpty(0).Max();
                for (int y = 1; y <= years; y++)
                {
                    var gs = s.Gigs.Where(g => YearOf(s, g.Date) == y).ToList();
                    long plays = 0;
                    foreach (var r in s.Recordings.Where(r => r.ReleasedOn.HasValue))
                        for (int w = 0; w < r.WeeklyListens.Count; w++)
                            if ((r.ReleasedOn.Value.DaysSince(s.StartedOn) + 7 * w) / 364 + 1 == y) plays += (long) r.WeeklyListens[w];
                    row.AddRange(new[] { fans[y].ToString(inv), all[y].ToString(inv), funds[y].ToString(inv), gs.Select(g => g.Attendance).DefaultIfEmpty(0).Max().ToString(inv), gs.Count.ToString(inv), plays.ToString(inv) });
                }

                for (int y = 1; y <= years; y++) row.AddRange(kinds.Select(x => s.Ledger.Where(e => e.Kind == x && YearOf(s, e.Date) == y).Sum(e => e.Amount).ToString(inv)));
                var heard = s.Recordings.Where(r => r.WeeklyListens.Count > 0).ToList();
                row.AddRange(new[]
                {
                    min.ToString(inv), broke.Count.ToString(inv), s.Releases.Count(r => r.Kind == ReleaseKind.Single).ToString(inv), s.Releases.Count(r => r.Kind == ReleaseKind.EP).ToString(inv),
                    s.Releases.Count(r => r.Kind == ReleaseKind.Album).ToString(inv), heard.Select(r => (double) r.WeeklyListens.Max()).DefaultIfEmpty(0).Max().ToString("0", inv),
                    heard.Select(r => r.WeeklyListens.Sum(v => (double) v)).DefaultIfEmpty(0).Max().ToString("0", inv), heard.Sum(r => r.WeeklyListens.Sum(v => (double) v)).ToString("0", inv),
                    s.Recordings.Count(r => r.Studio == StudioLevel.Home).ToString(inv), s.Recordings.Count(r => r.Studio == StudioLevel.Basic).ToString(inv), s.Recordings.Count(r => r.Studio == StudioLevel.Professional).ToString(inv),
                    p.PromoSpent.ToString(inv), p.RecordPromoSpent.ToString(inv), p.PromoterGigs.ToString(inv), p.SelfGigs.ToString(inv), cap.ToString(inv), s.Gigs.Select(g => g.Reaction).DefaultIfEmpty(0).Average().ToString("0.000", inv), error, clock.Elapsed.TotalSeconds.ToString("0", inv),
                });
                row.InsertRange(row.Count - 2, Extra(s, years).Select(v => v.ToString("0", inv)).Concat(new[] { p.SongsPlayed, p.ByTag("gig"), p.ByTag("rehearse"), p.ByTag("studio") }.Select(v => v.ToString(inv))).Concat(at.SelectMany(x => (x ?? "-1\t-1\t-1\t-1\t-1\t-1\t-1").Split('\t'))));
                File.AppendAllText(path, string.Join("\t", row) + "\n");
                p = null;
                EveryMonth = null;
                GC.Collect();
            }

            return 0;
        }

        /// <summary>Milestone weeks (-1 = never), the first album's plays in its first three years, the best album's lifetime plays, last-year plays of songs over three years old, and who the fans are.</summary>
        static IEnumerable<double> Extra(CareerState s, int years)
        {
            var news = s.Inbox.Where(m => m.Kind == "money").OrderBy(m => m.Date).ToList();
            for (int i = 0; i < 5; i++)
            {
                var kind = new[] { MilestoneKinds.Single, MilestoneKinds.Record, MilestoneKinds.BasicAlbum, MilestoneKinds.ProAlbum, MilestoneKinds.BeatsJobs }[i];
                int at = s.Milestones.IndexOf(kind);
                yield return at < 0 || at >= news.Count ? -1 : news[at].Date.DaysSince(s.StartedOn) / 7;
            }

            var albums = s.Releases.Where(r => r.Kind == ReleaseKind.Album && r.Date <= s.Today).OrderBy(r => r.Date).ToList();
            yield return albums.Count == 0 ? -1 : albums[0].Date.DaysSince(s.StartedOn) / 7;
            double Plays(Release rel, int fromWeek, int toWeek) => rel.Tracks.Select(id => s.Recordings.First(r => r.Id == id)).Where(r => r.ReleasedOn.HasValue).Sum(r =>
            {
                int shift = rel.Date.DaysSince(r.ReleasedOn.Value) / 7; // an advance single was out before the album
                double sum = 0;
                for (int w = 0; w < r.WeeklyListens.Count; w++) if (w - shift >= fromWeek && w - shift < toWeek) sum += r.WeeklyListens[w];
                return sum;
            });
            for (int y = 0; y < 3; y++) yield return albums.Count == 0 || s.Today.DaysSince(albums[0].Date) < (y + 1) * 364 ? -1 : Plays(albums[0], y * 52, y * 52 + 52);
            yield return albums.Select(a => Plays(a, -1000, 100000)).DefaultIfEmpty(0).Max();
            yield return s.Recordings.Where(r => r.ReleasedOn.HasValue && s.Today.DaysSince(r.ReleasedOn.Value) > 3 * 364).Sum(r => r.WeeklyListens.Skip(Math.Max(0, r.WeeklyListens.Count - 52)).Sum(v => (double) v));
            yield return s.Fans.Values.Sum(f => (double) f.Devoted);
            yield return s.Fans.Values.Sum(f => (double) f.Everywhere) - s.Fans.Values.Sum(f => (double) f.Total);
            yield return s.Bookings.Count(b => b.Status == BookingStatus.Cancelled);
        }
    }
}
