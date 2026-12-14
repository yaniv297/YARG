using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class WordsTests
    {
        private Career _career;
        private World World => _career.World;

        [SetUp]
        public void Setup() => _career = TestWorld.Career();

        // ---- builders ----

        private CareerState Band(ulong seed = 42) => TestWorld.NewBand(_career, seed);

        private static GigSlotResult Slot(int pos, string key, double reaction, SlotOutcome outcome = SlotOutcome.Performed) =>
            new GigSlotResult
            {
                Position = pos, SongKey = key, Mode = SlotMode.Play,
                Performance = new SongPerformance { SongKey = key, Outcome = outcome, Percent = 0.93 },
                Reaction = new SongReaction { SongKey = key, Outcome = outcome, Minutes = 3, Reaction = reaction },
            };

        private static GigResult Gig(int id, double reaction, int attendance, int demand, int fee, int costs, params GigSlotResult[] slots)
        {
            var r = new GigResult
            {
                Record = new GigRecord { Id = id, VenueId = "punk-pub", Attendance = attendance, Capacity = 100 },
                Crowd = new Crowd
                {
                    VenueId = "punk-pub", Capacity = 100, Demand = demand,
                    Segments = { new CrowdSegment { SceneId = "punk", Group = CrowdGroup.Local, Count = attendance } },
                },
                Reaction = reaction, GatePassed = true, Fee = fee, Costs = costs,
                BuzzBefore = 0.123, BuzzAfter = 0.456,
            };
            r.Slots.AddRange(slots);
            return r;
        }

        private static GigResult Great(int id = 7) =>
            Add(Gig(id, 0.62, 100, 130, 60, 40, Slot(1, "loud", 0.8), Slot(2, "quiet", 0.45), Slot(3, "hook", 0.37)),
                new SceneFanChange { SceneId = "punk", NewCasual = 12, Promoted = 2 });

        private static GigResult Bad(int id = 7)
        {
            var r = Add(Gig(id, -0.41, 14, 14, 60, 90, Slot(1, "loud", -0.2), Slot(2, "quiet", -0.62), Slot(3, "hook", -0.5)),
                new SceneFanChange { SceneId = "punk", DriftedAway = 3 });
            r.BadGig = true;
            return r;
        }

        private static GigResult Add(GigResult r, SceneFanChange c)
        {
            r.Fans.Add(c);
            return r;
        }

        private static CareerState Seeded(CareerState s, Action<CareerState> edit)
        {
            s = s.Clone();
            edit(s);
            return s;
        }

        private static SceneSongMemory Mem(double known, double attachment, int evidence) =>
            new SceneSongMemory { Known = known, Attachment = attachment, Evidence = evidence };

        private static SongReputation Rep(int live, params (string scene, SceneSongMemory m)[] scenes)
        {
            var r = new SongReputation { TimesPlayedLive = live };
            foreach (var (scene, m) in scenes) r.Scenes[scene] = m;
            return r;
        }

        private static string[] Numbers(string text) => Regex.Matches(text, @"\d+(?:[.,]\d+)?").Select(m => m.Value).ToArray();

        // ---- hidden values never leak ----

        [Test]
        public void GigWordsShowOnlyFactsAsNumbers()
        {
            var s = Band();
            foreach (var r in new[] { Great(), Bad() })
            {
                var report = Words.GigReport(World, s, r);
                var allowed = new HashSet<string>
                {
                    r.Crowd.Attendance.ToString(), r.Crowd.Demand.ToString(), r.Crowd.TurnedAway.ToString(), r.Record.Capacity.ToString(),
                    r.Fee.ToString(), r.Costs.ToString(), Math.Abs(r.Net).ToString(),
                };
                var text = report.Headline + " " + report.Body + " " + string.Join(" ", report.Songs.Select(x => x.Words));
                foreach (var n in Numbers(text)) Assert.That(allowed, Does.Contain(n), "unexpected number '" + n + "' in: " + text);
                Assert.That(text, Does.Not.Match(@"\d+\.\d+"), "no decimals");
                foreach (var hidden in new[] { "0.62", "0.41", "0.123", "0.456", "0.37", "62", "41", "456" })
                    Assert.That(Numbers(text), Does.Not.Contain(hidden), "hidden value " + hidden);
                Assert.That(text, Does.Not.Contain("{"), "unfilled placeholder");
            }
        }

        [Test]
        public void ARealGigReportLeaksNothingEither()
        {
            var s = Band();
            var dates = _career.BookingDates(s, "punk-pub");
            s = _career.RequestBooking(s, "punk-pub", dates.First()).State;
            for (int i = 0; i < 60 && _career.GigToday(s) == null; i++) s = _career.Continue(s).State;
            var plan = new GigPlan { BookingId = _career.GigToday(s).Id };
            var raws = new[] { "loud", "hook" }.Select(k => new RawSlotResult { SongKey = k, BestHumanPercent = 0.93 }).ToList();
            plan.Slots.AddRange(raws.Select(r => new SlotPlan { SongKey = r.SongKey, Mode = SlotMode.Play }));
            var o = _career.PlayGig(s, plan, raws, false);

            var msg = o.State.Inbox.Last(m => m.Kind == "gig");
            var report = Words.GigReport(World, o.State, o.Value);
            Assert.That(msg.Title, Is.EqualTo(report.Headline));
            Assert.That(msg.Body, Is.EqualTo(report.Body));
            Assert.That(msg.GigId, Is.EqualTo(o.Value.Record.Id));
            Assert.That(msg.Body, Does.Not.Match(@"\d+\.\d+"));
            Assert.That(msg.Body, Does.Not.Contain("came. Fee"), "the placeholder text is gone");
        }

        // ---- song descriptions: evidence ----

        [Test]
        public void ANewSongReadsNotYetPerformed()
        {
            var s = Band();
            Assert.That(Words.SongDescription(World, s, "loud"), Is.EqualTo("Not yet performed"));
            var zero = Seeded(s, x => x.Reputation["loud"] = new SongReputation());
            Assert.That(Words.SongDescription(World, zero, "loud"), Is.EqualTo("Not yet performed"));
        }

        [Test]
        public void LittleEvidenceReadsTooEarlyToTell()
        {
            var s = Band();
            var once = Seeded(s, x =>
            {
                x.Fans["punk"] = new SceneFans { Devoted = 30, Casual = 20 };
                x.Reputation["loud"] = Rep(1, ("punk", Mem(40, 0.9, 1)));
            });
            Assert.That(Words.SongDescription(World, once, "loud"), Is.EqualTo("Too early to tell"));
            var friendsOnly = Seeded(s, x => x.Reputation["loud"] = Rep(3));
            Assert.That(Words.SongDescription(World, friendsOnly, "loud"), Is.EqualTo("Too early to tell"));
        }

        // ---- song descriptions: each trigger ----

        private void Expect(CareerState s, string key, string[] pool) =>
            Assert.That(pool, Does.Contain(Words.SongDescription(World, s, key)));

        private static void PunkFans(CareerState s) => s.Fans["punk"] = new SceneFans { Devoted = 30, Casual = 20 };

        [Test]
        public void FavouriteAmongLongtimeFans() =>
            Expect(Seeded(Band(), s => { PunkFans(s); s.Reputation["loud"] = Rep(4, ("punk", Mem(40, 0.5, 4))); }),
                "loud", SongWordTemplates.Favourite);

        [Test]
        public void MostRecognizableLiveSong() =>
            Expect(Seeded(Band(), s =>
            {
                PunkFans(s);
                s.Reputation["loud"] = Rep(4, ("punk", Mem(40, 0.2, 4)));
                s.Reputation["quiet"] = Rep(3, ("punk", Mem(5, 0.2, 3)));
            }), "loud", SongWordTemplates.MostRecognizable);

        [Test]
        public void TheLessKnownSongIsNotTheMostRecognizable()
        {
            var s = Seeded(Band(), x =>
            {
                PunkFans(x);
                x.Reputation["loud"] = Rep(4, ("punk", Mem(40, 0.2, 4)));
                x.Reputation["quiet"] = Rep(3, ("punk", Mem(30, 0.2, 3)));
            });
            Assert.That(SongWordTemplates.MostRecognizable, Does.Not.Contain(Words.SongDescription(World, s, "quiet")));
        }

        [Test]
        public void UnknownOutsideTheLocalScene() =>
            Expect(Seeded(Band(), s =>
            {
                PunkFans(s);
                s.Fans["pop"] = new SceneFans { Devoted = 0, Casual = 10 };
                s.Reputation["quiet"] = Rep(3, ("punk", Mem(10, 0.2, 3)));
            }), "quiet", SongWordTemplates.UnknownOutside);

        [Test]
        public void StartingToReachBeyondTheEstablishedAudience() =>
            Expect(Seeded(Band(), s =>
            {
                PunkFans(s);
                s.Fans["pop"] = new SceneFans { Devoted = 0, Casual = 10 };
                s.Reputation["hook"] = Rep(4, ("punk", Mem(20, 0.2, 3)), ("pop", Mem(5, 0.2, 3)));
            }), "hook", SongWordTemplates.Beyond);

        [Test]
        public void FrequentlyPlayedButRarelyRequested() =>
            Expect(Seeded(Band(), s => { PunkFans(s); s.Reputation["loud"] = Rep(10, ("punk", Mem(10, 0.0, 8))); }),
                "loud", SongWordTemplates.FrequentRare);

        [Test]
        public void AnUnexpectedCrossoverHit() =>
            Expect(Seeded(Band(), s =>
            {
                PunkFans(s);
                s.Fans["pop"] = new SceneFans { Devoted = 0, Casual = 10 };
                s.Reputation["hook"] = Rep(4, ("punk", Mem(20, 0.1, 3)), ("pop", Mem(8, 0.6, 3)));
            }), "hook", SongWordTemplates.Crossover);

        [Test]
        public void WhenNothingFiresTheLineIsNeutral() =>
            Expect(Seeded(Band(), s => { PunkFans(s); s.Reputation["loud"] = Rep(3, ("punk", Mem(10, 0.2, 3))); }),
                "loud", SongWordTemplates.Neutral);

        [Test]
        public void SongWordsNeverMentionNumbersOrTheory()
        {
            var s = Seeded(Band(), x => { PunkFans(x); x.Reputation["loud"] = Rep(4, ("punk", Mem(40, 0.5, 4))); });
            Assert.That(Words.SongDescription(World, s, "loud"), Does.Not.Match(@"\d"));
        }

        // ---- determinism ----

        [Test]
        public void TheSameInputsGiveTheSameWords()
        {
            var s = Band();
            var a = Words.GigReport(World, s, Great());
            var b = Words.GigReport(World, s, Great());
            Assert.That(b.Headline, Is.EqualTo(a.Headline));
            Assert.That(b.Body, Is.EqualTo(a.Body));
            Assert.That(b.Songs.Select(x => x.Words), Is.EqualTo(a.Songs.Select(x => x.Words)));
        }

        [Test]
        public void AReloadedStateReadsTheSame()
        {
            var s = Seeded(Band(), x => { PunkFans(x); x.Reputation["loud"] = Rep(10, ("punk", Mem(10, 0.0, 8))); });
            var reloaded = CareerState.FromJson(s.ToJson());
            var a = Words.GigReport(World, s, Bad());
            var b = Words.GigReport(World, reloaded, Bad());
            Assert.That(b.Headline, Is.EqualTo(a.Headline));
            Assert.That(b.Body, Is.EqualTo(a.Body));
            Assert.That(Words.SongDescription(World, reloaded, "loud"), Is.EqualTo(Words.SongDescription(World, s, "loud")));

            var venue = World.City.Venue("punk-pub");
            var answer = new BookingAnswer { Accepted = false, Reason = BookingRefusal.NotEnoughDraw };
            Assert.That(Words.BookingAnswer(World, reloaded, venue, new GameDate(9), answer).Body,
                Is.EqualTo(Words.BookingAnswer(World, s, venue, new GameDate(9), answer).Body));
        }

        [Test]
        public void DifferentGigsAndSeedsVary()
        {
            var s = Band();
            var headlines = Enumerable.Range(1, 40).Select(id => Words.GigReport(World, s, Great(id)).Headline).Distinct().ToList();
            Assert.That(headlines.Count, Is.GreaterThan(1));
            var bodies = Enumerable.Range(1, 40).Select(id => Words.GigReport(World, s, Great(id)).Body).Distinct().ToList();
            Assert.That(bodies.Count, Is.GreaterThan(5));
            var bySeed = Enumerable.Range(1, 20).Select(seed => Words.GigReport(World, Band((ulong) seed), Great()).Body).Distinct().ToList();
            Assert.That(bySeed.Count, Is.GreaterThan(1));
        }

        // ---- reads differently ----

        [Test]
        public void AGreatGigAndABadGigReadDifferently()
        {
            var s = Band();
            var t = World.Tuning.Words;
            Assert.That(Words.ReactionBandOf(t, 0.62), Is.EqualTo(ReactionBand.Storm));
            Assert.That(Words.ReactionBandOf(t, -0.41), Is.EqualTo(ReactionBand.Lost));

            for (int id = 1; id <= 12; id++)
            {
                var great = Words.GigReport(World, s, Great(id));
                var bad = Words.GigReport(World, s, Bad(id));
                Assert.That(WordTemplates.Headline[(int) ReactionBand.Storm].Select(h => h.Replace("{venue}", "punk-pub")), Does.Contain(great.Headline));
                Assert.That(WordTemplates.Headline[(int) ReactionBand.Lost].Select(h => h.Replace("{venue}", "punk-pub")), Does.Contain(bad.Headline));
                Assert.That(great.Headline, Is.Not.EqualTo(bad.Headline));
                Assert.That(WordTemplates.Night[(int) ReactionBand.Storm].Any(great.Body.Contains), Is.True);
                Assert.That(WordTemplates.Night[(int) ReactionBand.Lost].Any(bad.Body.Contains), Is.True);
                Assert.That(great.Body, Does.Contain("turned away").Or.Contain("Sold out").Or.Contain("sold out").Or.Contain("Full").Or.Contain("rammed").Or.Contain("full"));
                Assert.That(great.Body, Does.Contain("£20"), "the 20 left in the pocket");
                Assert.That(bad.Body, Does.Contain("£30"), "30 out of pocket");
            }
        }

        [Test]
        public void SongsAreNamedByWordsOnly()
        {
            var great = Words.GigReport(World, Band(), Great());
            Assert.That(great.Songs.Select(x => x.SongKey), Is.EqualTo(new[] { "loud", "quiet", "hook" }));
            Assert.That(WordTemplates.SongCrowd[(int) ReactionBand.Storm], Does.Contain(great.Songs[0].Words));
            Assert.That(great.Songs[0].Title, Is.EqualTo("Loud"));
            var bad = Words.GigReport(World, Band(), Bad());
            Assert.That(WordTemplates.SongCrowd[(int) ReactionBand.Lost], Does.Contain(bad.Songs[1].Words));
            Assert.That(great.Body, Does.Contain("Loud"), "the best song is named");
            Assert.That(bad.Body, Does.Contain("Quiet"), "the worst song is named");
        }

        [Test]
        public void CutShortAndSellOutGetTheirLines()
        {
            var s = Band();
            var cut = Great();
            cut.CutShort = true;
            cut.GatePassed = false;
            cut.Fee = 0;
            var text = Words.GigReport(World, s, cut);
            Assert.That(WordTemplates.HeadlineCutShort.Select(h => h.Replace("{venue}", "punk-pub")), Does.Contain(text.Headline));
            Assert.That(WordTemplates.NothingPlayed.Concat(WordTemplates.CutShort.Select(x => x.Replace("{venue}", "punk-pub"))).Any(text.Body.Contains), Is.True);
            Assert.That(text.Body, Does.Contain("30").Or.Contain("40"), "the costs are in plain numbers");

            var sold = Words.GigReport(World, s, Great());
            Assert.That(sold.Body, Does.Contain("30"), "30 turned away");
        }

        [Test]
        public void FirstSellOutHasItsOwnMessage()
        {
            var m = Words.FirstSellOut(World, Band(), Great());
            Assert.That(m.Title, Is.Not.Empty);
            Assert.That(m.Body, Does.Contain("30").And.Contain("punk-pub"));
        }

        // ---- bookings ----

        [Test]
        public void EveryRefusalReasonHasPromoterWords()
        {
            var s = Band();
            var venue = World.City.Venue("mixed-club");
            var seen = new HashSet<string>();
            foreach (BookingRefusal reason in Enum.GetValues(typeof(BookingRefusal)))
            {
                var answer = new BookingAnswer { Accepted = false, Reason = reason };
                var msg = Words.BookingAnswer(World, s, venue, new GameDate(20), answer);
                Assert.That(msg.Body, Is.Not.Empty);
                Assert.That(msg.Body + msg.Title, Does.Not.Contain("{"));
                Assert.That(msg.Body, Does.Not.Contain(reason.ToString()), "no enum names");
                Assert.That(Words.RefusalReason(World, s, venue, new GameDate(20), reason), Is.EqualTo(msg.Body));
                Assert.That(seen.Add(msg.Body), Is.True, "each reason reads differently");
            }

            var yes = Words.BookingAnswer(World, s, venue, new GameDate(20), new BookingAnswer { Accepted = true });
            Assert.That(yes.Body, Does.Contain("mixed-club"));
            Assert.That(WordTemplates.BookedBody.Any(b => b.Replace("{venue}", "mixed-club").Replace("{date}", new GameDate(20).ToString()) == yes.Body), Is.True);
        }

        [Test]
        public void TheInboxCarriesBookingWordsAndNoEnumNames()
        {
            var s = Band();
            var venue = "mixed-club";
            // a date outside the lead window is refused as unavailable
            var refused = _career.RequestBooking(s, venue, new GameDate(9999));
            var msg = refused.State.Inbox.Last();
            Assert.That(refused.Value.Reason, Is.EqualTo(BookingRefusal.DateUnavailable));
            Assert.That(msg.Body, Does.Not.Contain("DateUnavailable"));
            Assert.That(msg.Body, Does.Not.Contain("says not yet ("));

            var date = _career.BookingDates(s, "punk-pub").First();
            var ok = _career.RequestBooking(s, "punk-pub", date);
            Assert.That(ok.Value.Accepted, Is.True);
            Assert.That(ok.State.Inbox.Last().Body, Does.Not.Contain("is yours on"));
            var cancelled = _career.CancelBooking(ok.State, ok.Value.Booking.Id);
            Assert.That(cancelled.State.Inbox.Last().Kind, Is.EqualTo("cancel"));
            Assert.That(cancelled.State.Inbox.Last().Body, Does.Not.Contain("You cancelled in good time. punk-pub won't"));
        }

        [Test]
        public void TuningDefaultsMatchTheJsonFile()
        {
            var dir = AppContext.BaseDirectory;
            var path = System.IO.Directory.GetFiles(dir, "tuning.json", System.IO.SearchOption.AllDirectories).First();
            var live = WorldLoader.Tuning(System.IO.File.ReadAllText(path)).Words;
            var code = new WordsTuning();
            foreach (var f in typeof(WordsTuning).GetFields())
                Assert.That(f.GetValue(live), Is.EqualTo(f.GetValue(code)), f.Name);
        }
            [Test]
        public void TemplatesAvoidBannedPhrases()
        {
            // Yaniv: no AI-sounding language. Never "landed"/"land" or "the room" (or "room" for a crowd).
            var banned = new[] { "landed", " land", "room", "moment", "electric", "vibe", "testament", "palpable", "unforgettable", "\u2014" };
            var all = new System.Collections.Generic.List<string>();
            foreach (var t in new[] { typeof(WordTemplates), typeof(SongWordTemplates), typeof(ReleaseWordTemplates), typeof(LiveReleaseWordTemplates) })
            {
                foreach (var f in t.GetFields())
                {
                    var v = f.GetValue(null);
                    if (v is string[] a) all.AddRange(a);
                    if (v is string[][] aa) foreach (var x in aa) all.AddRange(x);
                }
            }

            Assert.That(all, Is.Not.Empty);
            foreach (var line in all)
                foreach (var b in banned)
                    Assert.That(line.ToLowerInvariant(), Does.Not.Contain(b), "banned phrase '" + b + "' in: " + line);
        }
    }
}
