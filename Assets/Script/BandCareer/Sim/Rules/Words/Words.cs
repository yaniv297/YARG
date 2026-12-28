using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace BandCareer.Sim
{
    public enum ReactionBand { Storm, Warm, Fine, Flat, Poor, Lost }

    public enum FullBand { Packed, Busy, Fair, Thin, Empty }

    /// <summary>A title and a body, ready for the inbox or a screen.</summary>
    public sealed class WordsMessage
    {
        public string Title;
        public string Body;
    }

    public sealed class SongCrowdLine
    {
        public string SongKey;
        public string Title;
        /// <summary>E.g. "went down a storm". Words only.</summary>
        public string Words;
    }

    public sealed class GigReportText
    {
        public string Headline;
        /// <summary>One short paragraph.</summary>
        public string Body;
        /// <summary>The same night in fifteen to twenty-five words, for the glance view and the inbox.</summary>
        public string Short;
        public List<SongCrowdLine> Songs = new List<SongCrowdLine>();
    }

    /// <summary>
    /// Turns the simulation's hidden values into words (S1-rules 4.8). Pure: wording is picked by seeded RNG from stable ids
    /// (seed + gig id / song key / booking), so the same inputs always read the same, even after a save and reload.
    /// Thresholds live in tuning.json ("words"); sentences live in WordTemplates.cs.
    /// </summary>
    public static partial class Words
    {
        // ---- gig report ----

        /// <summary>A gig is "the first in a while" after this many days without one.</summary>
        public const int LongGapDays = 35;
        /// <summary>Not sold out but at least this share of capacity: "nearly sold out".</summary>
        public const double NearlySoldOutShare = 0.85;
        /// <summary>Crowd shares for the "who came" lines.</summary>
        public const double FriendsShare = 0.5, OwnFansShare = 0.6, StrangersShare = 0.8;
        /// <summary>A scene "warms" when fans it already had (at least the minimum) grew by this share tonight.</summary>
        public const int WarmingMinFans = 5;
        public const double WarmingGrowth = 0.25;
        /// <summary>Earlier gigs at a venue before it counts as a regular haunt.</summary>
        public const int RegularVenueGigs = 4;
        /// <summary>How often the common context lines (return visits, fans or strangers) are mentioned when they apply.</summary>
        public const double CommonContextChance = 0.5;

        /// <summary>
        /// The headline, paragraph and per-song words for a played gig. <paramref name="state"/> is the state after the gig
        /// (or any later state of the same band): only its seed, repertoire, gig history and inbox are read, and only the
        /// parts from before this gig (gig ids are handed out in order), so a later re-read gives the same words.
        /// The wording steers away from the band's last few gig reports (<see cref="WordVariety"/>), and adds at most two
        /// context lines: one about where and when (first gig, first time here, a regular haunt, the first gig in a while)
        /// and one about who came (biggest crowd, nearly sold out, a scene warming up, mates, fans or strangers).
        /// </summary>
        public static GigReportText GigReport(World world, CareerState state, GigResult r)
        {
            var t = world.Tuning.Words;
            var venue = world.City.Venue(r.Record.VenueId);
            int gigId = r.Record.Id;
            string currency = world.City.Currency ?? "";
            var rng = Rng.For(state.Seed, "words", "gig", gigId);
            var recent = WordVariety.RecentGigReports(state, gigId);
            var text = new GigReportText();
            bool played = r.Slots.Any(s => s.Reaction != null);
            var band = ReactionBandOf(t, r.Reaction);
            string v = venue.Name;
            // The better half of an ordinary night is a good night, and reads like one (Yaniv, 2026-12-17).
            bool good = band == ReactionBand.Fine && r.Reaction >= (t.ReactionFine + t.ReactionWarm) / 2;

            string Say(string[] pool, string n = null, string song = null, string scene = null) =>
                Fill(WordVariety.Pick(pool, ref rng, recent), venue: v, n: n, song: song, scene: scene);

            // headline
            if (r.CutShort) text.Headline = Say(WordTemplates.HeadlineCutShort);
            else if (!played) text.Headline = Say(WordTemplates.HeadlineNothing);
            else text.Headline = Say(good ? WordTemplates.HeadlineGood : WordTemplates.Headline[(int) band]);

            var parts = new List<string>();
            int att = r.Crowd.Attendance;
            var earlier = state.Gigs.Where(g => g.Id < gigId).OrderBy(g => g.Id).ToList();

            // where and when (optional)
            var when = WhereAndWhen(earlier, r, band, played, ref rng);
            if (when != null) parts.Add(Say(when));

            // how the night went
            parts.Add(Say(!played ? WordTemplates.NothingPlayed : good ? WordTemplates.NightGood : WordTemplates.Night[(int) band]));

            // good playing, the wrong crowd: say so, so a cold night doesn't read as if the playing didn't count
            var wrong = played && band >= ReactionBand.Flat ? WrongCrowdScene(world, r) : null;
            if (wrong != null) parts.Add(Say(WordTemplates.CtxWrongCrowd, scene: SceneName(world, wrong)));

            // how full it was
            var full = FullBandOf(t, att, venue.Capacity);
            string attN = att.ToString("N0", CultureInfo.InvariantCulture);
            parts.Add(Say(WordTemplates.Full[(int) full], n: attN));
            if (r.Crowd.SoldOut)
            {
                int turned = r.Crowd.TurnedAway;
                parts.Add(turned > 0 ? Say(WordTemplates.SoldOut, n: turned.ToString("N0", CultureInfo.InvariantCulture)) : Say(WordTemplates.SoldOutNoQueue));
            }

            // the new-fans line names the scene that grew most; the "who came" line won't name it again
            var top = r.Fans.Where(f => f.NewCasual >= t.NewFansHandful).OrderByDescending(f => f.NewCasual).ThenBy(f => f.SceneId, StringComparer.Ordinal).FirstOrDefault();

            // who came (optional)
            if (played)
            {
                var who = WhoCame(world, earlier, r, venue, top?.SceneId, ref rng, out string warmScene);
                if (who != null) parts.Add(Say(who, scene: warmScene));
            }

            // money
            parts.Add(MoneyLine(state, currency, r, ref rng, recent));

            // notable songs
            var heard = r.Slots.Where(s => s.Reaction != null && s.Performance.Outcome != SlotOutcome.Skipped).ToList();
            if (heard.Count >= 2)
            {
                var best = heard.OrderByDescending(s => s.Reaction.Reaction).ThenBy(s => s.Position).First();
                var worst = heard.OrderBy(s => s.Reaction.Reaction).ThenBy(s => s.Position).First();
                if (best.Reaction.Reaction >= t.ReactionFine && best != worst)
                    parts.Add(Say(best.Reaction.Reaction >= t.ReactionWarm ? WordTemplates.BestSong : WordTemplates.BestSongModest, song: TitleOf(state, best.SongKey)));
                if (worst.Reaction.Reaction < t.ReactionFlat && worst != best)
                    parts.Add(Say(WordTemplates.WorstSong, song: TitleOf(state, worst.SongKey)));
            }

            // V4: what the order did, when it mattered (its own seed, so the other picks stay as they were)
            if (played && OrderLine(world, state, r, recent) is string order) parts.Add(order);

            // new fans
            int newFaces = r.Fans.Sum(f => f.NewCasual);
            int promoted = r.Fans.Sum(f => f.Promoted);
            int drifted = r.Fans.Sum(f => f.DriftedAway);
            int fanBand = FansBandOf(t, newFaces);
            if (fanBand > 0)
            {
                string faces = Say(WordTemplates.NewFaces[fanBand]);
                if (top != null) faces += " " + Say(WordTemplates.Spreading, scene: SceneName(world, top.SceneId));
                parts.Add(faces);
            }

            if (promoted > 0) parts.Add(Say(WordTemplates.Promoted));

            // trouble
            if (r.BadGig)
            {
                string bad = Say(WordTemplates.BadGig);
                if (drifted > 0) bad = Say(WordTemplates.Drifted) + " " + bad;
                parts.Add(bad);
            }

            if (r.CutShort) parts.Add(Say(WordTemplates.CutShort));

            text.Body = string.Join(" ", parts);
            text.Short = ShortReport(state, r, band, t);

            var tonight = new List<string>();
            foreach (var slot in r.Slots)
            {
                string w = slot.Reaction != null
                    ? SongCrowd(state, gigId, slot.SongKey, slot.Performance.Outcome, slot.Reaction.Reaction, world, tonight, PlayedWell(slot.Performance))
                    : SongCrowd(state, gigId, slot.SongKey, SlotOutcome.NotReached, 0, world, tonight);
                tonight.Insert(0, w);
                text.Songs.Add(new SongCrowdLine { SongKey = slot.SongKey, Title = TitleOf(state, slot.SongKey), Words = w });
            }

            return text;
        }

        private static readonly string[] ShortNights =
        {
            "They went wild from the first chorus and wouldn't let you leave.",
            "The crowd was on your side and stayed there all night.",
            "A solid night, with plenty of heads nodding and a few people dancing.",
            "They listened politely, clapped when they should and never quite got going.",
            "It was hard work out there, and the bar got more attention.",
            "Nobody was having it tonight, not even your mates at the back.",
        };

        /// <summary>The night in a sentence: how the crowd took it.</summary>
        private static string ShortReport(CareerState state, GigResult r, ReactionBand band, WordsTuning t)
        {
            var best = r.Slots.Where(s => s.Reaction != null && s.Performance.Outcome != SlotOutcome.Skipped)
                .OrderByDescending(s => s.Reaction.Reaction).ThenBy(s => s.Position).FirstOrDefault();
            if (best == null) return "Nothing got played tonight, so there's not much to tell. Best to make the next one count.";
            // The best song is shown under its own heading, not said in the sentence.
            return ShortNights[(int) band];
        }

        /// <summary>
        /// V4: one short line about the set's order, or null when no part of it moved the night by reception.setOrder.worthSaying:
        /// the opener, the closer, a run the crowd enjoyed or one that tired it, whichever mattered most.
        /// </summary>
        private static string OrderLine(World world, CareerState state, GigResult r, IReadOnlyList<string> recent)
        {
            var o = SetOrder.Of(world, state, r);
            var heard = r.Slots.Where(s => s.Reaction != null).ToList();
            var picks = new List<(double effect, string[] pool, string song, string scene)>();
            if (o.OpenerAt >= 0) picks.Add((o.Opener, o.Opener > 0 ? SetOrderWordTemplates.OpenerGood : SetOrderWordTemplates.OpenerBad, heard[o.OpenerAt].SongKey, null));
            if (o.CloserAt >= 0) picks.Add((o.Closer, o.Closer > 0 ? SetOrderWordTemplates.CloserGood : SetOrderWordTemplates.CloserBad, heard[o.CloserAt].SongKey, null));
            if (o.TiredScene != null)
                picks.Add((o.Tired, o.TiredKind == SetOrder.Quiet ? SetOrderWordTemplates.TiredQuiet : o.TiredKind == SetOrder.Loud ? SetOrderWordTemplates.TiredLoud : SetOrderWordTemplates.TiredOther, null, o.TiredScene));
            if (o.EnjoyedScene != null)
                picks.Add((o.Enjoyed, o.EnjoyedKind == SetOrder.Quiet ? SetOrderWordTemplates.EnjoyedQuiet : o.EnjoyedKind == SetOrder.Catchy ? SetOrderWordTemplates.EnjoyedCatchy : SetOrderWordTemplates.EnjoyedLoud, null, o.EnjoyedScene));
            var top = picks.OrderByDescending(p => Math.Abs(p.effect)).FirstOrDefault();
            if (top.pool == null || Math.Abs(top.effect) < world.Tuning.Reception.SetOrder.WorthSaying) return null;
            var rng = Rng.For(state.Seed, "words", "order", r.Record.Id);
            return Fill(WordVariety.Pick(top.pool, ref rng, recent), song: top.song == null ? null : TitleOf(state, top.song),
                scene: top.scene == null ? null : SceneName(world, top.scene));
        }

        /// <summary>
        /// The "where and when" context pool, or null: the first gig ever, the first in a while, the first time at this
        /// venue, a regular haunt, a return visit. Counted from the band's gig history before this gig (the same as
        /// VenueRelation.TimesPlayed and LastGigDate as they stood before the gig).
        /// </summary>
        private static string[] WhereAndWhen(List<GigRecord> earlier, GigResult r, ReactionBand band, bool played, ref Rng rng)
        {
            if (earlier.Count == 0) return WordTemplates.CtxFirstGigEver;
            int gap = r.Record.Date.DaysSince(earlier[earlier.Count - 1].Date);
            if (played && gap >= LongGapDays) return band <= ReactionBand.Fine ? WordTemplates.CtxLongGapGood : WordTemplates.CtxLongGapBad;
            int here = earlier.Count(g => g.VenueId == r.Record.VenueId);
            if (here == 0) return WordTemplates.CtxFirstTimeHere;
            bool mention = rng.Chance(CommonContextChance);
            if (!mention) return null;
            if (here >= RegularVenueGigs) return WordTemplates.CtxRegular;
            return here == 1 ? WordTemplates.CtxSecondTimeHere : WordTemplates.CtxBackAgain;
        }

        /// <summary>
        /// The "who came" context pool, or null: the biggest crowd so far, a near sell-out, a scene warming to the band,
        /// mostly mates, mostly fans, mostly strangers. <paramref name="scene"/> is set for the warming line.
        /// </summary>
        private static string[] WhoCame(World world, List<GigRecord> earlier, GigResult r, VenueDef venue, string namedScene, ref Rng rng, out string scene)
        {
            scene = null;
            var crowd = r.Crowd;
            int att = crowd.Attendance;
            if (att <= 0) return null;
            if (earlier.Count >= 2 && att > earlier.Max(g => g.Attendance)) return WordTemplates.CtxBiggestCrowd;
            if (!crowd.SoldOut && venue.Capacity > 0 && att < venue.Capacity && att >= NearlySoldOutShare * venue.Capacity)
                return WordTemplates.CtxNearlySoldOut;

            var warm = r.Fans
                .Where(f => f.SceneId != null && f.SceneId != namedScene)
                .Select(f => (f.SceneId, before: f.DevotedBefore + f.CasualBefore, after: f.DevotedAfter + f.CasualAfter))
                .Where(x => x.before >= WarmingMinFans && x.after - x.before >= Math.Max(1, x.before * WarmingGrowth))
                .OrderByDescending(x => x.after - x.before).ThenBy(x => x.SceneId, StringComparer.Ordinal)
                .FirstOrDefault();
            if (warm.SceneId != null)
            {
                scene = SceneName(world, warm.SceneId);
                return WordTemplates.CtxSceneWarming;
            }

            double friends = crowd.Count(CrowdGroup.Friends) / (double) att;
            double fans = (crowd.Count(CrowdGroup.Devoted) + crowd.Count(CrowdGroup.Established) + crowd.Count(CrowdGroup.Casual)) / (double) att;
            double locals = crowd.Segments.Where(s => s.IsStranger).Sum(s => s.Count) / (double) att;
            if (friends >= FriendsShare) return WordTemplates.CtxFriends;
            bool mention = rng.Chance(CommonContextChance);
            if (!mention) return null;
            if (fans >= OwnFansShare) return WordTemplates.CtxOwnFans;
            if (locals >= StrangersShare) return WordTemplates.CtxStrangers;
            return null;
        }

        /// <summary>
        /// The scene of the strangers who made up most of the crowd, when most of the set was played well (a full combo or
        /// 95%+) and they still didn't take to it; otherwise null.
        /// </summary>
        private static string WrongCrowdScene(World world, GigResult r)
        {
            var heard = r.Slots.Where(s => s.Reaction != null && s.Performance.Outcome != SlotOutcome.Skipped).ToList();
            if (heard.Count == 0 || heard.Count(s => PlayedWell(s.Performance)) * 2 < heard.Count) return null;
            return r.Crowd.Segments.Where(s => s.IsStranger && s.SceneId != null).GroupBy(s => s.SceneId)
                .Select(g => (scene: g.Key, n: g.Sum(s => s.Count))).Where(x => x.n > 0)
                .OrderByDescending(x => x.n).ThenBy(x => x.scene, StringComparer.Ordinal).Select(x => x.scene).FirstOrDefault();
        }

        /// <summary>From here up a cold crowd is put down to the song, not the playing.</summary>
        private const double WellPlayedPercent = 0.95;

        /// <summary>How one song went down on one night, in words ("went down a storm", "fell flat").</summary>
        public static string SongCrowd(CareerState state, int gigId, string songKey, SlotOutcome outcome, double reaction, World world) =>
            SongCrowd(state, gigId, songKey, outcome, reaction, world, null);

        /// <summary>As above for a song with its performance, so a well played song in front of the wrong crowd isn't blamed on the playing.</summary>
        public static string SongCrowd(CareerState state, int gigId, SongPerformance perf, double reaction, World world) =>
            SongCrowd(state, gigId, perf.SongKey, perf.Outcome, reaction, world, null, PlayedWell(perf));

        /// <summary>As above, steering away from <paramref name="usedTonight"/> (the words of the songs before it, newest first).</summary>
        private static string SongCrowd(CareerState state, int gigId, string songKey, SlotOutcome outcome, double reaction, World world, IReadOnlyList<string> usedTonight, bool playedWell = false)
        {
            var rng = Rng.For(state.Seed, "words", "gig", gigId, "song", songKey);
            if (outcome == SlotOutcome.NotReached) return WordVariety.Pick(WordTemplates.SongNotReached, ref rng, usedTonight);
            if (outcome == SlotOutcome.Skipped) return WordVariety.Pick(WordTemplates.SongSkipped, ref rng, usedTonight);
            var band = ReactionBandOf(world.Tuning.Words, reaction);
            // Played well and still a cold crowd: the song didn't suit them, so the words mustn't blame the playing.
            if (playedWell && band >= ReactionBand.Poor)
                return WordVariety.Pick(WordTemplates.SongWrongCrowd[band == ReactionBand.Poor ? 0 : 1], ref rng, usedTonight);
            return WordVariety.Pick(WordTemplates.SongCrowd[(int) band], ref rng, usedTonight);
        }

        private static bool PlayedWell(SongPerformance perf) =>
            (perf.Outcome == SlotOutcome.Performed || perf.Outcome == SlotOutcome.Simulated) && (perf.FullCombo || perf.Percent >= WellPlayedPercent);

        /// <summary>The milestone message for a first sell-out.</summary>
        public static WordsMessage FirstSellOut(World world, CareerState state, GigResult r)
        {
            var venue = world.City.Venue(r.Record.VenueId);
            var rng = Rng.For(state.Seed, "words", "sellout", r.Record.Id);
            return new WordsMessage
            {
                Title = Pick(WordTemplates.FirstSellOutTitle, ref rng),
                Body = Fill(Pick(WordTemplates.FirstSellOutBody, ref rng), venue: Venue(world, venue), n: r.Crowd.TurnedAway.ToString("N0", CultureInfo.InvariantCulture)),
            };
        }

        /// <summary>The inbox message when repeated bad gigs damage the live reputation.</summary>
        public static WordsMessage RepDamaged(World world, CareerState state, int gigId)
        {
            var rng = Rng.For(state.Seed, "words", "reputation", gigId);
            var recent = WordVariety.Recent(state, m => m.Kind == "reputation" && m.GigId < gigId, WordVariety.OtherMemory);
            return new WordsMessage
            {
                Title = WordVariety.Pick(WordTemplates.RepDamagedTitle, ref rng, recent),
                Body = WordVariety.Pick(WordTemplates.RepDamagedBody, ref rng, recent),
            };
        }

        public static ReactionBand ReactionBandOf(WordsTuning t, double reaction)
        {
            if (reaction >= t.ReactionStorm) return ReactionBand.Storm;
            if (reaction >= t.ReactionWarm) return ReactionBand.Warm;
            if (reaction >= t.ReactionFine) return ReactionBand.Fine;
            if (reaction >= t.ReactionFlat) return ReactionBand.Flat;
            if (reaction >= t.ReactionPoor) return ReactionBand.Poor;
            return ReactionBand.Lost;
        }

        public static FullBand FullBandOf(WordsTuning t, int attendance, int capacity)
        {
            double share = capacity <= 0 ? 0 : attendance / (double) capacity;
            if (share >= t.FullPacked) return FullBand.Packed;
            if (share >= t.FullBusy) return FullBand.Busy;
            if (share >= t.FullFair) return FullBand.Fair;
            if (share >= t.FullThin) return FullBand.Thin;
            return FullBand.Empty;
        }

        private static int FansBandOf(WordsTuning t, int n)
        {
            if (n <= 0) return 0;
            if (n < t.NewFansHandful) return 1;
            if (n < t.NewFansGood) return 2;
            if (n < t.NewFansLots) return 3;
            return 4;
        }

        private static string MoneyLine(CareerState state, string currency, GigResult r, ref Rng rng, IReadOnlyList<string> recent)
        {
            string fee = currency + r.Fee.ToString(CultureInfo.InvariantCulture);
            string costs = currency + r.Costs.ToString(CultureInfo.InvariantCulture);
            string net = currency + Math.Abs(r.Net).ToString(CultureInfo.InvariantCulture);
            string[] pool = r.Fee == 0 ? WordTemplates.MoneyNoFee : r.Net > 0 ? WordTemplates.MoneyProfit : r.Net < 0 ? WordTemplates.MoneyLoss : WordTemplates.MoneyEven;
            // T132: ticket money isn't a fee.
            if (r.Fee > 0 && (r.DealKind == DealKinds.Door || r.DealKind == DealKinds.Promoter))
                pool = r.Costs == 0 ? MoneyWordTemplates.PromoterPaid : r.Net > 0 ? MoneyWordTemplates.DoorProfit : r.Net < 0 ? MoneyWordTemplates.DoorLoss : MoneyWordTemplates.DoorEven;
            string line = Fill(WordVariety.Pick(pool, ref rng, recent), fee: fee, costs: costs, net: net);
            if (r.Merch <= 0) return line;
            var own = Rng.For(state.Seed, "words", "merch", r.Record.Id); // its own stream: the rest of the report reads as before
            line += " " + WordVariety.Pick(MoneyWordTemplates.Merch, ref own, recent).Replace("{merch}", currency + r.Merch.ToString(CultureInfo.InvariantCulture));
            // The report's own figure counts the merch, so say the total too. Same stream, after the merch line.
            int all = r.Net + r.Merch;
            if (all == 0) return line;
            return line + " " + WordVariety.Pick(all > 0 ? MoneyWordTemplates.NightUp : MoneyWordTemplates.NightDown, ref own, recent)
                .Replace("{total}", currency + Math.Abs(all).ToString(CultureInfo.InvariantCulture));
        }

        // ---- booking and cancellation ----

        /// <summary>
        /// The promoter's reply to a booking request, written for the inbox. A yes steers away from the last few booking
        /// messages; a refusal reads the same as <see cref="RefusalReason"/>, so it is picked by the seed alone.
        /// </summary>
        /// <summary>
        /// 12-29 (Yaniv: "whenever you list a venue name, tell me which city it is in, especially once I go outside of town"):
        /// a venue away from home is named with its city ("The Stage Door in Brighton").
        /// </summary>
        public static string Venue(World world, VenueDef venue)
        {
            var city = world.CityOf(venue);
            return city == null || city.Id == world.City.Id || string.IsNullOrEmpty(city.Name) ? venue.Name : venue.Name + " in " + city.Name;
        }

        /// <summary>12-29: a booking at home says the city too (" It's in London."); one away already named it.</summary>
        private static string Where(World world, VenueDef venue)
        {
            var city = world.CityOf(venue);
            return city == null || city.Id != world.City.Id || string.IsNullOrEmpty(city.Name) ? "" : " It's in " + city.Name + ".";
        }

        public static WordsMessage BookingAnswer(World world, CareerState state, VenueDef venue, GameDate date, BookingAnswer answer)
        {
            var rng = Rng.For(state.Seed, "words", "booking", venue.Id, date.Day, answer.Reason);
            string d = date.Spoken(state.Today);
            if (answer.Accepted)
            {
                var recent = WordVariety.Recent(state, m => m.Kind == "booking", WordVariety.OtherMemory);
                return new WordsMessage
                {
                    Title = Fill(WordVariety.Pick(WordTemplates.BookedTitle, ref rng, recent), venue: Venue(world, venue)),
                    // 12-29: the body says where it is (Yaniv: "I have no idea which city that is").
                    Body = Fill(WordVariety.Pick(WordTemplates.BookedBody, ref rng, recent), venue: Venue(world, venue), date: d) + Where(world, venue),
                };
            }

            return new WordsMessage
            {
                Title = Fill(Pick(WordTemplates.RefusedTitle, ref rng), venue: Venue(world, venue)),
                Body = Fill(Pick(RefusalPool(answer.Reason), ref rng), venue: Venue(world, venue), date: d),
            };
        }

        /// <summary>Just the promoter's reason, for a screen that shows the refusal inline.</summary>
        public static string RefusalReason(World world, CareerState state, VenueDef venue, GameDate date, BookingRefusal reason)
        {
            var rng = Rng.For(state.Seed, "words", "booking", venue.Id, date.Day, reason);
            Pick(WordTemplates.RefusedTitle, ref rng); // keep the draw order identical to BookingAnswer
            return Fill(Pick(RefusalPool(reason), ref rng), venue: Venue(world, venue), date: date.Spoken(state.Today));
        }

        private static string[] RefusalPool(BookingRefusal reason)
        {
            switch (reason)
            {
                case BookingRefusal.DateUnavailable: return WordTemplates.RefusedDateUnavailable;
                case BookingRefusal.NotEnoughDraw: return WordTemplates.RefusedNotEnoughDraw;
                case BookingRefusal.CancelledOnUs: return WordTemplates.RefusedCancelledOnUs;
                case BookingRefusal.BadLastShow: return WordTemplates.RefusedBadLastShow;
                case BookingRefusal.BadReputation: return WordTemplates.RefusedBadReputation;
                case BookingRefusal.InTheStudio: return WordTemplates.RefusedInTheStudio;
                case BookingRefusal.CantCoverCosts: return WordTemplates.RefusedCantCoverCosts;
                case BookingRefusal.PlayedHereLately: return WordTemplates.RefusedPlayedHereLately;
                default: return WordTemplates.RefusedNone;
            }
        }

        public static WordsMessage Cancellation(World world, CareerState state, VenueDef venue, int bookingId, bool late, int cost, GameDate until)
        {
            var rng = Rng.For(state.Seed, "words", "cancel", bookingId);
            var recent = WordVariety.Recent(state, m => m.Kind == "cancel", WordVariety.OtherMemory);
            return new WordsMessage
            {
                Title = Fill(WordVariety.Pick(WordTemplates.CancelTitle, ref rng, recent), venue: Venue(world, venue)),
                Body = Fill(WordVariety.Pick(late ? WordTemplates.CancelLate : WordTemplates.CancelEarly, ref rng, recent),
                    venue: Venue(world, venue), date: until.Spoken(state.Today), cost: (world.City.Currency ?? "") + cost.ToString(CultureInfo.InvariantCulture)),
            };
        }

        // ---- song description ----

        /// <summary>
        /// A short career-level description of a song (S1-rules 4.8). Never theoretical compatibility: only what has happened
        /// to this band: what fans know, how attached they are, how often it was played.
        /// </summary>
        public static string SongDescription(World world, CareerState state, string songKey)
        {
            var t = world.Tuning.Words;
            var rng = Rng.For(state.Seed, "words", "song", songKey);
            state.Reputation.TryGetValue(songKey, out var rep);
            int plays = rep == null ? 0 : rep.TimesPlayedLive + rep.TimesSimulated;
            if (plays == 0) return Pick(SongWordTemplates.NotYetPerformed, ref rng);

            int maxEvidence = rep.Scenes.Count == 0 ? 0 : rep.Scenes.Values.Max(m => m.Evidence);
            if (maxEvidence < t.EvidenceMin) return Pick(SongWordTemplates.TooEarly, ref rng);

            string main = MainScene(state);
            var fans = state.Fans;

            // 1. strong attachment in a scene away from the main one
            if (rep.Scenes.Any(kv => kv.Key != main && kv.Value.Evidence >= t.EvidenceMin && kv.Value.Attachment >= t.AttachmentLoved))
                return Pick(SongWordTemplates.Crossover, ref rng);

            // 2. loved by the devoted fans
            double devWeight = 0, devAttach = 0;
            foreach (var kv in rep.Scenes)
            {
                if (kv.Value.Evidence < t.EvidenceMin || !fans.TryGetValue(kv.Key, out var f) || f.Devoted <= 0) continue;
                devWeight += f.Devoted;
                devAttach += f.Devoted * kv.Value.Attachment;
            }

            if (devWeight > 0 && devAttach / devWeight >= t.AttachmentLoved)
                return Pick(SongWordTemplates.Favourite, ref rng);

            // 3. the best known song in the repertoire
            double myRecognition = Recognition(state, rep);
            if (myRecognition >= t.RecognitionHigh)
            {
                bool top = state.Reputation
                    .Where(kv => kv.Key != songKey && state.Repertoire.ContainsKey(kv.Key))
                    .All(kv => Recognition(state, kv.Value) < myRecognition
                        || (Recognition(state, kv.Value) == myRecognition && string.CompareOrdinal(songKey, kv.Key) < 0));
                if (top) return Pick(SongWordTemplates.MostRecognizable, ref rng);
            }

            // 4. rising in a newer scene: some real positive evidence outside the main scene
            if (rep.Scenes.Any(kv => kv.Key != main && kv.Value.Known >= 1 && kv.Value.Evidence >= t.EvidenceMin && kv.Value.Attachment >= t.AttachmentWeak))
                return Pick(SongWordTemplates.Beyond, ref rng);

            // 5. a lot of evidence, little attachment
            double bestAttach = rep.Scenes.Values.Where(m => m.Evidence >= t.EvidenceMin).Select(m => m.Attachment).DefaultIfEmpty(0).Max();
            if (plays >= t.EvidenceMany && bestAttach < t.AttachmentWeak)
                return Pick(SongWordTemplates.FrequentRare, ref rng);

            // 6. known almost only in the main scene, with other scenes around
            double knownTotal = rep.Scenes.Values.Sum(m => m.Known);
            bool otherScenes = fans.Count(kv => kv.Key != main && kv.Value.Total > 0) > 0;
            if (knownTotal > 0 && otherScenes && main != null && rep.Scenes.TryGetValue(main, out var mm) && mm.Known / knownTotal >= t.MainSceneShare)
                return Pick(SongWordTemplates.UnknownOutside, ref rng);

            return Pick(SongWordTemplates.Neutral, ref rng);
        }

        // ---- records: popularity and standing among fans ----

        /// <summary>Popularity (0..100) in words (specs/S2-records-screens.md 6.2); null below words.popularityBarely (shown as "-").</summary>
        public static string PopularityWords(World world, double popularity) => PopularityWords(world.Tuning.Words, popularity);

        public static string PopularityWords(WordsTuning t, double popularity)
        {
            double[] from = { t.PopularityBarely, t.PopularityFew, t.PopularitySmall, t.PopularityAround, t.PopularityCaughtOn, t.PopularityPopular, t.PopularityHuge };
            string words = null;
            for (int i = 0; i < from.Length; i++)
                if (popularity >= from[i]) words = RecordWordTemplates.Popularity[i];
            return words;
        }

        /// <summary>Standing among fans in words ("a fan favourite"); null for none.</summary>
        public static string StandingWords(SongStanding standing) =>
            standing == SongStanding.None ? null : RecordWordTemplates.Standing[(int) standing - 1];

        /// <summary>Known fans over all fans, per scene summed (capped at 1 per scene).</summary>
        private static double Recognition(CareerState state, SongReputation rep)
        {
            double fans = 0, known = 0;
            foreach (var kv in state.Fans)
            {
                int n = kv.Value.Total;
                if (n <= 0) continue;
                fans += n;
                if (rep.Scenes.TryGetValue(kv.Key, out var m)) known += Math.Min(n, m.Known);
            }

            return fans <= 0 ? 0 : known / fans;
        }

        /// <summary>The scene with most fans (ties: id order). Null when the band has none.</summary>
        private static string MainScene(CareerState state) =>
            state.Fans.Where(kv => kv.Value.Total > 0)
                .OrderByDescending(kv => kv.Value.Total).ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => kv.Key).FirstOrDefault();

        // ---- helpers ----

        private static string TitleOf(CareerState state, string songKey) =>
            state.Repertoire.TryGetValue(songKey, out var e) && !string.IsNullOrEmpty(e.Song.Title) ? e.Song.Title : songKey;

        private static string SceneName(World world, string sceneId)
        {
            var scene = world.Scenes.FirstOrDefault(s => s.Id == sceneId);
            string name = scene?.Name ?? sceneId;
            // "Punk" -> "punk", but leave a proper noun or acronym alone ("EDM", "R&B").
            return name.Length > 1 && char.IsUpper(name[0]) && char.IsLower(name[1]) ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name;
        }

        private static string Pick(string[] variants, ref Rng rng) => variants.Length == 0 ? "" : variants[rng.Int(0, variants.Length)];

        private static readonly Regex VenueAfterArticle = new Regex(@"\b(the|a|your|first) \{venue\}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Puts the venue's name in. "The Windmill" loses its "The" after "the", "a", "your" or "first": "Your Windmill debut."</summary>
        private static string VenueIn(string template, string venue)
        {
            // 12-29: "your {venue} debut" reads as a name, not a place: "Your Stage Door debut", never "Your Stage Door in Brighton debut".
            string bare = venue != null && venue.LastIndexOf(" in ", StringComparison.Ordinal) > 0 ? venue.Substring(0, venue.LastIndexOf(" in ", StringComparison.Ordinal)) : venue;
            if (bare != null && VenueAfterArticle.IsMatch(template))
                template = VenueAfterArticle.Replace(template, m => m.Groups[1].Value + " " + (bare.StartsWith("The ", StringComparison.Ordinal) ? bare.Substring(4) : bare));
            return template.Replace("{venue}", venue);
        }

        private static string Fill(string template, string venue = null, string n = null, string song = null, string scene = null,
            string date = null, string fee = null, string costs = null, string net = null, string cost = null)
        {
            return VenueIn(template, venue).Replace("{n}", n).Replace("{song}", song).Replace("{scene}", scene)
                .Replace("{date}", date).Replace("{fee}", fee).Replace("{costs}", costs).Replace("{net}", net).Replace("{cost}", cost);
        }
    }
    /// <summary>
    /// Seeded variant picking that steers away from wording the band has just read. Still deterministic: the same state
    /// gives the same words, and every pick takes exactly one draw from the RNG whatever the history.
    /// A variant counts as used when its fixed words (the text between its placeholders) appear, in order, in a recent
    /// message. Unused variants are preferred; when every variant was used, the one used longest ago wins.
    /// </summary>
    public static class WordVariety
    {
        /// <summary>Gig reports looked back over.</summary>
        public const int GigMemory = 5;
        /// <summary>Release, booking, cancellation and reputation messages looked back over.</summary>
        public const int OtherMemory = 6;
        /// <summary>Templates with fewer fixed letters than this are never counted as used (too short to tell).</summary>
        public const int MinFixedLength = 6;

        /// <summary>The bodies and titles of the band's gig reports before <paramref name="gigId"/>, newest first.</summary>
        public static List<string> RecentGigReports(CareerState state, int gigId) =>
            Recent(state, m => m.Kind == "gig" && m.GigId.HasValue && m.GigId.Value < gigId, GigMemory);

        /// <summary>The last <paramref name="count"/> inbox messages that match, newest first, as "title\nbody".</summary>
        public static List<string> Recent(CareerState state, Func<Message, bool> which, int count)
        {
            var list = new List<string>();
            if (state?.Inbox == null) return list;
            for (int i = state.Inbox.Count - 1; i >= 0 && list.Count < count; i--)
            {
                var m = state.Inbox[i];
                if (m != null && which(m)) list.Add((m.Title ?? "") + "\n" + (m.Body ?? ""));
            }

            return list;
        }

        /// <summary>
        /// One variant, preferring those not seen in <paramref name="recent"/> (newest first). With no history this is a
        /// plain seeded pick.
        /// </summary>
        public static string Pick(string[] variants, ref Rng rng, IReadOnlyList<string> recent)
        {
            if (variants.Length == 0) return "";
            if (recent == null || recent.Count == 0) return variants[rng.Int(0, variants.Length)];

            var age = new int[variants.Length];
            int oldest = -1;
            for (int i = 0; i < variants.Length; i++)
            {
                age[i] = recent.Count; // unused
                for (int j = 0; j < recent.Count; j++)
                {
                    if (!UsedIn(variants[i], recent[j])) continue;
                    age[i] = j;
                    break;
                }

                oldest = Math.Max(oldest, age[i]);
            }

            var candidates = new List<int>();
            for (int i = 0; i < variants.Length; i++)
                if (age[i] == oldest) candidates.Add(i);
            return variants[candidates[rng.Int(0, candidates.Count)]];
        }

        /// <summary>True when the fixed words of <paramref name="template"/> appear, in order, in <paramref name="text"/>.</summary>
        public static bool UsedIn(string template, string text)
        {
            if (string.IsNullOrEmpty(template) || string.IsNullOrEmpty(text)) return false;
            int pos = 0, fixedLength = 0, i = 0;
            while (i < template.Length)
            {
                int open = template.IndexOf('{', i);
                int close = open < 0 ? -1 : template.IndexOf('}', open);
                int end = open < 0 || close < 0 ? template.Length : open;
                if (end > i)
                {
                    string piece = template.Substring(i, end - i);
                    int at = text.IndexOf(piece, pos, StringComparison.OrdinalIgnoreCase);
                    if (at < 0) return false;
                    pos = at + piece.Length;
                    fixedLength += piece.Trim().Length;
                }

                i = open < 0 || close < 0 ? template.Length : close + 1;
            }

            return fixedLength >= MinFixedLength;
        }
    }
}
