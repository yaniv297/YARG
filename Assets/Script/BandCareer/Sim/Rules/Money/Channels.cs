using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>MONEY T131: promotion channels for records, at any budget. They buy exposure: who hears it, never who likes it.</summary>
    public static class Channels
    {
        public static bool Is(PromotionKind k) => k == PromotionKind.Local || k == PromotionKind.Press || k == PromotionKind.Radio || k == PromotionKind.National;

        /// <summary>The lengths a push can be bought for.</summary>
        public static readonly int[] Lengths = { 1, 2, 4 };

        /// <summary>What a length costs, as a multiple of one week: longer is a little cheaper a week.</summary>
        public static double LengthPrice(int weeks) => weeks >= 4 ? 3.2 : weeks >= 2 ? 1.8 : 1;

        /// <summary>A week's worth of what was paid: a channel push holds this strength for as long as it was bought.</summary>
        public static double Weekly(Promotion p) => p.Cost / LengthPrice(p.Weeks);

        /// <summary>Weeks of fading so far: none while it's still being paid for.</summary>
        public static int Faded(Promotion p, int week) => Is(p.Kind) ? Math.Max(0, week - Math.Max(0, p.Weeks - 1)) : week;

        /// <summary>People a campaign reaches in its first week. <paramref name="recent"/> = pounds lately spent in the same channel.</summary>
        public static double WeekOne(MoneyTuning t, PromotionKind kind, double pounds, double recent = 0)
        {
            if (pounds <= 0 || kind == PromotionKind.Radio) return 0;
            double per = kind == PromotionKind.Local ? t.LocalReach : kind == PromotionKind.Press ? t.PressReach : t.NationalReach;
            double F(double x)
            {
                double n = per * Math.Pow(x, t.ChannelPower);
                double cap = kind == PromotionKind.Local ? t.LocalAudience : kind == PromotionKind.Press ? t.PressAudience : 0;
                return cap > 0 ? cap * (1 - Math.Exp(-n / cap)) : n;
            }

            return F(recent + pounds) - F(recent);
        }

        /// <summary>Pounds spent in this channel on earlier campaigns, recent ones counting most.</summary>
        public static double Recent(MoneyTuning t, CareerState s, Promotion p) =>
            s.Promotions.Where(q => q.Kind == p.Kind && q.Id != p.Id && (q.Start < p.Start || (q.Start == p.Start && q.Id < p.Id)) && q.Start.Day > p.Start.Day - t.ChannelDays)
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
        public Outcome<Promotion> Promote(CareerState state, int recordingId, PromotionKind channel, int pounds, int weeks = 0)
        {
            if (!Channels.Is(channel) && channel != PromotionKind.Video) throw new ArgumentException("not a channel with a budget", nameof(channel));
            if (pounds <= 0) throw new ArgumentOutOfRangeException(nameof(pounds));
            var made = Promote(state, recordingId, channel, (int?) pounds);
            made.Value.Weeks = weeks;
            return made;
        }

        /// <summary>MONEY T131: promotes an EP or album as a whole through one channel. Radio plays songs: plug one of its tracks instead.</summary>
        public Outcome<Promotion> PromoteAlbum(CareerState state, int releaseId, PromotionKind channel, int pounds, int weeks = 0)
        {
            if (!Channels.Is(channel) || channel == PromotionKind.Radio) throw new ArgumentException("not a channel for a whole record", nameof(channel));
            if (pounds <= 0) throw new ArgumentOutOfRangeException(nameof(pounds));
            var made = PushAlbum(state, releaseId, channel, pounds);
            made.Value.Weeks = weeks;
            return made;
        }

        /// <summary>
        /// MONEY T131: about how many people this much money reaches in the first week, after what was lately spent in the channel
        /// (campaigns waiting for a release date included). For the screen.
        /// </summary>
        public int ChannelForecast(CareerState state, PromotionKind channel, int pounds)
        {
            var start = state.Promotions.Where(p => p.Kind == channel && p.Start > state.Today).Select(p => p.Start).DefaultIfEmpty(state.Today).Max();
            return (int) Channels.WeekOne(Tuning.Money, channel, pounds, Channels.Recent(Tuning.Money, state, new Promotion { Id = int.MaxValue, Kind = channel, Start = start }));
        }
    }
}
