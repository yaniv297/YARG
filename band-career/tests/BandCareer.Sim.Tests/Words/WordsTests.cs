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
            Assert.That(msg.Body, Is.EqualTo(report.Short));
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

        // ---- a first month (12-17) ----

        [Test]
        public void AVenueCalledTheKeepsOneArticle()
        {
            var venue = World.City.Venue("punk-pub");
            string name = venue.Name;
            try
            {
                venue.Name = "The Windmill";
                var s = Seeded(Band(), x => x.Gigs.Add(new GigRecord { Id = 1, VenueId = "elsewhere", Date = new GameDate(0), Attendance = 10, Capacity = 50 }));
                bool debut = false;
                for (int id = 2; id < 400; id++)
                {
                    var text = Words.GigReport(World, s, Great(id));
                    Assert.That(text.Headline + " " + text.Body, Does.Not.Match(@"(?i)\b(the|a|your|first) The Windmill"));
                    debut |= text.Body.Contains("Your Windmill debut.");
                }

                Assert.That(debut, Is.True);
            }
            finally
            {
                venue.Name = name;
            }
        }

        [Test]
        public void AColdCrowdIsntBlamedOnASongPlayedWell()
        {
            var s = Band();
            for (int id = 1; id < 60; id++)
            {
                var played = Bad(id);
                foreach (var slot in played.Slots) slot.Performance.FullCombo = true;
                var lines = Words.GigReport(World, s, played).Songs;
                Assert.That(WordTemplates.SongWrongCrowd[1], Does.Contain(lines[2].Words), "lost, full combo");
                Assert.That(WordTemplates.SongCrowd[(int) ReactionBand.Lost], Does.Contain(Words.GigReport(World, s, Bad(id)).Songs[2].Words), "lost, 93%");
            }
        }

        [Test]
        public void MerchIsCountedInTheNightsTotal()
        {
            var s = Band();
            var r = Gig(7, 0.1, 30, 30, 60, 40, Slot(1, "loud", 0.1));
            r.Merch = 8;
            Assert.That(Words.GigReport(World, s, r).Body, Does.Match(@"\D28\b"), "60 - 40 + 8");
            r.Merch = 0;
            Assert.That(Words.GigReport(World, s, r).Body, Does.Not.Contain("28"));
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
            // 12-29: then where it is.
            Assert.That(WordTemplates.BookedBody.Any(b => yes.Body.StartsWith(b.Replace("{venue}", "mixed-club").Replace("{date}", new GameDate(20).Spoken(s.Today)))), Is.True);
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
        // ---- templates: style and placeholders ----

        /// <summary>Every public string[] / string[][] field of every *WordTemplates class, by "Class.Field".</summary>
        private static Dictionary<string, List<string>> AllTemplates()
        {
            var types = typeof(Words).Assembly.GetTypes().Where(t => t.Name.EndsWith("WordTemplates", StringComparison.Ordinal)).ToList();
            Assert.That(types.Select(t => t.Name), Is.SupersetOf(new[] { "WordTemplates", "SongWordTemplates", "ReleaseWordTemplates", "LiveReleaseWordTemplates" }));
            var all = new Dictionary<string, List<string>>();
            foreach (var t in types)
            foreach (var f in t.GetFields())
            {
                var lines = new List<string>();
                var v = f.GetValue(null);
                if (v is string[] a) lines.AddRange(a);
                else if (v is string[][] aa) foreach (var x in aa) lines.AddRange(x);
                else continue;
                all[t.Name + "." + f.Name] = lines;
            }

            return all;
        }

        [Test]
        public void TemplatesAvoidBannedPhrases()
        {
            // Yaniv: no AI-sounding language. Never "landed"/"land" or "the room" (or "room" for a crowd), no em dashes.
            var all = AllTemplates().Values.SelectMany(x => x).ToList();
            Assert.That(all.Count, Is.GreaterThan(500));
            foreach (var line in all)
            {
                Assert.That(BannedWords.Find(line), Is.Null, "banned word in: " + line);
                Assert.That(line, Does.Not.Match(@"\d"), "numbers only come in through placeholders: " + line);
            }
        }

        [Test]
        public void EveryPlaceholderIsOneItsCallerFills()
        {
            // What each caller (Words, ReleaseWords, LiveReleaseWords) fills, per list. A new list must be added here.
            string[] none = { }, venue = { "venue" }, venueN = { "venue", "n" }, venueDate = { "venue", "date" }, song = { "song" }, scene = { "scene" };
            string[] money = { "fee", "costs", "net" }, rel = { "song", "scene", "n" };
            var fills = new Dictionary<string, string[]>
            {
                ["WordTemplates.Headline"] = venue, ["WordTemplates.HeadlineCutShort"] = venue, ["WordTemplates.HeadlineNothing"] = venue,
                ["WordTemplates.HeadlineGood"] = venue, ["WordTemplates.NightGood"] = venue, ["WordTemplates.Night"] = venue, ["WordTemplates.Full"] = venueN, ["WordTemplates.SoldOut"] = venueN,
                ["WordTemplates.SoldOutNoQueue"] = venue, ["WordTemplates.MoneyProfit"] = money, ["WordTemplates.MoneyLoss"] = money,
                ["WordTemplates.MoneyEven"] = money, ["WordTemplates.MoneyNoFee"] = money, ["WordTemplates.BestSong"] = new[] { "venue", "song" }, ["WordTemplates.BestSongModest"] = new[] { "venue", "song" },
                ["WordTemplates.WorstSong"] = new[] { "venue", "song" }, ["WordTemplates.BestAndWorstSame"] = song,
                ["WordTemplates.NewFaces"] = venue, ["WordTemplates.Spreading"] = new[] { "venue", "scene" }, ["WordTemplates.Promoted"] = venue,
                ["WordTemplates.BadGig"] = venue, ["WordTemplates.Drifted"] = venue, ["WordTemplates.CutShort"] = venue,
                ["WordTemplates.NothingPlayed"] = venue,
                ["WordTemplates.CtxFirstGigEver"] = venue, ["WordTemplates.CtxFirstTimeHere"] = venue, ["WordTemplates.CtxSecondTimeHere"] = venue,
                ["WordTemplates.CtxBackAgain"] = venue, ["WordTemplates.CtxRegular"] = venue, ["WordTemplates.CtxLongGapGood"] = venue,
                ["WordTemplates.CtxLongGapBad"] = venue, ["WordTemplates.CtxBiggestCrowd"] = venue, ["WordTemplates.CtxNearlySoldOut"] = venue,
                ["WordTemplates.CtxOwnFans"] = venue, ["WordTemplates.CtxStrangers"] = venue, ["WordTemplates.CtxFriends"] = venue,
                ["WordTemplates.CtxSceneWarming"] = new[] { "venue", "scene" }, ["WordTemplates.CtxWrongCrowd"] = new[] { "venue", "scene" },
                ["WordTemplates.SongCrowd"] = none, ["WordTemplates.SongWrongCrowd"] = none, ["WordTemplates.SongSkipped"] = none, ["WordTemplates.SongNotReached"] = none,
                ["WordTemplates.FirstSellOutTitle"] = none, ["WordTemplates.FirstSellOutBody"] = venueN,
                ["WordTemplates.BookedTitle"] = venue, ["WordTemplates.BookedBody"] = venueDate, ["WordTemplates.RefusedTitle"] = venue,
                ["WordTemplates.RefusedDateUnavailable"] = venueDate, ["WordTemplates.RefusedNotEnoughDraw"] = venueDate,
                ["WordTemplates.RefusedCancelledOnUs"] = venueDate, ["WordTemplates.RefusedBadLastShow"] = venueDate,
                ["WordTemplates.RefusedBadReputation"] = venueDate, ["WordTemplates.RefusedNone"] = venueDate,
                ["WordTemplates.RepDamagedTitle"] = none, ["WordTemplates.RepDamagedBody"] = none,
                ["WordTemplates.CancelTitle"] = venue, ["WordTemplates.CancelEarly"] = new[] { "venue", "date", "cost" },
                ["WordTemplates.CancelLate"] = new[] { "venue", "date", "cost" },

                ["SongWordTemplates.NotYetPerformed"] = none, ["SongWordTemplates.TooEarly"] = none, ["SongWordTemplates.Favourite"] = none,
                ["SongWordTemplates.MostRecognizable"] = none, ["SongWordTemplates.UnknownOutside"] = none, ["SongWordTemplates.Beyond"] = none,
                ["SongWordTemplates.FrequentRare"] = none, ["SongWordTemplates.Crossover"] = none, ["SongWordTemplates.Neutral"] = none,

                ["ReleaseWordTemplates.ReleasedTitle"] = rel, ["ReleaseWordTemplates.ReleasedBody"] = rel,
                ["ReleaseWordTemplates.SparkSource"] = none, ["ReleaseWordTemplates.SparkTitle"] = rel,
                ["ReleaseWordTemplates.BecauseOf"] = rel, ["ReleaseWordTemplates.CatchingOnTitle"] = rel, ["ReleaseWordTemplates.CatchingOnBody"] = new[] { "song", "scene", "n", "source" },
                ["ReleaseWordTemplates.SparkBody"] = new[] { "song", "scene", "n", "source" },
                ["ReleaseWordTemplates.RadioAddedTitle"] = rel, ["ReleaseWordTemplates.RadioAddedBody"] = rel,
                ["ReleaseWordTemplates.RadioAddedUnpitchedBody"] = rel,
                ["ReleaseWordTemplates.RadioDroppedTitle"] = new[] { "song", "scene", "n", "weeks" },
                ["ReleaseWordTemplates.RadioDroppedBody"] = new[] { "song", "scene", "n", "weeks" },

                ["LiveReleaseWordTemplates.SungBackTitle"] = none, ["LiveReleaseWordTemplates.SungBackBody"] = new[] { "song", "venue" },
                ["LiveReleaseWordTemplates.SungBackLine"] = song, ["LiveReleaseWordTemplates.FirstPlayCaughtOnLine"] = song,

                ["AlbumWordTemplates.Lead"] = none, ["AlbumWordTemplates.Also"] = none, ["AlbumWordTemplates.Neutral"] = none,
                ["AlbumWordTemplates.Shape"] = none, ["AlbumWordTemplates.Length"] = none, ["AlbumWordTemplates.SuggestMood"] = none,
                ["AlbumWordTemplates.SuggestScene"] = new[] { "scene" }, ["AlbumWordTemplates.SuggestRange"] = none,
                ["AlbumWordTemplates.SuggestSound"] = none,
                ["AlbumWordTemplates.ArtistCapRefusal"] = new[] { "nth", "artist", "record", "max" },
                ["AlbumWordTemplates.ArtistCapNote"] = new[] { "nth", "artist", "record" },
                ["AlbumWordTemplates.AlreadyOn"] = new[] { "song", "record" },
                ["AlbumWordTemplates.ReviewPlain"] = new[] { "record", "song", "band" },
                ["AlbumWordTemplates.ReviewFan"] = new[] { "record", "song", "band" },
                ["AlbumWordTemplates.ReviewCritic"] = new[] { "record", "song", "band" },
                ["AlbumWordTemplates.EraNames"] = new[] { "record" },
                ["AnnounceWordTemplates.AlbumTitle"] = new[] { "record" }, ["AnnounceWordTemplates.AlbumBody"] = new[] { "record" },
                ["AnnounceWordTemplates.QuietBody"] = new[] { "record" }, ["AnnounceWordTemplates.ComebackTitle"] = new[] { "record" },
                ["AnnounceWordTemplates.ComebackBody"] = new[] { "record", "years" }, ["AnnounceWordTemplates.TourTitle"] = new string[0],
                ["AnnounceWordTemplates.TourBody"] = new string[0], ["AnnounceWordTemplates.ComebackTourBody"] = new[] { "years" },
                ["AudienceWordTemplates.DevotedCore"] = new[] { "n" }, ["AudienceWordTemplates.DevotedFew"] = new string[0],
                ["AudienceWordTemplates.EraFound"] = new[] { "era" }, ["AudienceWordTemplates.LiveFavourite"] = new[] { "song" },
                ["AudienceWordTemplates.BeyondScene"] = new[] { "scene" }, ["AudienceWordTemplates.GoneQuiet"] = new string[0],
                ["AudienceWordTemplates.MostlyCasual"] = new string[0], ["AudienceWordTemplates.Headline"] = new[] { "n" },
                ["MoneyWordTemplates.SingleTitle"] = new[] { "title" }, ["MoneyWordTemplates.SingleBody"] = new[] { "title" }, ["MoneyWordTemplates.RecordTitle"] = new[] { "title" }, ["MoneyWordTemplates.RecordBody"] = new[] { "title" },
                ["MoneyWordTemplates.BasicTitle"] = new string[0], ["MoneyWordTemplates.BasicBody"] = new string[0], ["MoneyWordTemplates.ProTitle"] = new string[0], ["MoneyWordTemplates.ProBody"] = new string[0], ["MoneyWordTemplates.JobsTitle"] = new string[0], ["MoneyWordTemplates.JobsBody"] = new string[0],
                ["MoneyWordTemplates.DoorProfit"] = money, ["MoneyWordTemplates.DoorLoss"] = money, ["MoneyWordTemplates.DoorEven"] = money, ["MoneyWordTemplates.PromoterPaid"] = money, ["MoneyWordTemplates.Merch"] = new[] { "merch" }, ["MoneyWordTemplates.NightUp"] = new[] { "total" }, ["MoneyWordTemplates.NightDown"] = new[] { "total" },
                ["MoneyWordTemplates.BudgetStoppedTitle"] = new[] { "title" }, ["MoneyWordTemplates.BudgetStoppedBody"] = new[] { "title", "pounds" },
                ["StudioWordTemplates.GigInTheWay"] = new[] { "date", "free" },
                ["WordTemplates.RefusedInTheStudio"] = venueDate,
                ["WordTemplates.RefusedCantCoverCosts"] = venueDate,
                ["WordTemplates.RefusedPlayedHereLately"] = venueDate,
                ["LiveReleaseWordTemplates.SungBackLateTitle"] = none, ["LiveReleaseWordTemplates.SungBackLateBody"] = new[] { "song", "venue" },
                ["LiveReleaseWordTemplates.SungBackOverlookedTitle"] = none, ["LiveReleaseWordTemplates.SungBackOverlookedBody"] = new[] { "song", "venue" },
                ["RecordWordTemplates.Popularity"] = none, ["RecordWordTemplates.Standing"] = none,
                ["GigNightWordTemplates.Opener"] = none, ["GigNightWordTemplates.Start"] = none, ["GigNightWordTemplates.YourTurn"] = none,
                ["GigNightWordTemplates.During"] = none, ["GigNightWordTemplates.End"] = none, ["GigNightWordTemplates.DuringUnknown"] = none,
                ["GigNightWordTemplates.VibeLevels"] = none, ["GigNightWordTemplates.SetOver"] = none,
                // V4 set order: the report fills {song} and {scene} on every order line; the setlist hint fills {scene}.
                ["SetOrderWordTemplates.OpenerGood"] = song, ["SetOrderWordTemplates.OpenerBad"] = song,
                ["SetOrderWordTemplates.CloserGood"] = song, ["SetOrderWordTemplates.CloserBad"] = song,
                ["SetOrderWordTemplates.TiredQuiet"] = scene, ["SetOrderWordTemplates.TiredLoud"] = scene, ["SetOrderWordTemplates.TiredOther"] = scene,
                ["SetOrderWordTemplates.EnjoyedLoud"] = scene, ["SetOrderWordTemplates.EnjoyedQuiet"] = scene, ["SetOrderWordTemplates.EnjoyedCatchy"] = scene,
                ["SetOrderWordTemplates.HintTiredQuiet"] = scene, ["SetOrderWordTemplates.HintTiredLoud"] = scene,
                ["SetOrderWordTemplates.HintCloserEpic"] = scene, ["SetOrderWordTemplates.HintCloserSingAlong"] = scene,
                ["SetOrderWordTemplates.HintCloserHeartfelt"] = scene, ["SetOrderWordTemplates.HintCloserLoud"] = scene,
                ["SetOrderWordTemplates.HintQuietOpener"] = none,

                // T47 album news and story (AlbumNews, AlbumStoryModel, Career.ReputationWords / IdentityWords).
                ["AlbumNewsWordTemplates.ReleasedTitle"] = new[] { "record", "kind" },
                ["AlbumNewsWordTemplates.ReleasedTried"] = new[] { "n", "record", "kind" },
                ["AlbumNewsWordTemplates.OpenerStrong"] = song, ["AlbumNewsWordTemplates.OpenerWeak"] = song,
                ["AlbumNewsWordTemplates.AdvanceHelped"] = song, ["AlbumNewsWordTemplates.FollowUp"] = new[] { "prev", "record" },
                ["AlbumNewsWordTemplates.ReviewsNone"] = none, ["AlbumNewsWordTemplates.ReviewsIntroOne"] = none,
                ["AlbumNewsWordTemplates.ReviewsIntroMany"] = new[] { "n" },
                ["AlbumNewsWordTemplates.ReviewsMore"] = new[] { "n" },
                ["AlbumNewsWordTemplates.ReviewsTitleOne"] = new[] { "pub", "record" },
                ["AlbumNewsWordTemplates.ReviewsTitleMany"] = new[] { "n", "record" },
                ["AlbumNewsWordTemplates.ReviewsLateIntro"] = none,
                ["AlbumNewsWordTemplates.ChampionLine"] = new[] { "pub" }, ["AlbumNewsWordTemplates.SouredLine"] = new[] { "pub" },
                ["AlbumNewsWordTemplates.ChampionTitle"] = new[] { "pub" }, ["AlbumNewsWordTemplates.ChampionBody"] = new[] { "pub", "record" },
                ["AlbumNewsWordTemplates.SurpriseTitle"] = new[] { "song", "record" },
                ["AlbumNewsWordTemplates.SurpriseBody"] = new[] { "song", "nth", "single", "record" },
                ["AlbumNewsWordTemplates.RisingTitle"] = new[] { "record", "n" }, ["AlbumNewsWordTemplates.RisingBody"] = new[] { "record", "n" },
                ["AlbumNewsWordTemplates.FallingTitle"] = new[] { "record" }, ["AlbumNewsWordTemplates.FallingBody"] = new[] { "record", "n", "peak" },
                ["AlbumNewsWordTemplates.AdvanceTitle"] = new[] { "song", "record" },
                ["AlbumNewsWordTemplates.AdvanceBody"] = new[] { "song", "record", "kind" },
                ["AlbumNewsWordTemplates.EraTitle"] = new[] { "era" }, ["AlbumNewsWordTemplates.EraBody"] = new[] { "era", "oldera", "record" },
                ["AlbumNewsWordTemplates.ArticleTitle"] = new[] { "pub", "record" },
                ["AlbumNewsWordTemplates.ArticleBody"] = new[] { "pub", "record", "years" },
                ["AlbumNewsWordTemplates.DriftingTitle"] = new[] { "scene" }, ["AlbumNewsWordTemplates.DriftingBody"] = new[] { "n", "scene", "record" },
                ["AlbumNewsWordTemplates.ReturnedTitle"] = new[] { "scene" }, ["AlbumNewsWordTemplates.ReturnedBody"] = new[] { "n", "scene", "record" },
                ["AlbumNewsWordTemplates.FormatWords"] = none, ["AlbumNewsWordTemplates.AttentionWords"] = none,
                ["AlbumNewsWordTemplates.AcclaimWords"] = none, ["AlbumNewsWordTemplates.AcclaimSplit"] = none,
                ["AlbumNewsWordTemplates.SeenNow"] = none, ["AlbumNewsWordTemplates.EraPart"] = new[] { "era" },
                ["AlbumNewsWordTemplates.EraDeparture"] = new[] { "era" }, ["AlbumNewsWordTemplates.ReputationWords"] = new[] { "scene" },
                ["AlbumNewsWordTemplates.KnownForOld"] = new[] { "era" }, ["AlbumNewsWordTemplates.KnownForOther"] = none,
                ["AlbumNewsWordTemplates.StoryAdvance"] = song, ["AlbumNewsWordTemplates.StoryReleased"] = new[] { "record", "kind" },
                ["AlbumNewsWordTemplates.StoryReview"] = new[] { "pub" }, ["AlbumNewsWordTemplates.StoryLateReview"] = new[] { "pub" },
                ["AlbumNewsWordTemplates.StoryChampion"] = new[] { "pub" }, ["AlbumNewsWordTemplates.StorySoured"] = new[] { "pub" },
                ["AlbumNewsWordTemplates.StoryPeak"] = new[] { "n" }, ["AlbumNewsWordTemplates.StorySurprise"] = song,
                ["AlbumNewsWordTemplates.StoryLater"] = song, ["AlbumNewsWordTemplates.StoryRediscovered"] = none,
                ["AlbumNewsWordTemplates.StoryReassessed"] = new[] { "pub", "years" },
                ["AlbumNewsWordTemplates.StoryEraStart"] = new[] { "era" }, ["AlbumNewsWordTemplates.StoryEraJoined"] = new[] { "era" },
            };

            foreach (var kv in AllTemplates())
            {
                Assert.That(fills.ContainsKey(kv.Key), Is.True, kv.Key + " has no entry: say which placeholders its caller fills");
                foreach (var line in kv.Value)
                {
                    foreach (Match m in Regex.Matches(line, @"\{([^}]*)\}"))
                        Assert.That(fills[kv.Key], Does.Contain(m.Groups[1].Value), kv.Key + ": {" + m.Groups[1].Value + "} is never filled in: " + line);
                    Assert.That(line.Count(c => c == '{'), Is.EqualTo(line.Count(c => c == '}')), "unbalanced braces: " + line);
                }
            }
        }

        [Test]
        public void KeyLinesCarryTheirFacts()
        {
            void Every(IEnumerable<string> lines, string must, string what)
            {
                foreach (var l in lines) Assert.That(l, Does.Contain(must), what + ": " + l);
            }

            Every(WordTemplates.SoldOut, "{n}", "says how many were turned away");
            foreach (var l in WordTemplates.SoldOut)
                Assert.That(Regex.IsMatch(l, "sold out|full|turned away", RegexOptions.IgnoreCase), Is.True, "says it sold out: " + l);
            Every(WordTemplates.Full.SelectMany(x => x), "{n}", "says how many came");
            Every(WordTemplates.MoneyProfit, "{net}", "says the profit");
            Every(WordTemplates.MoneyLoss, "{net}", "says the loss");
            Every(WordTemplates.MoneyNoFee, "{costs}", "says the costs");
            Every(MoneyWordTemplates.DoorProfit, "{net}", "says the profit");
            Every(MoneyWordTemplates.DoorLoss, "{net}", "says the loss");
            Every(MoneyWordTemplates.PromoterPaid, "{fee}", "says the pay");
            Every(MoneyWordTemplates.Merch, "{merch}", "says the merch");
            Every(WordTemplates.BestSong.Concat(WordTemplates.BestSongModest), "{song}", "names the song");
            Every(WordTemplates.WorstSong, "{song}", "names the song");
            Every(WordTemplates.Headline.SelectMany(x => x).Concat(WordTemplates.HeadlineCutShort).Concat(WordTemplates.HeadlineNothing), "{venue}", "names the venue");
            Every(WordTemplates.FirstSellOutBody, "{venue}", "names the venue");
            Every(WordTemplates.FirstSellOutBody, "{n}", "says how many were turned away");
            Every(WordTemplates.BookedBody, "{venue}", "names the venue");
            Every(WordTemplates.Spreading, "{scene}", "names the scene");
            Every(WordTemplates.CtxSceneWarming, "{scene}", "names the scene");
            Every(ReleaseWordTemplates.ReleasedBody.SelectMany(x => x), "{n} listens", "says the listens");
            Every(ReleaseWordTemplates.SparkBody, "{source}", "names who picked it up");
            Every(LiveReleaseWordTemplates.SungBackLine.Concat(LiveReleaseWordTemplates.FirstPlayCaughtOnLine), "{song}", "names the song");

            // T47: album news names its record, publication, song and the facts behind it.
            Every(AlbumNewsWordTemplates.ReleasedTried.Take(3).SelectMany(x => x), "{n}", "says how many tried it");
            Every(AlbumNewsWordTemplates.ChampionBody, "{pub}", "names the publication");
            Every(AlbumNewsWordTemplates.ChampionBody, "{record}", "names the record");
            Every(AlbumNewsWordTemplates.SurpriseBody, "{song}", "names the song");
            Every(AlbumNewsWordTemplates.SurpriseBody, "{single}", "names the single it outdid");
            Every(AlbumNewsWordTemplates.RisingBody.Concat(AlbumNewsWordTemplates.FallingBody), "{n}", "says the set point");
            Every(AlbumNewsWordTemplates.FallingBody, "{peak}", "says the peak");
            Every(AlbumNewsWordTemplates.AdvanceBody, "{song}", "names the single");
            Every(AlbumNewsWordTemplates.EraBody, "{era}", "names the new era");
            Every(AlbumNewsWordTemplates.EraBody, "{oldera}", "names what came before");
            Every(AlbumNewsWordTemplates.ArticleBody.SelectMany(x => x), "{pub}", "names who wrote it");
            Every(AlbumNewsWordTemplates.ArticleBody.SelectMany(x => x), "{record}", "names the record");
            Every(AlbumNewsWordTemplates.ArticleBody.SelectMany(x => x), "{years}", "says how long on");
            Every(AlbumNewsWordTemplates.DriftingBody.Concat(AlbumNewsWordTemplates.ReturnedBody), "{scene}", "names the scene");
            Every(AlbumNewsWordTemplates.DriftingBody.Concat(AlbumNewsWordTemplates.ReturnedBody), "{record}", "names the release");
            Every(AlbumNewsWordTemplates.DriftingBody.Concat(AlbumNewsWordTemplates.ReturnedBody), "{n}", "says how many");
            Every(AlbumNewsWordTemplates.KnownForOld, "{era}", "names the era");
            foreach (var pool in AlbumNewsWordTemplates.ReleasedTried) Assert.That(pool.Length, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void ListsReadOftenHaveRealVariety()
        {
            foreach (var pool in WordTemplates.Headline) Assert.That(pool.Length, Is.GreaterThanOrEqualTo(10));
            foreach (var pool in WordTemplates.Night) Assert.That(pool.Length, Is.GreaterThanOrEqualTo(12));
            foreach (var pool in WordTemplates.Full) Assert.That(pool.Length, Is.GreaterThanOrEqualTo(10));
            foreach (var pool in WordTemplates.SongCrowd) Assert.That(pool.Length, Is.GreaterThanOrEqualTo(10));
            foreach (var pool in ReleaseWordTemplates.ReleasedBody) Assert.That(pool.Length, Is.GreaterThanOrEqualTo(10));
            Assert.That(WordTemplates.BestSong.Length, Is.GreaterThanOrEqualTo(10));
            Assert.That(WordTemplates.WorstSong.Length, Is.GreaterThanOrEqualTo(10));
            Assert.That(WordTemplates.MoneyProfit.Length, Is.GreaterThanOrEqualTo(10));
            Assert.That(ReleaseWordTemplates.SparkBody.Length, Is.GreaterThanOrEqualTo(10));
            Assert.That(ReleaseWordTemplates.RadioAddedBody.Length, Is.GreaterThanOrEqualTo(10));
            foreach (var kv in AllTemplates())
                Assert.That(kv.Value.Distinct().Count(), Is.EqualTo(kv.Value.Count), kv.Key + " has a duplicate line");
        }

        // ---- repetition across reports ----

        private static Message Posted(int gigId, GigReportText t) => new Message { Kind = "gig", GigId = gigId, Title = t.Headline, Body = t.Body };

        private static string Used(string[] pool, string text) => pool.FirstOrDefault(p => WordVariety.UsedIn(p, text));

        [Test]
        public void ConsecutiveReportsDontRepeatTheirWording()
        {
            var s = Band();
            var night = WordTemplates.Night[(int) ReactionBand.Storm];
            var best = WordTemplates.BestSong;
            var history = new List<(string headline, string night, string best)>();
            for (int id = 1; id <= 40; id++)
            {
                var report = Words.GigReport(World, s, Great(id));
                Assert.That(Words.GigReport(World, s, Great(id)).Body, Is.EqualTo(report.Body), "still deterministic");
                var entry = (report.Headline, Used(night, report.Body), Used(best, report.Body));
                Assert.That(entry.Item2, Is.Not.Null);
                Assert.That(entry.Item3, Is.Not.Null);
                foreach (var prev in history.Skip(Math.Max(0, history.Count - WordVariety.GigMemory)))
                {
                    Assert.That(entry.Headline, Is.Not.EqualTo(prev.headline), "headline repeated within " + WordVariety.GigMemory + " gigs");
                    Assert.That(entry.Item2, Is.Not.EqualTo(prev.night), "night line repeated");
                    Assert.That(entry.Item3, Is.Not.EqualTo(prev.best), "best-song line repeated");
                }

                history.Add(entry);
                s.Inbox.Add(Posted(id, report));
                s.Inbox.Add(new Message { Kind = "booking", Title = "noise", Body = "not a gig report" });
            }

            // over 40 gigs most of each pool gets used
            Assert.That(history.Select(h => h.headline).Distinct().Count(), Is.GreaterThanOrEqualTo(10));
            Assert.That(history.Select(h => h.night).Distinct().Count(), Is.GreaterThanOrEqualTo(12));
        }

        [Test]
        public void AReportReadsTheSameLaterOn()
        {
            // re-reading an old gig with a later state (more gigs and messages) gives the same words
            var s = Band();
            GigReportText third = null;
            for (int id = 1; id <= 8; id++)
            {
                var r = Great(id);
                var report = Words.GigReport(World, s, r);
                if (id == 3) third = report;
                s.Gigs.Add(r.Record);
                s.Inbox.Add(Posted(id, report));
            }

            var again = Words.GigReport(World, s, Great(3));
            Assert.That(again.Headline, Is.EqualTo(third.Headline));
            Assert.That(again.Body, Is.EqualTo(third.Body));
        }

        [Test]
        public void VarietyPrefersUnusedThenOldest()
        {
            string[] pool = { "{song} went off.", "{song} fell flat.", "{song} was fine." };
            Assert.That(WordVariety.UsedIn("{song} went off.", "Loud went off. Then home."), Is.True);
            Assert.That(WordVariety.UsedIn("{n} people packed into {venue}.", "120 people packed into The Windmill."), Is.True);
            Assert.That(WordVariety.UsedIn("{n} people packed into {venue}.", "people came"), Is.False);
            Assert.That(WordVariety.UsedIn("{song}.", "anything."), Is.False, "too short to tell");

            for (ulong seed = 1; seed <= 30; seed++)
            {
                var rng = Rng.For(seed, "t");
                Assert.That(WordVariety.Pick(pool, ref rng, new[] { "A went off.", "B fell flat." }), Is.EqualTo("{song} was fine."));
                rng = Rng.For(seed, "t");
                Assert.That(WordVariety.Pick(pool, ref rng, new[] { "C was fine.", "A went off.", "B fell flat." }), Is.EqualTo("{song} fell flat."), "all used: the oldest");
            }

            var a = Rng.For(5, "x");
            var b = Rng.For(5, "x");
            WordVariety.Pick(pool, ref a, new[] { "A went off." });
            WordVariety.Pick(pool, ref b, null);
            Assert.That(a.NextULong(), Is.EqualTo(b.NextULong()), "one draw per pick, history or not");
        }

        [Test]
        public void SongsInOneSetDontShareWords()
        {
            var r = Gig(7, 0.62, 100, 130, 60, 40, Slot(1, "loud", 0.8), Slot(2, "quiet", 0.8), Slot(3, "hook", 0.8));
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var words = Words.GigReport(World, Band(seed), r).Songs.Select(x => x.Words).ToList();
                Assert.That(words.Distinct().Count(), Is.EqualTo(3), string.Join(" / ", words));
            }
        }

        [Test]
        public void ReleaseMessagesAvoidRecentWording()
        {
            var bodies = new List<string>();
            var s = Band();
            foreach (var pool in new[] { ReleaseWordTemplates.RadioAddedBody })
            {
                for (int i = 0; i < 6; i++)
                {
                    var rng = Rng.For(s.Seed, "release-words", i);
                    var recent = WordVariety.Recent(s, m => m.Kind == "release", WordVariety.OtherMemory);
                    string line = WordVariety.Pick(pool, ref rng, recent).Replace("{song}", "Loud").Replace("{scene}", "punk");
                    Assert.That(bodies, Does.Not.Contain(line));
                    bodies.Add(line);
                    s.Inbox.Add(new Message { Kind = "release", Title = "t", Body = line });
                }
            }
        }

        // ---- context lines ----

        private static bool Says(string body, string[] pool, string scene = "punk") =>
            pool.Any(p => body.Contains(p.Replace("{venue}", "punk-pub").Replace("{scene}", scene)));

        private static readonly string[][] Context =
        {
            WordTemplates.CtxFirstGigEver, WordTemplates.CtxFirstTimeHere, WordTemplates.CtxSecondTimeHere, WordTemplates.CtxBackAgain,
            WordTemplates.CtxRegular, WordTemplates.CtxLongGapGood, WordTemplates.CtxLongGapBad, WordTemplates.CtxBiggestCrowd,
            WordTemplates.CtxNearlySoldOut, WordTemplates.CtxOwnFans, WordTemplates.CtxStrangers, WordTemplates.CtxFriends,
            WordTemplates.CtxSceneWarming,
        };

        private static GigRecord Earlier(int id, string venue, int day, int attendance = 30) =>
            new GigRecord { Id = id, VenueId = venue, Date = new GameDate(day), Attendance = attendance, Capacity = 100 };

        private static GigResult On(GigResult r, int day)
        {
            r.Record.Date = new GameDate(day);
            return r;
        }

        [Test]
        public void TheFirstGigEverSaysSo()
        {
            Assert.That(Says(Words.GigReport(World, Band(), Great()).Body, WordTemplates.CtxFirstGigEver), Is.True);
        }

        [Test]
        public void AFirstVisitAndARegularHauntReadDifferently()
        {
            var elsewhere = Seeded(Band(), s => s.Gigs.Add(Earlier(1, "mixed-club", 10)));
            Assert.That(Says(Words.GigReport(World, elsewhere, On(Great(9), 20)).Body, WordTemplates.CtxFirstTimeHere), Is.True);

            var regular = Seeded(Band(), s =>
            {
                for (int i = 1; i <= 5; i++) s.Gigs.Add(Earlier(i, "punk-pub", i * 7, 100 + i));
            });
            int mentioned = 0;
            for (int id = 10; id < 40; id++)
            {
                var body = Words.GigReport(World, regular, On(Great(id), 40)).Body;
                Assert.That(Says(body, WordTemplates.CtxFirstTimeHere), Is.False);
                if (Says(body, WordTemplates.CtxRegular)) mentioned++;
            }

            Assert.That(mentioned, Is.GreaterThan(5).And.LessThan(30), "a regular haunt is mentioned some of the time, not every time");

            var second = Seeded(Band(), s => s.Gigs.Add(Earlier(1, "punk-pub", 10, 200)));
            var seconds = Enumerable.Range(10, 20).Count(id => Says(Words.GigReport(World, second, On(Great(id), 20)).Body, WordTemplates.CtxSecondTimeHere));
            Assert.That(seconds, Is.GreaterThan(0));
        }

        [Test]
        public void TheFirstGigInAWhileSaysHowItWent()
        {
            var s = Seeded(Band(), x => x.Gigs.Add(Earlier(1, "punk-pub", 10)));
            Assert.That(Says(Words.GigReport(World, s, On(Great(9), 10 + Words.LongGapDays)).Body, WordTemplates.CtxLongGapGood), Is.True);
            Assert.That(Says(Words.GigReport(World, s, On(Bad(9), 10 + Words.LongGapDays)).Body, WordTemplates.CtxLongGapBad), Is.True);
            Assert.That(Says(Words.GigReport(World, s, On(Great(9), 10 + Words.LongGapDays - 1)).Body,
                WordTemplates.CtxLongGapGood.Concat(WordTemplates.CtxLongGapBad).ToArray()), Is.False);
        }

        [Test]
        public void TheBiggestCrowdSoFarIsNoticed()
        {
            var s = Seeded(Band(), x => { x.Gigs.Add(Earlier(1, "mixed-club", 5, 40)); x.Gigs.Add(Earlier(2, "mixed-club", 12, 60)); });
            Assert.That(Says(Words.GigReport(World, s, On(Great(9), 20)).Body, WordTemplates.CtxBiggestCrowd), Is.True);
            var bigger = Seeded(s, x => x.Gigs.Add(Earlier(3, "mixed-club", 15, 250)));
            Assert.That(Says(Words.GigReport(World, bigger, On(Great(9), 20)).Body, WordTemplates.CtxBiggestCrowd), Is.False);
        }

        [Test]
        public void ANearSellOutIsNoticed()
        {
            var s = Seeded(Band(), x => { x.Gigs.Add(Earlier(1, "mixed-club", 5, 200)); x.Gigs.Add(Earlier(2, "mixed-club", 12, 200)); });
            var near = Gig(9, 0.4, 90, 90, 60, 40, Slot(1, "loud", 0.5), Slot(2, "quiet", 0.3));
            Assert.That(Says(Words.GigReport(World, s, On(near, 20)).Body, WordTemplates.CtxNearlySoldOut), Is.True);
        }

        [Test]
        public void WhoCameColoursTheReport()
        {
            var s = Seeded(Band(), x => x.Gigs.Add(Earlier(1, "mixed-club", 5, 500)));
            var mates = Gig(9, 0.4, 40, 40, 60, 40, Slot(1, "loud", 0.5), Slot(2, "quiet", 0.3));
            mates.Crowd.Segments.Clear();
            mates.Crowd.Segments.Add(new CrowdSegment { Group = CrowdGroup.Friends, Count = 30 });
            mates.Crowd.Segments.Add(new CrowdSegment { SceneId = "punk", Group = CrowdGroup.Local, Count = 10 });
            Assert.That(Says(Words.GigReport(World, s, On(mates, 10)).Body, WordTemplates.CtxFriends), Is.True);

            var warming = Add(Gig(9, 0.4, 40, 40, 60, 40, Slot(1, "loud", 0.5), Slot(2, "quiet", 0.3)),
                new SceneFanChange { SceneId = "punk", DevotedBefore = 4, CasualBefore = 8, CasualAfter = 14, DevotedAfter = 4, NewCasual = 2 });
            Assert.That(Says(Words.GigReport(World, s, On(warming, 10)).Body, WordTemplates.CtxSceneWarming), Is.True);

            int fans = 0, strangers = 0;
            for (int id = 10; id < 40; id++)
            {
                var own = Gig(id, 0.4, 40, 40, 60, 40, Slot(1, "loud", 0.5), Slot(2, "quiet", 0.3));
                own.Crowd.Segments.Clear();
                own.Crowd.Segments.Add(new CrowdSegment { SceneId = "punk", Group = CrowdGroup.Devoted, Count = 35 });
                own.Crowd.Segments.Add(new CrowdSegment { SceneId = "punk", Group = CrowdGroup.Local, Count = 5 });
                var body = Words.GigReport(World, s, On(own, 10)).Body;
                if (Says(body, WordTemplates.CtxOwnFans)) fans++;
                Assert.That(Says(body, WordTemplates.CtxStrangers), Is.False);
                if (Says(Words.GigReport(World, s, On(Gig(id, 0.4, 40, 40, 60, 40, Slot(1, "loud", 0.5)), 10)).Body, WordTemplates.CtxStrangers)) strangers++;
            }

            Assert.That(fans, Is.GreaterThan(0));
            Assert.That(strangers, Is.GreaterThan(0));
        }

        [Test]
        public void NoMoreThanTwoContextLines()
        {
            var s = Seeded(Band(), x =>
            {
                for (int i = 1; i <= 6; i++) x.Gigs.Add(Earlier(i, "punk-pub", i * 2, 10));
            });
            for (int id = 10; id < 40; id++)
            {
                var r = On(Great(id), 100);
                var body = Words.GigReport(World, s, r).Body;
                int lines = Context.Count(pool => Says(body, pool));
                Assert.That(lines, Is.LessThanOrEqualTo(2), body);
                Assert.That(Says(body, WordTemplates.CtxLongGapGood), Is.True, "the long gap wins the where-and-when slot");
                Assert.That(Says(body, WordTemplates.CtxBiggestCrowd), Is.True, "the record crowd wins the who-came slot");
            }
        }
    }
}
