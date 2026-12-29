using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>How crowds take songs (S1-rules 4.6). Pure: never changes the state or the crowd it is given.</summary>
    public static class Reception
    {
        public static SongReaction React(World world, CareerState state, Crowd crowd, SongPerformance perf, double minutes, bool closer = false)
        {
            if (perf.Outcome == SlotOutcome.NotReached)
                throw new InvalidOperationException("A song that was not reached has no reaction.");

            var t = world.Tuning.Reception;
            var result = new SongReaction { SongKey = perf.SongKey, Outcome = perf.Outcome };
            var bd = new Breakdown("reaction");
            result.Breakdown = bd;

            if (perf.Outcome == SlotOutcome.Skipped)
            {
                result.Minutes = t.SkipMinutes;
                foreach (var seg in crowd.Segments)
                {
                    result.Segments.Add(new SegmentReaction { Segment = seg, Base = t.SkipReaction, Familiar = 0, Total = t.SkipReaction });
                }

                result.Reaction = Clamp(t.SkipReaction);
                bd.Add("skip", t.SkipReaction, "fixed skip reaction");
                bd.Value = result.Reaction;
                return result;
            }

            result.Minutes = minutes;

            state.Repertoire.TryGetValue(perf.SongKey, out var entry);
            var library = entry != null ? entry.Song : world.Songs.Song(perf.SongKey);
            var profile = library != null ? world.Songs.Profile(library) : world.Songs.Profile(perf.SongKey);

            double resonance = Resonance.LiveNow(state.Seed, perf.SongKey, (entry?.TimesPlayed ?? 0) + (entry?.TimesSimulated ?? 0), t);
            double execution = ExecutionOf(t.Execution, perf);
            double boost = NewBandBoost(t.Execution, state.Gigs.Count);
            if (execution > 0 && boost > 0)
            {
                bd.Add("new band", execution * boost, "good playing counts for more early on (gig " + (state.Gigs.Count + 1) + ")");
                execution *= 1 + boost;
            }

            state.Reputation.TryGetValue(perf.SongKey, out var reputation);
            var released = ReleasedRecording(state, perf.SongKey);

            bd.Add("resonance", resonance);
            bd.Add("execution", execution, perf.Outcome + " " + perf.Percent.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + (perf.FullCombo ? " FC" : ""));

            double atmosphere = world.Tuning.Atmosphere.Reaction * Atmosphere.Of(world, crowd); // PACKED T97
            if (atmosphere != 0) bd.Add("atmosphere", atmosphere, "how full the room is");
            double expects = StrangersExpect(world, crowd); // T139
            // What the band has done with the song: playing it, pushing it, playing it well.
            double plays = Math.Min(1, ((entry?.TimesPlayed ?? 0) + (entry?.TimesSimulated ?? 0)) / 8.0);
            double pushed = released == null ? 0 : Math.Min(1, released.Popularity / 100);
            double well = entry == null || entry.Recent.Count == 0 ? 0.5 : Math.Max(0, Math.Min(1, (entry.Recent.Average(x => x.Percent) - 0.8) / 0.2));
            double done = (plays + pushed) / 2 * (0.5 + 0.5 * well);
            double big = profile == null ? 0 : Math.Max(0, Math.Min(1, ((profile["epicness"] + profile["emotional_intensity"] + profile["dynamics"]) / 3 - 7) / 2));
            // A hit lands whatever the room. Short of that, a song has good nights and off ones, and each venue has its leanings.
            double hit = released == null ? 0 : Math.Max(0, Math.Min(1, (released.Popularity - 45) / 45));
            double night = Rng.For(state.Seed, "reaction", "night", perf.SongKey, state.Today.Day).Signed(t.NightSwing);
            // 12-29: and the whole night's, the same for every song of the gig.
            double gigNight = Rng.For(state.Seed, "reaction", "gig", crowd.VenueId ?? "", state.Today.Day).Signed(t.GigSwing);
            if (gigNight != 0) bd.Add("the night", gigNight, gigNight >= 0 ? "everything clicked tonight" : "one of those nights");
            night += gigNight;
            if (night < 0) night *= 1 - hit;
            // T170: the tour's production, on stage.
            var production = Career.ProductionOf(state, crowd.VenueId, state.Today);
            if (production.HasValue)
            {
                if (night < 0) night *= 1 - Career.ProductionSteadies(production.Value);
                double staging = Career.ProductionLift(production.Value, crowd.Capacity);
                if (staging != 0) bd.Add("production", staging, production.Value + " in a room of " + crowd.Capacity);
                atmosphere += staging;
            }
            double lean = Rng.For(state.Seed, "reaction", "venue", crowd.VenueId, perf.SongKey).Signed(t.VenueLean);
            double extra = night + lean + t.HitPull * hit;
            if (execution < 0) extra = Math.Min(0, extra); // rough playing gets no lucky night
            bd.Add("tonight", night, night >= 0 ? "a good night for it" : "an off night for it");
            bd.Add("this venue", lean, "how this crowd takes to it");
            if (hit > 0) bd.Add("hit", t.HitPull * hit, "people know it");
            double sum = 0;
            int people = 0;
            for (int i = 0; i < crowd.Segments.Count; i++)
            {
                var seg = crowd.Segments[i];
                double fit, newMaterial, familiar = 0, warmth = 0, devotedWarmth = 0, recognition = 0, attachment = 0, liking = 0, recentAlbum = 0;
                string scene = seg.SceneId;

                if (seg.Group == CrowdGroup.Friends || scene == null)
                {
                    fit = world.Scenes.Count == 0 ? 0 : world.Scenes.Average(s => Fit.Of(profile, s));
                    warmth = world.Tuning.Start.FriendsWarmth;
                    newMaterial = 0;
                }
                else
                {
                    var sceneDef = world.Scene(scene);
                    fit = Fit.Of(profile, sceneDef);
                    if (seg.IsFan && reputation != null && reputation.Scenes.TryGetValue(scene, out var memory)
                        && state.Fans.TryGetValue(scene, out var fans) && fans.Total > 0)
                    {
                        recognition = Math.Min(1, memory.Known / fans.Total);
                        attachment = memory.Attachment;
                        familiar = recognition * (t.WRecog + t.WAttach * attachment);
                        // The record counts for fans too: people listen to the band before a gig. A song that's out and
                        // heard widely is at least as familiar to the fans as the record makes it (Yaniv, 19 Dec).
                        if (released != null)
                        {
                            double online = LocalRecognition(world, released, scene);
                            if (online > 0)
                            {
                                double onlineLiking = LocalLiking(world, state, released, scene);
                                double fromRecord = online * (t.WRecog + t.WAttach * onlineLiking);
                                if (fromRecord > familiar)
                                {
                                    recognition = Math.Max(recognition, online);
                                    attachment = Math.Max(attachment, onlineLiking);
                                    familiar = fromRecord;
                                }
                            }
                        }
                    }
                    else if (seg.IsStranger && released != null)
                    {
                        // S2: locals may have heard the record (S2-singles "Gigs"). Kept apart on purpose:
                        //  - recognition = awareness only (who has heard it), never popularity;
                        //  - liking = how strangers take the record, from its appeal, never the fans' S1 attachment.
                        // They fill the same familiarity slot as the fans' recognition × attachment.
                        // With nothing released this branch never runs: S1 unchanged.
                        recognition = LocalRecognition(world, released, scene);
                        if (recognition > 0)
                        {
                            liking = LocalLiking(world, state, released, scene);
                            familiar = recognition * (t.WRecog + t.WAttach * liking);
                        }
                    }

                    newMaterial = -t.WNew * (1 - sceneDef.NewMaterialAppetite) * (1 - recognition) * (seg.IsStranger ? expects : 1);
                    if (seg.Group == CrowdGroup.Devoted) devotedWarmth = t.DevotedWarmth;
                    else if (seg.Group == CrowdGroup.Established) devotedWarmth = t.EstablishedWarmth;
                    // S3: fans who heard a recent album take its songs a little warmer for a few months. Never a cost.
                    if (seg.IsFan) recentAlbum = ChangeModel.RecentLive(world, state, perf.SongKey, scene);
                }

                // A big song (epic, intense, wide in its dynamics) isn't a bad fit just for standing out: on the night it wins
                // over any room that has nothing real against it.
                // A crowd that already likes it loves it for being big.
                double reach = BigFit + BigFitLoved * Math.Max(0, Math.Min(1, fit / BigFit));
                if (big > 0 && fit > -0.1 && fit < reach) fit += (reach - fit) * big;

                double noise = Rng.For(state.Seed, "reaction", crowd.VenueId, state.Today.Day, perf.SongKey, i).Signed(t.ReactionNoise);
                double fitTerm = t.LiveFit * Saturate(fit, t.FitKnee);
                // Any room that doesn't mind a song warms to it a little, when it's played cleanly.
                if (fit > 0 && execution >= 0) fitTerm += t.BaseWarmth;
                if (fitTerm > 0 && execution >= 0) fitTerm *= t.GoodFitLift; // rough playing earns no lift
                double earned = t.WEarned * done * (0.5 + 0.5 * Math.Max(0, Math.Min(1, fit / 0.4)));
                double baseReaction = (closer && fit > -0.1 ? BigCloser * big : 0) + extra + fitTerm + earned + resonance + execution + newMaterial + noise + warmth + atmosphere;
                double total = Clamp(baseReaction + familiar + devotedWarmth + recentAlbum);

                result.Segments.Add(new SegmentReaction { Segment = seg, Base = baseReaction, Familiar = familiar, Total = total });
                sum += total * seg.Count;
                people += seg.Count;

                var part = bd.Add("segment " + (scene ?? "friends") + " " + seg.Group, total, seg.Count + " people");
                part.Add("fit", fit);
                part.Add("wFit x fit (saturated)", fitTerm);
                if (earned != 0) part.Add("earned", earned, "played, pushed and played well");
                part.Add("newMaterial", newMaterial);
                part.Add("noise", noise);
                part.Add("warmth", warmth + devotedWarmth);
                if (recentAlbum != 0) part.Add("recent album", recentAlbum, "fans who heard the new record");
                if (released != null && seg.IsStranger)
                    part.Add("recognition", recognition, "from the record: " + Aware(released, scene).ToString("0", System.Globalization.CultureInfo.InvariantCulture)
                                                         + " aware worldwide, London audience " + world.SceneAudience(scene));
                else part.Add("recognition", recognition);
                part.Add("attachment", attachment);
                if (liking != 0) part.Add("liking (record appeal)", liking, "locals who heard the record");
                part.Add("familiar", familiar);
            }

            result.Reaction = people == 0 ? 0 : Clamp(sum / people);
            bd.Value = result.Reaction;
            return result;
        }

        /// <summary>The fit a thoroughly big song gets at the least, in a room with nothing against it.</summary>
        private const double BigFit = 0.35, BigFitLoved = 0.2, BigCloser = 0.06;

        /// <summary>
        /// The new-band boost on good playing for a band that has played <paramref name="gigsBefore"/> gigs: full for the first
        /// NewBandFullGigs, then fading in a straight line to 0 at NewBandEndGigs.
        /// </summary>
        public static double NewBandBoost(ExecutionTuning e, int gigsBefore)
        {
            if (e.NewBandBoost <= 0 || gigsBefore >= e.NewBandEndGigs) return 0;
            if (gigsBefore < e.NewBandFullGigs) return e.NewBandBoost;
            return e.NewBandBoost * (e.NewBandEndGigs - gigsBefore) / (double) (e.NewBandEndGigs - e.NewBandFullGigs + 1);
        }

        /// <summary>T139: how much strangers at this venue expect songs they know (0..1), by its tier. An unknown venue: in full.</summary>
        private static double StrangersExpect(World world, Crowd crowd)
        {
            var byTier = world.Tuning.Reception.StrangersExpect;
            var venue = crowd.VenueId == null ? null : world.City.Find(crowd.VenueId);
            return venue == null || byTier == null || byTier.Length == 0 ? 1 : byTier[Math.Max(0, Math.Min(byTier.Length, venue.Tier) - 1)];
        }

        // ---- released songs (S2) ----

        /// <summary>The song's recording that is out today, or null. One recording per song in S2; the earliest out wins.</summary>
        public static Recording ReleasedRecording(CareerState state, string songKey)
        {
            Recording best = null;
            foreach (var r in state.Recordings)
            {
                if (r.SongKey != songKey || !r.IsOut(state.Today)) continue;
                if (best == null || r.ReleasedOn.Value < best.ReleasedOn.Value) best = r;
            }

            return best;
        }

        /// <summary>
        /// How much of a crowd segment knows a song, 0..1. Fans: what the band's scene fans know (S1-rules 4.7, record
        /// listening included). Locals: the London share of the people aware of the released recording, over the city's
        /// scene audience (0 when nothing is out, as in S1). Friends: 0.
        /// </summary>
        public static double Recognition(World world, CareerState state, CrowdSegment seg, string songKey)
        {
            string scene = seg.SceneId;
            if (scene == null || seg.Group == CrowdGroup.Friends) return 0;
            if (seg.IsFan)
            {
                if (!state.Reputation.TryGetValue(songKey, out var rep) || !rep.Scenes.TryGetValue(scene, out var memory)) return 0;
                return state.Fans.TryGetValue(scene, out var fans) && fans.Total > 0 ? Math.Min(1, memory.Known / fans.Total) : 0;
            }

            var released = ReleasedRecording(state, songKey);
            return released == null ? 0 : LocalRecognition(world, released, scene);
        }

        /// <summary>Locals who have heard the record: aware people (fans and public, worldwide) × the London share / the city's scene audience.</summary>
        public static double LocalRecognition(World world, Recording rec, string sceneId)
        {
            int audience = world.SceneAudience(sceneId);
            if (audience <= 0) return 0;
            return Math.Min(1, Aware(rec, sceneId) * world.Tuning.Release.LondonShare / audience);
        }

        /// <summary>
        /// Share of the scene's London audience who heard the record and liked it, 0..1 (12-16, word of mouth's circle): fans by
        /// the liking curve with their warmth, everyone else by the plain curve. Like LocalRecognition, counted for London.
        /// </summary>
        public static double LocalLiked(World world, CareerState state, Recording rec, string sceneId)
        {
            int audience = world.SceneAudience(sceneId);
            if (audience <= 0 || !rec.Scenes.TryGetValue(sceneId, out var a)) return 0;
            var t = world.Tuning.Release;
            double appeal = Listening.Appeal(world, state, rec, sceneId);
            double liked = a.FansHeard * Listening.Like(t, appeal + t.FanWarmth) + a.PublicAware * Listening.Like(t, appeal);
            return Math.Min(1, Math.Max(0, liked) * t.LondonShare / audience);
        }

        /// <summary>
        /// How much the locals who heard the record like it, 0..1, from the record's appeal only: the share who liked it ×
        /// how much those care (the weekly listening model's Like and Attach). The rest heard it once and shrugged, so they
        /// count as 0. Not the fans' attachment (SceneSongMemory) and not popularity. Never below 0: the record model has
        /// no "known and disliked" for strangers.
        /// </summary>
        public static double LocalLiking(World world, CareerState state, Recording rec, string sceneId)
        {
            var t = world.Tuning.Release;
            double appeal = Listening.Appeal(world, state, rec, sceneId);
            return Listening.Like(t, appeal) * Listening.Attach(t, appeal);
        }

        private static double Aware(Recording rec, string sceneId) =>
            rec.Scenes.TryGetValue(sceneId, out var a) ? a.FansHeard + a.PublicAware : 0;

        public static SongPerformance Simulate(World world, CareerState state, RepertoireEntry entry)
        {
            var t = world.Tuning.Reception.Simulated;
            var ability = Ability.Of(entry, t);
            if (ability == null) throw new InvalidOperationException("A song with no manual results can't be simulated.");

            double jitter = Rng.For(state.Seed, "simulate", entry.Song.Key, state.Today.Day).Signed(t.JitterPoints / 100.0);
            double percent = Math.Min(ability.Value + jitter, entry.BestPercent);
            percent = Math.Max(0, Math.Min(1, percent));
            return new SongPerformance
            {
                SongKey = entry.Song.Key,
                Outcome = SlotOutcome.Simulated,
                Percent = percent,
                FullCombo = Ability.FullCombosInWindow(entry, t) >= t.FcNeedsOfWindow,
            };
        }

        public static double GigReaction(World world, IReadOnlyList<SongReaction> songs, double setMinutes, double slotMinutes) =>
            GigReaction(world, songs, setMinutes, slotMinutes, out _);

        /// <summary>The gig's reaction with no set order known: the plain length-weighted mean (and the short-set penalty).</summary>
        public static double GigReaction(World world, IReadOnlyList<SongReaction> songs, double setMinutes, double slotMinutes, out Breakdown breakdown) =>
            GigReaction(world, songs, setMinutes, slotMinutes, null, out breakdown);

        /// <summary>
        /// The gig's reaction: the length-weighted mean of the songs' reactions, moved a little by the set's order when
        /// <paramref name="order"/> is given (V4, SetOrder.cs), and the short-set penalty.
        /// </summary>
        public static double GigReaction(World world, IReadOnlyList<SongReaction> songs, double setMinutes, double slotMinutes, SetOrderResult order, out Breakdown breakdown)
        {
            var t = world.Tuning.Reception;
            breakdown = new Breakdown("gig reaction");
            double weight = songs.Sum(s => s.Minutes);
            double mean = weight <= 0 ? 0 : songs.Sum(s => s.Reaction * s.Minutes) / weight;
            breakdown.Add("weighted mean", mean, songs.Count + " songs");
            double penalty = setMinutes < t.ShortSetShare * slotMinutes ? -t.ShortSetPenalty : 0;
            breakdown.Add("short set", penalty);
            double effect = order?.Effect ?? 0;
            var part = breakdown.Add("set order", effect, order == null ? "no order given" : null);
            breakdown.Add("momentum", order?.Momentum ?? 0, "the running mood; counted in the set order");
            if (order != null)
            {
                part.Add("opener", order.Opener);
                part.Add("closer", order.Closer, "fit " + order.CloserFit.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
                part.Add("runs enjoyed", order.Enjoyed, order.EnjoyedScene == null ? null : order.EnjoyedScene + " " + order.EnjoyedKind);
                part.Add("runs that tired", order.Tired, order.TiredScene == null ? null : order.TiredScene + " " + order.TiredKind);
            }

            double total = Clamp(mean + effect + penalty);
            breakdown.Value = total;
            return total;
        }

        /// <summary>
        /// Execution's part of a song's reaction: rough or slowed is a fixed cost, a full combo a fixed bonus, and anything
        /// else is read off the smooth curve (interpolated, no thresholds).
        /// </summary>
        public static double ExecutionOf(ExecutionTuning e, SongPerformance perf)
        {
            if (perf.Outcome == SlotOutcome.Rough || perf.Outcome == SlotOutcome.Slowed) return e.RoughOrSlowed;
            if (perf.FullCombo) return Math.Max(e.Fc, e.At(perf.Percent));
            return e.At(perf.Percent);
        }

        /// <summary>Positive fit flattens past the knee; negative fit counts in full.</summary>
        internal static double Saturate(double fit, double knee) => fit <= 0 || knee <= 0 ? fit : knee * Math.Tanh(fit / knee);

        private static double Clamp(double v) => Math.Max(-1, Math.Min(1, v));
    }
}
