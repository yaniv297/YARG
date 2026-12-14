using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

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
        public List<SongCrowdLine> Songs = new List<SongCrowdLine>();
    }

    /// <summary>
    /// Turns the simulation's hidden values into words (S1-rules 4.8). Pure: wording is picked by seeded RNG from stable ids
    /// (seed + gig id / song key / booking), so the same inputs always read the same, even after a save and reload.
    /// Thresholds live in tuning.json ("words"); sentences live in WordTemplates.cs.
    /// </summary>
    public static class Words
    {
        // ---- gig report ----

        /// <summary>
        /// The headline, paragraph and per-song words for a played gig. <paramref name="state"/> is the state after the gig
        /// (or any state of the same band: only its seed and repertoire are read).
        /// </summary>
        public static GigReportText GigReport(World world, CareerState state, GigResult r)
        {
            var t = world.Tuning.Words;
            var venue = world.City.Venue(r.Record.VenueId);
            int gigId = r.Record.Id;
            string currency = world.City.Currency ?? "";
            var rng = Rng.For(state.Seed, "words", "gig", gigId);
            var text = new GigReportText();
            bool played = r.Slots.Any(s => s.Reaction != null);
            var band = ReactionBandOf(t, r.Reaction);

            // headline
            if (r.CutShort) text.Headline = Fill(Pick(WordTemplates.HeadlineCutShort, ref rng), venue: venue.Name);
            else if (!played) text.Headline = Fill(Pick(WordTemplates.HeadlineNothing, ref rng), venue: venue.Name);
            else text.Headline = Fill(Pick(WordTemplates.Headline[(int) band], ref rng), venue: venue.Name);

            var parts = new List<string>();
            int att = r.Crowd.Attendance;

            // how the night went
            if (played) parts.Add(Pick(WordTemplates.Night[(int) band], ref rng));
            else parts.Add(Pick(WordTemplates.NothingPlayed, ref rng));

            // how full it was
            var full = FullBandOf(t, att, venue.Capacity);
            parts.Add(Fill(Pick(WordTemplates.Full[(int) full], ref rng), venue: venue.Name, n: att.ToString(CultureInfo.InvariantCulture)));
            if (r.Crowd.SoldOut)
            {
                int turned = r.Crowd.TurnedAway;
                parts.Add(turned > 0
                    ? Fill(Pick(WordTemplates.SoldOut, ref rng), venue: venue.Name, n: turned.ToString(CultureInfo.InvariantCulture))
                    : Pick(WordTemplates.SoldOutNoQueue, ref rng));
            }

            // money
            parts.Add(MoneyLine(currency, r, ref rng));

            // notable songs
            var heard = r.Slots.Where(s => s.Reaction != null && s.Performance.Outcome != SlotOutcome.Skipped).ToList();
            if (heard.Count >= 2)
            {
                var best = heard.OrderByDescending(s => s.Reaction.Reaction).ThenBy(s => s.Position).First();
                var worst = heard.OrderBy(s => s.Reaction.Reaction).ThenBy(s => s.Position).First();
                if (best.Reaction.Reaction >= t.ReactionFine && best != worst)
                    parts.Add(Fill(Pick(WordTemplates.BestSong, ref rng), song: TitleOf(state, best.SongKey)));
                if (worst.Reaction.Reaction < t.ReactionFlat && worst != best)
                    parts.Add(Fill(Pick(WordTemplates.WorstSong, ref rng), song: TitleOf(state, worst.SongKey)));
            }

            // new fans
            int newFaces = r.Fans.Sum(f => f.NewCasual);
            int promoted = r.Fans.Sum(f => f.Promoted);
            int drifted = r.Fans.Sum(f => f.DriftedAway);
            int fanBand = FansBandOf(t, newFaces);
            if (fanBand > 0)
            {
                string faces = Pick(WordTemplates.NewFaces[fanBand], ref rng);
                var top = r.Fans.Where(f => f.NewCasual >= t.NewFansHandful).OrderByDescending(f => f.NewCasual).ThenBy(f => f.SceneId, StringComparer.Ordinal).FirstOrDefault();
                if (top != null) faces += " " + Fill(Pick(WordTemplates.Spreading, ref rng), scene: SceneName(world, top.SceneId));
                parts.Add(faces);
            }

            if (promoted > 0) parts.Add(Pick(WordTemplates.Promoted, ref rng));

            // trouble
            if (r.BadGig)
            {
                string bad = Fill(Pick(WordTemplates.BadGig, ref rng), venue: venue.Name);
                if (drifted > 0) bad = Pick(WordTemplates.Drifted, ref rng) + " " + bad;
                parts.Add(bad);
            }

            if (r.CutShort) parts.Add(Fill(Pick(WordTemplates.CutShort, ref rng), venue: venue.Name));

            text.Body = string.Join(" ", parts);

            foreach (var slot in r.Slots)
            {
                string w = slot.Reaction != null
                    ? SongCrowd(state, gigId, slot.SongKey, slot.Performance.Outcome, slot.Reaction.Reaction, world)
                    : SongCrowd(state, gigId, slot.SongKey, SlotOutcome.NotReached, 0, world);
                text.Songs.Add(new SongCrowdLine { SongKey = slot.SongKey, Title = TitleOf(state, slot.SongKey), Words = w });
            }

            return text;
        }

        /// <summary>How one song went down on one night, in words ("went down a storm", "fell flat").</summary>
        public static string SongCrowd(CareerState state, int gigId, string songKey, SlotOutcome outcome, double reaction, World world)
        {
            var rng = Rng.For(state.Seed, "words", "gig", gigId, "song", songKey);
            if (outcome == SlotOutcome.NotReached) return Pick(WordTemplates.SongNotReached, ref rng);
            if (outcome == SlotOutcome.Skipped) return Pick(WordTemplates.SongSkipped, ref rng);
            return Pick(WordTemplates.SongCrowd[(int) ReactionBandOf(world.Tuning.Words, reaction)], ref rng);
        }

        /// <summary>The milestone message for a first sell-out.</summary>
        public static WordsMessage FirstSellOut(World world, CareerState state, GigResult r)
        {
            var venue = world.City.Venue(r.Record.VenueId);
            var rng = Rng.For(state.Seed, "words", "sellout", r.Record.Id);
            return new WordsMessage
            {
                Title = Pick(WordTemplates.FirstSellOutTitle, ref rng),
                Body = Fill(Pick(WordTemplates.FirstSellOutBody, ref rng), venue: venue.Name, n: r.Crowd.TurnedAway.ToString(CultureInfo.InvariantCulture)),
            };
        }

        /// <summary>The inbox message when repeated bad gigs damage the live reputation.</summary>
        public static WordsMessage RepDamaged(World world, CareerState state, int gigId)
        {
            var rng = Rng.For(state.Seed, "words", "reputation", gigId);
            return new WordsMessage
            {
                Title = Pick(WordTemplates.RepDamagedTitle, ref rng),
                Body = Pick(WordTemplates.RepDamagedBody, ref rng),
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

        private static string MoneyLine(string currency, GigResult r, ref Rng rng)
        {
            string fee = currency + r.Fee.ToString(CultureInfo.InvariantCulture);
            string costs = currency + r.Costs.ToString(CultureInfo.InvariantCulture);
            string net = currency + Math.Abs(r.Net).ToString(CultureInfo.InvariantCulture);
            string[] pool = r.Fee == 0 ? WordTemplates.MoneyNoFee : r.Net > 0 ? WordTemplates.MoneyProfit : r.Net < 0 ? WordTemplates.MoneyLoss : WordTemplates.MoneyEven;
            return Fill(Pick(pool, ref rng), fee: fee, costs: costs, net: net);
        }

        // ---- booking and cancellation ----

        /// <summary>The promoter's reply to a booking request, written for the inbox.</summary>
        public static WordsMessage BookingAnswer(World world, CareerState state, VenueDef venue, GameDate date, BookingAnswer answer)
        {
            var rng = Rng.For(state.Seed, "words", "booking", venue.Id, date.Day, answer.Reason);
            string d = date.ToString();
            if (answer.Accepted)
                return new WordsMessage
                {
                    Title = Fill(Pick(WordTemplates.BookedTitle, ref rng), venue: venue.Name),
                    Body = Fill(Pick(WordTemplates.BookedBody, ref rng), venue: venue.Name, date: d),
                };
            return new WordsMessage
            {
                Title = Fill(Pick(WordTemplates.RefusedTitle, ref rng), venue: venue.Name),
                Body = Fill(Pick(RefusalPool(answer.Reason), ref rng), venue: venue.Name, date: d),
            };
        }

        /// <summary>Just the promoter's reason, for a screen that shows the refusal inline.</summary>
        public static string RefusalReason(World world, CareerState state, VenueDef venue, GameDate date, BookingRefusal reason)
        {
            var rng = Rng.For(state.Seed, "words", "booking", venue.Id, date.Day, reason);
            Pick(WordTemplates.RefusedTitle, ref rng); // keep the draw order identical to BookingAnswer
            return Fill(Pick(RefusalPool(reason), ref rng), venue: venue.Name, date: date.ToString());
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
                default: return WordTemplates.RefusedNone;
            }
        }

        public static WordsMessage Cancellation(World world, CareerState state, VenueDef venue, int bookingId, bool late, int cost, GameDate until)
        {
            var rng = Rng.For(state.Seed, "words", "cancel", bookingId);
            return new WordsMessage
            {
                Title = Fill(Pick(WordTemplates.CancelTitle, ref rng), venue: venue.Name),
                Body = Fill(Pick(late ? WordTemplates.CancelLate : WordTemplates.CancelEarly, ref rng),
                    venue: venue.Name, date: until.ToString(), cost: (world.City.Currency ?? "") + cost.ToString(CultureInfo.InvariantCulture)),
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

        private static string Fill(string template, string venue = null, string n = null, string song = null, string scene = null,
            string date = null, string fee = null, string costs = null, string net = null, string cost = null)
        {
            return template
                .Replace("{venue}", venue).Replace("{n}", n).Replace("{song}", song).Replace("{scene}", scene)
                .Replace("{date}", date).Replace("{fee}", fee).Replace("{costs}", costs).Replace("{net}", net).Replace("{cost}", cost);
        }
    }
}
