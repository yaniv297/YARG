using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>An act the band could ask for a support slot.</summary>
    public sealed class AskableAct
    {
        public string Key;
        public RealArtistDef Def;
        public double Heat;
        /// <summary>Why it can't be asked now, or null.</summary>
        public string Problem;
    }

    /// <summary>
    /// Asking to support (S5 Q7, 2026-12-21): the band asks a real act in its music to take it on its next tour. The answer comes
    /// within a week or so, from how well the two fit, how far apart they are in size and a little luck. A yes is a normal
    /// support offer; a no means that act can't be asked again for half a year, so asking never becomes a lottery.
    /// </summary>
    public sealed partial class Career
    {
        public const int ActAskMinGigs = 6, ActAskCooldownDays = 180, ActAnswerMinDays = 3, ActAnswerMaxDays = 8, AskableActsMax = 60;

        /// <summary>The band's main scene: where most of its fans are.</summary>
        private string MainSceneOf(CareerState s) =>
            World.Scenes.OrderByDescending(x => s.Fans.TryGetValue(x.Id, out var f) ? f?.Total ?? 0 : 0).ThenBy(x => x.Id, StringComparer.Ordinal).First().Id;

        /// <summary>Acts in the band's music that are active this year, the biggest first, each with why it can't be asked now.</summary>
        public List<AskableAct> AskableActs(CareerState s)
        {
            if (s.MusicWorld?.Artists == null) return new List<AskableAct>();
            string scene = MainSceneOf(s);
            return s.MusicWorld.Artists.Where(kv => kv.Value.Active && !kv.Value.SplitUp && kv.Value.Heat >= 0.1)
                .Select(kv => new AskableAct { Key = kv.Key, Heat = kv.Value.Heat, Def = World.RealArtist(kv.Key) })
                .Where(a => a.Def != null && (a.Def.Scene == scene || a.Def.Affinity(scene) >= 2))
                .OrderByDescending(a => a.Heat).ThenBy(a => a.Key, StringComparer.Ordinal).Take(AskableActsMax)
                .Select(a =>
                {
                    a.Problem = CantAskAct(s, a.Key);
                    return a;
                }).ToList();
        }

        /// <summary>Why the band can't ask this act now, or null.</summary>
        public string CantAskAct(CareerState s, string key)
        {
            if (s.Gigs.Count < ActAskMinGigs) return "Play a few more gigs first: nobody takes an unknown band on tour.";
            var last = s.ActAsks.Where(a => a.ArtistKey == key).OrderByDescending(a => a.Asked.Day).FirstOrDefault();
            if (last != null && !last.Answered) return "You've asked. They'll answer by " + Long(last.AnswerBy) + ".";
            if (last != null && !last.Yes && last.Asked.Day > s.Today.Day - ActAskCooldownDays)
                return "They said no on " + Long(last.AnswerBy) + ". Leave it until " + Long(last.Asked.AddDays(ActAskCooldownDays)) + ".";
            if (s.RoadOffers.Any(o => o.IsOpen && o.ArtistKey == key)) return "They've already asked you: answer that first.";
            return null;
        }

        /// <summary>How likely a yes is: musical fit, and the size of the gap between the band and the act.</summary>
        /// <summary>An act's following, from its heat (the same yardstick as the answer to an ask).</summary>
        public static double ActFollowing(double heat) => 300 + heat * 30000;

        /// <summary>
        /// RoadSim 12-21: acts only offer the band a support tour when they are bigger than it, but not out of its league: their
        /// following between OfferActMin and OfferActMax times the band's. A band bigger than every act gets no offers; it headlines.
        /// Asking (ActYesChance) still reaches any act, at its own odds.
        /// </summary>
        public const double OfferActMin = 1.2, OfferActMax = 15;

        public static bool ActFitsOffer(double bandFans, double heat)
        {
            double theirs = ActFollowing(heat);
            return theirs >= bandFans * OfferActMin && theirs <= Math.Max(1, bandFans) * OfferActMax;
        }

        public double ActYesChance(CareerState s, string key, double heat)
        {
            var def = World.RealArtist(key);
            if (def == null) return 0;
            double fit = def.Affinity(MainSceneOf(s)) / 3.0;
            double fans = s.Fans.Values.Sum(f => f?.Total ?? 0) + s.FansAway.Values.Sum(d => d?.Values.Sum() ?? 0);
            double theirs = ActFollowing(heat);
            double ratio = fans / (fans + theirs * 0.3);
            return Math.Min(0.85, (0.05 + 0.25 * fit) * (0.3 + 1.4 * ratio));
        }

        /// <summary>Asks an act for a support slot. The answer comes in the inbox within about a week.</summary>
        public Outcome<string> AskAct(CareerState state, string key)
        {
            var next = state.Clone();
            string problem = CantAskAct(next, key);
            if (problem != null) return new Outcome<string>(state.Clone(), problem);
            var rng = Rng.For(next.Seed, "act-ask", key, next.Today.Day);
            var ask = new ActAsk { ArtistKey = key, Asked = next.Today, AnswerBy = next.Today.AddDays(rng.Int(ActAnswerMinDays, ActAnswerMaxDays + 1)) };
            next.ActAsks.Add(ask);
            return new Outcome<string>(next, "You've sent it. They'll answer by " + Long(ask.AnswerBy) + ".");
        }

        /// <summary>Mondays: the acts that were asked answer, once their day has come.</summary>
        private void AnswerActAsks(CareerState s)
        {
            foreach (var ask in s.ActAsks.Where(a => !a.Answered && a.AnswerBy <= s.Today).ToList())
            {
                ask.Answered = true;
                var def = World.RealArtist(ask.ArtistKey);
                if (def == null) continue;
                double heat = s.MusicWorld?.Artists != null && s.MusicWorld.Artists.TryGetValue(ask.ArtistKey, out var a) ? a.Heat : 0;
                var rng = Rng.For(s.Seed, "act-answer", ask.ArtistKey, ask.Asked.Day);
                if (rng.Chance(ActYesChance(s, ask.ArtistKey, heat)))
                {
                    var offer = OfferSupport(s, ask.ArtistKey, heat, def, ref rng, def.Name + " got your message, and they've got a tour coming up. They'd like you to open it.");
                    if (offer != null)
                    {
                        ask.Yes = true;
                        continue;
                    }

                    Post(s, "road", def.Name + " can't this time", def.Name + " liked the sound of you, but their next tour clashes with dates you've already got.");
                    continue;
                }

                Post(s, "road", def.Name + " said no", def.Name + " have someone for their next tour. You can ask again in half a year.");
            }
        }
    }
}
