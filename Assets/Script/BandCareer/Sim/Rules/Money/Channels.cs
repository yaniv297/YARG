using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>MONEY T131: promotion channels for records, at any budget. They buy exposure: who hears it, never who likes it.</summary>
    public static class Channels
    {
        public static bool Is(PromotionKind k) => k == PromotionKind.Local || k == PromotionKind.Press || k == PromotionKind.Radio || k == PromotionKind.National;

        /// <summary>The lengths a push can be bought for. T174: up to six months.</summary>
        public static readonly int[] Lengths = { 1, 2, 4, 8, 13, 26 };

        /// <summary>
        /// What a length costs, as a multiple of one week: longer is a little cheaper a week. T174: a long campaign also tires
        /// its own audience after its first month (Own), so it is the easy way to keep a record pushed, not a cheaper one.
        /// </summary>
        public static double LengthPrice(int weeks) => weeks >= 26 ? 17 : weeks >= 13 ? 9.2 : weeks >= 8 ? 6 : weeks >= 4 ? 3.2 : weeks >= 2 ? 1.8 : 1;

        /// <summary>
        /// T174: pounds a long campaign has already spent on the same people by this week: its paid weeks after the fourth.
        /// The first month is fresh, as a short push always was.
        /// </summary>
        public static double Own(Promotion p, int week) => Is(p.Kind) ? Weekly(p) * Math.Max(0, Math.Min(week, p.Weeks - 1) - 3) : 0;

        /// <summary>T174: the weeks a promotion keeps working: what was paid for, then the usual fade.</summary>
        public static bool Over(ReleaseTuning t, Promotion p, int week) => week >= t.PromotionWeeks + Math.Max(0, p.Weeks - 1);

        /// <summary>T174: whether a push is multinational. Local promotion never is.</summary>
        public static bool Abroad(Promotion p) => p.Abroad && p.Kind != PromotionKind.Local;

        /// <summary>A week's worth of what was paid: a channel push holds this strength for as long as it was bought.</summary>
        public static double Weekly(Promotion p) => p.Cost / LengthPrice(p.Weeks);

        /// <summary>Weeks of fading so far: none while it's still being paid for.</summary>
        public static int Faded(Promotion p, int week) => Is(p.Kind) ? Math.Max(0, week - Math.Max(0, p.Weeks - 1)) : week;

        /// <summary>People a campaign reaches in its first week. <paramref name="recent"/> = pounds lately spent in the same channel.</summary>
        /// <remarks>
        /// T174: a multinational push reaches fewer people a pound (MultinationalReach) but has the world to reach: specialist
        /// press abroad runs out later, national publicity abroad never does, while at home it runs out of country (NationalAudience).
        /// </remarks>
        public static double WeekOne(MoneyTuning t, PromotionKind kind, double pounds, double recent = 0, bool abroad = false)
        {
            if (pounds <= 0 || kind == PromotionKind.Radio) return 0;
            abroad &= kind != PromotionKind.Local;
            double per = (kind == PromotionKind.Local ? t.LocalReach : kind == PromotionKind.Press ? t.PressReach : t.NationalReach) * (abroad ? t.MultinationalReach : 1);
            double cap = kind == PromotionKind.Local ? t.LocalAudience
                : kind == PromotionKind.Press ? t.PressAudience * (abroad ? t.MultinationalAudience : 1)
                : abroad ? 0 : t.NationalAudience;
            double F(double x)
            {
                double n = per * Math.Pow(x, t.ChannelPower);
                return cap > 0 ? cap * (1 - Math.Exp(-n / cap)) : n;
            }

            return F(recent + pounds) - F(recent);
        }

        /// <summary>Pounds spent in this channel on earlier campaigns, recent ones counting most.</summary>
        public static double Recent(MoneyTuning t, CareerState s, Promotion p) =>
            s.Promotions.Where(q => q.Kind == p.Kind && Abroad(q) == Abroad(p) && q.Id != p.Id && (q.Start < p.Start || (q.Start == p.Start && q.Id < p.Id)) && q.Start.Day > p.Start.Day - t.ChannelDays)
                .Sum(q => q.Cost * (1 - (p.Start.Day - q.Start.Day) / t.ChannelDays));

        public static double[] Split(MoneyTuning t, PromotionKind kind) =>
            kind == PromotionKind.Local ? t.LocalSplit : kind == PromotionKind.Press ? t.PressSplit : t.NationalSplit;

        /// <summary>How hard the plugging pushes a song, 1 = the old fixed pitch. The best running campaign counts.</summary>
        public static double Plugging(World world, CareerState s, int recordingId)
        {
            var t = world.Tuning.Release;
            double best = 0;
            foreach (var p in s.Promotions.Where(p => p.RecordingId == recordingId && p.Start <= s.Today && (s.Today.Day - p.Start.Day) / 7 < t.RadioPitchWeeks))
            {
                if (p.Kind == PromotionKind.RadioPitch) best = Math.Max(best, 1);
                else if (p.Kind == PromotionKind.Radio) best = Math.Max(best, Math.Pow(p.Cost / (double) t.RadioPitchCost, world.Tuning.Money.RadioPluggerPower));
            }

            return best;
        }
    }

    public sealed partial class Career
    {
        /// <summary>MONEY T131: promotes a released or scheduled song through one channel with this much money.</summary>
        /// <param name="abroad">T174: multinational (dearer, its fans spread over the world) rather than domestic.</param>
        /// <param name="renews">T174: a standing monthly budget: bought again each time it ends, until stopped (channels only).</param>
        public Outcome<Promotion> Promote(CareerState state, int recordingId, PromotionKind channel, int pounds, int weeks = 0, bool abroad = false, bool renews = false)
        {
            if (!Channels.Is(channel) && channel != PromotionKind.Video) throw new ArgumentException("not a channel with a budget", nameof(channel));
            if (pounds <= 0) throw new ArgumentOutOfRangeException(nameof(pounds));
            var made = Promote(state, recordingId, channel, (int?) pounds);
            made.Value.Weeks = renews && Channels.Is(channel) ? Math.Max(4, weeks) : weeks;
            made.Value.Abroad = abroad && channel != PromotionKind.Local && channel != PromotionKind.Radio;
            made.Value.Renews = renews && Channels.Is(channel);
            return made;
        }

        /// <summary>MONEY T131: promotes an EP or album as a whole through one channel. Radio plays songs: plug one of its tracks instead.</summary>
        public Outcome<Promotion> PromoteAlbum(CareerState state, int releaseId, PromotionKind channel, int pounds, int weeks = 0, bool abroad = false, bool renews = false)
        {
            if (!Channels.Is(channel) || channel == PromotionKind.Radio) throw new ArgumentException("not a channel for a whole record", nameof(channel));
            if (pounds <= 0) throw new ArgumentOutOfRangeException(nameof(pounds));
            var made = PushAlbum(state, releaseId, channel, pounds);
            made.Value.Weeks = renews ? Math.Max(4, weeks) : weeks;
            made.Value.Abroad = abroad && channel != PromotionKind.Local;
            made.Value.Renews = renews;
            return made;
        }

        /// <summary>T174: stops a standing monthly budget. The month already paid for runs out as bought.</summary>
        public CareerState StopRenewing(CareerState state, int promotionId)
        {
            var next = state.Clone();
            var p = next.Promotions.FirstOrDefault(x => x.Id == promotionId) ?? throw new ArgumentException("no such promotion", nameof(promotionId));
            p.Renews = false;
            return next;
        }

        /// <summary>
        /// T174, each Monday: a standing monthly budget whose month is up is bought again, starting today, if the money is there.
        /// If it isn't, the budget stops and the inbox says so (never debt, never money set aside for something else).
        /// </summary>
        internal void RenewPromotions(CareerState s)
        {
            foreach (var p in s.Promotions.Where(p => p.Renews && p.Weeks > 0 && p.Start.AddDays(7 * p.Weeks) <= s.Today).ToList())
            {
                p.Renews = false;
                var rec = p.ReleaseId.HasValue ? null : s.Recordings.FirstOrDefault(r => r.Id == p.RecordingId);
                var rel = p.ReleaseId.HasValue ? s.Releases.FirstOrDefault(r => r.Id == p.ReleaseId.Value) : null;
                string what = rel?.Title ?? (rec != null && s.Repertoire.TryGetValue(rec.SongKey, out var e) ? e.Song.Title : null) ?? "the record";
                if (rec == null && rel == null) continue;
                if (Money.Available(s) < p.Cost)
                {
                    var rng = Rng.For(s.Seed, "words", "budget", p.Id);
                    var titles = MoneyWordTemplates.BudgetStoppedTitle;
                    var bodies = MoneyWordTemplates.BudgetStoppedBody;
                    s.Inbox.Add(new Message
                    {
                        // Money news has its own ids (as the milestones): the shared counter never notices it.
                        Id = -s.TakeMoneyId(), Date = s.Today, Kind = "money", RecordingId = rec?.Id, ReleaseId = rel?.Id,
                        Title = titles[rng.Int(0, titles.Length)].Replace("{title}", what),
                        Body = bodies[rng.Int(0, bodies.Length)].Replace("{title}", what).Replace("{pounds}", "£" + p.Cost.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)),
                    });
                    continue;
                }

                Money.Spend(s, LedgerKinds.Promotion, p.Cost, "that", recording: rec?.Id, release: rel?.Id);
                s.Promotions.Add(new Promotion
                {
                    Id = s.TakeId(), RecordingId = p.RecordingId, ReleaseId = p.ReleaseId, Kind = p.Kind, Start = s.Today, Cost = p.Cost, Weeks = p.Weeks,
                    Abroad = p.Abroad, Renews = true,
                });
            }
        }

        /// <summary>
        /// MONEY T131: about how many people this much money reaches in the first week, after what was lately spent in the channel
        /// (campaigns waiting for a release date included). For the screen.
        /// </summary>
        public int ChannelForecast(CareerState state, PromotionKind channel, int pounds, bool abroad = false)
        {
            var start = state.Promotions.Where(p => p.Kind == channel && p.Start > state.Today).Select(p => p.Start).DefaultIfEmpty(state.Today).Max();
            var probe = new Promotion { Id = int.MaxValue, Kind = channel, Start = start, Abroad = abroad };
            return (int) Channels.WeekOne(Tuning.Money, channel, pounds, Channels.Recent(Tuning.Money, state, probe), Channels.Abroad(probe));
        }
    }
}
