using System;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>MONEY T131: promoting a record through a channel. More people hear it; nobody likes it more for it.</summary>
    public class ChannelTests
    {
        private const PromotionKind Local = PromotionKind.Local, Press = PromotionKind.Press, Radio = PromotionKind.Radio, National = PromotionKind.National;

        /// <summary>A band of punk fans with a song out in two weeks. No sparks and no radio unless asked: only the campaign differs.</summary>
        private static (Career, CareerState, int) Out(string key = "loud", int fans = 300, int funds = 200000, bool radio = false, ulong seed = 42)
        {
            var t = new Tuning();
            t.Release.SparkBase = 0;
            if (!radio) t.Release.RadioAddPitched = 0;
            var c = TestWorld.Career(t);
            var s = TestWorld.NewBand(c, seed, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => new RawSlotResult { SongKey = k, BestHumanPercent = 1, BestHumanFullCombo = true })).State;
            s.Funds = 5000;
            if (fans > 0) s.Fans["punk"] = new SceneFans { Established = fans };
            var rec = c.RecordSingle(s, key, null);
            s = rec.State;
            int id = rec.Value.Recordings[0].Id;
            s = c.ScheduleSingle(s, id, null, c.EarliestRelease(s, id)).State;
            s.Funds = funds;
            return (c, s, id);
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        private static double Aware(CareerState s, int id, string scene = null) =>
            s.Recordings.Single(r => r.Id == id).Scenes.Where(x => scene == null || x.Key == scene).Sum(x => x.Value.PublicAware + x.Value.FansHeard);

        private static double After(PromotionKind? channel, int pounds, string scene = null, string key = "loud", int fans = 300, int times = 1)
        {
            var (c, s, id) = Out(key, fans);
            for (int i = 0; channel.HasValue && i < times; i++) s = c.Promote(s, id, channel.Value, pounds).State;
            return Aware(Weeks(c, s, 8), id, scene);
        }

        [Test]
        public void MoreMoneyReachesMorePeopleAndEachPoundDoesALittleLess([Values(Local, Press, National)] PromotionKind channel)
        {
            double none = After(null, 0), some = After(channel, 500), more = After(channel, 1000);
            Assert.That(some, Is.GreaterThan(none * 1.2));
            Assert.That(more, Is.GreaterThan(some));
            Assert.That(more - some, Is.LessThan(some - none));
        }

        [Test]
        public void LocalAndPressRunOutOfPeopleAndNationalAbroadDoesNot()
        {
            var t = new MoneyTuning();
            double Ratio(PromotionKind k, bool abroad = false) => Channels.WeekOne(t, k, 200000, 0, abroad) / Channels.WeekOne(t, k, 20000, 0, abroad);
            Assert.That(Ratio(Local), Is.LessThan(1.5));
            Assert.That(Ratio(Press), Is.LessThan(2));
            Assert.That(Ratio(National, abroad: true), Is.GreaterThan(5));
            Assert.That(Channels.WeekOne(t, Local, 1e9), Is.LessThanOrEqualTo(t.LocalAudience));
            // T174: at home, national publicity runs out of country; abroad there's the world.
            Assert.That(Channels.WeekOne(t, National, 1e9), Is.LessThanOrEqualTo(t.NationalAudience));
            Assert.That(Channels.WeekOne(t, Press, 1e9, 0, true), Is.GreaterThan(t.PressAudience * 2));
        }

        [Test]
        public void AMultinationalPushReachesFewerPeopleAPoundUntilHomeRunsOut()
        {
            var t = new MoneyTuning();
            Assert.That(Channels.WeekOne(t, National, 1000, 0, true), Is.LessThan(Channels.WeekOne(t, National, 1000)));
            Assert.That(Channels.WeekOne(t, National, 500000, 0, true), Is.GreaterThan(Channels.WeekOne(t, National, 500000)));
            Assert.That(Channels.WeekOne(t, Local, 1000, 0, true), Is.EqualTo(Channels.WeekOne(t, Local, 1000)), "posters are always local");
        }

        [Test]
        public void FiftyPoundsMattersToABandNobodyKnows()
        {
            Assert.That(After(Local, 50, fans: 20), Is.GreaterThan(After(null, 0, fans: 20) * 2));
        }

        [Test]
        public void LocalFindsTheBandsOwnPeopleMost()
        {
            // The same money in each channel: the share that goes to the band's own following.
            var t = new MoneyTuning();
            Assert.That(Channels.WeekOne(t, Local, 200) * Channels.Split(t, Local)[0], Is.GreaterThan(2 * Channels.WeekOne(t, National, 200) * Channels.Split(t, National)[0]));
            Assert.That(Channels.Split(t, Press)[1], Is.GreaterThan(Channels.Split(t, National)[1]));
        }

        [Test]
        public void TheSpecialistPressWinsMoreFansForANicheRecordThanNationalPublicity()
        {
            int Won(string key, PromotionKind k)
            {
                var (c, s, id) = Out(key, 0);
                s = Weeks(c, c.Promote(s, id, k, 2000).State, 12);
                return s.Recordings.Single(r => r.Id == id).FansWon;
            }

            Assert.That(Won("loud", Press), Is.GreaterThan(Won("loud", National) * 1.2), "only punks like it");
            Assert.That(Won("hook", National), Is.GreaterThan(Won("hook", Press) * 1.1), "half the world likes it");
            Assert.That(Won("twisty", National), Is.Zero, "nobody likes it, however many hear it");
        }

        [Test]
        public void TheSameReadersHearTheSecondCampaignLess()
        {
            var (c, s, id) = Out();
            int first = c.ChannelForecast(s, Press, 1000);
            s = c.Promote(s, id, Press, 1000).State;
            Assert.That(c.ChannelForecast(s, Press, 1000), Is.LessThan(first));
            Assert.That(c.ChannelForecast(s, National, 1000), Is.EqualTo(c.ChannelForecast(Out().Item2, National, 1000)), "another channel is fresh");
            Assert.That(c.ChannelForecast(s, Press, 1000) + first, Is.EqualTo(c.ChannelForecast(Out().Item2, Press, 2000)).Within(2), "splitting a budget gains nothing");
        }

        [Test]
        public void AppealIsTheSameHoweverMuchIsSpent()
        {
            var (c, s, id) = Out();
            double Appeal(CareerState x) => Listening.Appeal(c.World, x, x.Recordings.Single(r => r.Id == id), "punk");
            double before = Appeal(s);
            foreach (var k in new[] { Local, Press, Radio, National }) s = c.Promote(s, id, k, 20000).State;
            Assert.That(Appeal(s), Is.EqualTo(before));
        }

        [Test]
        public void ABiggerPluggerGetsMorePlaylistsButPromisesNothing()
        {
            int Adds(int pounds, string key)
            {
                int n = 0;
                for (ulong seed = 1; seed <= 40; seed++)
                {
                    var (c, s, id) = Out(key, 3000, radio: true, seed: seed);
                    if (pounds > 0) s = c.Promote(s, id, Radio, pounds).State;
                    n += Weeks(c, s, 10).Airplay.Any(x => x.RecordingId == id && x.SceneId == "punk") ? 1 : 0;
                }

                return n;
            }

            int none = Adds(0, "loud"), small = Adds(100, "loud"), big = Adds(2000, "loud");
            Assert.That(small, Is.GreaterThan(none));
            Assert.That(big, Is.GreaterThan(small));
            Assert.That(Adds(2000, "quiet"), Is.LessThan(big), "the song still has to suit the station");
        }

        [Test]
        public void ItIsPaidForOnceAndNeverWithMoneyTheBandDoesNotHave()
        {
            var (c, s, id) = Out(funds: 400);
            var next = c.Promote(s, id, Local, 150).State;
            Assert.That(next.Funds, Is.EqualTo(250));
            var line = next.Ledger.Last();
            Assert.That(line.Kind, Is.EqualTo(LedgerKinds.Promotion));
            Assert.That(line.Amount, Is.EqualTo(-150));
            Assert.Throws<InvalidOperationException>(() => c.Promote(next, id, National, 300));
            Assert.Throws<ArgumentOutOfRangeException>(() => c.Promote(next, id, Local, 0));
            Assert.Throws<ArgumentException>(() => c.Promote(next, id, Local));
        }

        // ---- T174: long campaigns, standing budgets, domestic or multinational ----

        [Test]
        public void ASixMonthCampaignIsStillReachingPeopleInItsFifthMonth()
        {
            var (c, s, id) = Out();
            s = c.Promote(s, id, National, 4000, 26).State;
            s = Weeks(c, s, 18);
            double before = Aware(s, id);
            s = Weeks(c, s, 2);
            var (c2, s2, id2) = Out();
            s2 = c2.Promote(s2, id2, National, 4000, 4).State;
            s2 = Weeks(c2, s2, 18);
            double shortBefore = Aware(s2, id2);
            s2 = Weeks(c2, s2, 2);
            Assert.That(Aware(s, id) - before, Is.GreaterThan((Aware(s2, id2) - shortBefore) * 1.5), "the long one still pushes; the month-long one has faded");
        }

        [Test]
        public void ALongCampaignTiresItsOwnAudienceSoItIsNotACheaperWayToBuyPeople()
        {
            var t = new MoneyTuning();
            var p = new Promotion { Kind = National, Cost = 17000, Weeks = 26 };
            double first = Channels.WeekOne(t, National, Channels.Weekly(p), Channels.Own(p, 0));
            double late = Channels.WeekOne(t, National, Channels.Weekly(p), Channels.Own(p, 20));
            Assert.That(late, Is.LessThan(first * 0.7));
            Assert.That(Channels.Own(p, 3), Is.EqualTo(0), "the first month is as fresh as a short push");
        }

        [Test]
        public void AStandingBudgetRenewsEachMonthUntilStoppedOrTheMoneyRunsOut()
        {
            CareerState Until(Career cc, CareerState ss, GameDate day) { while (ss.Today < day) ss = cc.Continue(ss).State; return ss; }
            var (c, s, id) = Out(funds: 1000);
            s = c.Promote(s, id, Press, 300, 4, renews: true).State;
            var start = s.Promotions.Single().Start;
            s = Until(c, s, start.AddDays(7 * 5));
            Assert.That(s.Promotions.Count(p => p.RecordingId == id), Is.EqualTo(2), "bought again after a month");
            var running = s.Promotions.Single(p => p.Renews);
            s = c.StopRenewing(s, running.Id);
            s = Until(c, s, start.AddDays(7 * 11));
            Assert.That(s.Promotions.Count(p => p.RecordingId == id), Is.EqualTo(2), "stopped");

            var (c2, s2, id2) = Out(funds: 5000);
            s2 = c2.Promote(s2, id2, Press, 5000, 4, renews: true).State; // and five weeks of day jobs won't pay for another
            s2 = Until(c2, s2, s2.Promotions.Single().Start.AddDays(7 * 5));
            Assert.That(s2.Promotions.Count(p => p.RecordingId == id2), Is.EqualTo(1));
            Assert.That(s2.Funds, Is.GreaterThanOrEqualTo(0), "never debt");
            Assert.That(s2.Inbox.Any(m => m.Kind == "money" && m.RecordingId == id2), "the inbox says it stopped");
        }

        [Test]
        public void ADomesticCampaignWinsFansAtHomeAndAMultinationalOneAroundTheWorld()
        {
            double Home(bool abroad)
            {
                var (c, s, id) = Out(key: "hook", fans: 50);
                s = c.Promote(s, id, National, 3000, 4, abroad: abroad).State;
                s = Weeks(c, s, 10);
                var f = s.Fans.Values.Where(x => x.ElsewhereTotal > 0).ToList();
                return f.Sum(x => x.ElsewhereTotal * x.HomeShare) / Math.Max(1, f.Sum(x => x.ElsewhereTotal));
            }

            Assert.That(Home(false), Is.GreaterThan(Home(true) + 0.2));
        }
    }
}
