using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace BandCareer.Sim
{
    /// <summary>
    /// The event engine (specs/S4-events.md "The engine", "Frequency bands, activity and scarcity"). Called from three hooks on
    /// states the caller already owns, only with events.enabled on:
    /// <list type="bullet">
    /// <item>every day in Continue (<see cref="Day"/>): offers past their window expire, then each frequency band gets its chance
    /// (conditional and world archetypes), scaled by the band's activity, with a minimum gap per band;</item>
    /// <item>every Monday in Continue after the week's listening (<see cref="Monday"/>): simulation-driven events from the week
    /// (a station's add, a review, a reassessment, then the week itself), then the "Around the scene" digest;</item>
    /// <item>after every gig in PlayGig (<see cref="AfterGig"/>), and inside the week's listening for each spark (<see cref="Spark"/>).</item>
    /// </list>
    /// Every draw is its own <c>Rng.For(seed, "event", ...)</c> stream, so switching events on never changes any other draw. Each
    /// event's circumstances (who, where, a luck seed) are drawn once when it fires and saved with it, so a reload never rerolls them.
    /// </summary>
    public static class EventEngine
    {
        private static readonly ConditionalWeakTable<EventArchetype, HashSet<string>> TriggerCache = new ConditionalWeakTable<EventArchetype, HashSet<string>>();

        /// <summary>
        /// The triggers a simulation-driven archetype answers: the kinds in its trigger conditions (sparkSize means a spark). One
        /// without a trigger condition answers the week. Conditional and world archetypes answer none (they're the daily bands').
        /// </summary>
        public static HashSet<string> TriggerKinds(EventArchetype a) => TriggerCache.GetValue(a, x =>
        {
            var kinds = new HashSet<string>();
            void Walk(ConditionNode n)
            {
                if (n == null) return;
                if (n.Op == "trigger" && n.Args?["kind"] != null) kinds.Add((string) n.Args["kind"]);
                else if (n.Op == "sparkSize") kinds.Add("spark");
                if (n.Op != "not") foreach (var c in n.Children) Walk(c);
            }

            Walk(x.Conditions);
            if (x.Source == EventSource.Simulation && kinds.Count == 0) kinds.Add("week");
            return kinds;
        });

        // ---- activity ----

        /// <summary>
        /// 0-1: gigs played, studio sessions started, offers taken and releases with listeners in the last events.activityWeeks, over
        /// events.activityFull. A dormant band is near 0 and hardly gets any daily events.
        /// </summary>
        public static double Activity(World w, CareerState s, Breakdown bd = null)
        {
            var t = w.Tuning.Events;
            var since = s.Today.AddDays(-7 * t.ActivityWeeks);
            bool In(GameDate d) => d > since && d <= s.Today;
            int gigs = s.Gigs.Count(g => In(g.Date));
            int studio = s.StudioSessions.Count(x => x != null && In(x.First));
            int offers = s.Offers.Count(o => o != null && o.Status == OfferStatus.Accepted && o.AnsweredOn.HasValue && In(o.AnsweredOn.Value));
            int listened = s.Releases.Count(r => r.Date <= s.Today && ReleaseListens(s, r) >= t.ActivityListens);
            double n = gigs + studio + offers + listened;
            double a = t.ActivityFull > 0 ? Math.Min(1, n / t.ActivityFull) : 1;
            if (bd != null)
            {
                var p = bd.Add("activity", a, "things in the last " + t.ActivityWeeks + " weeks / activityFull " + t.ActivityFull);
                p.Add("gigs", gigs);
                p.Add("studio sessions", studio);
                p.Add("offers taken", offers);
                p.Add("releases with listeners", listened);
            }

            return a;
        }

        private static double ReleaseListens(CareerState s, Release r)
        {
            var ids = r.Tracks != null && r.Tracks.Count > 0 ? r.Tracks : new List<int> { r.ASide };
            return s.Recordings.Where(x => ids.Contains(x.Id) || x.Id == r.BSide).Sum(x => (double) x.LastListens);
        }

        // ---- scarcity ----

        /// <summary>Why an archetype can't fire now (cooldown, one-time, open offers), or null when nothing blocks it.</summary>
        public static string Blocked(World w, CareerState s, EventArchetype a)
        {
            var last = s.EventLog.LastOrDefault(e => e != null && e.Archetype == a.Id);
            if (last != null)
            {
                if (a.OneTime) return "one-time, fired on " + last.Date;
                if (s.Today.Day - last.Date.Day < a.CooldownDays) return "cooling down until " + last.Date.AddDays(a.CooldownDays);
            }

            if ((a.Format == EventFormat.Opportunity || a.Format == EventFormat.Decision) && EventOffers.OpenCount(s) >= w.Tuning.Events.MaxOpenOffers)
                return "already " + EventOffers.OpenCount(s) + " open offers";
            return null;
        }

        /// <summary>The archetypes that can happen now, with their subjects and weights (the designer view lists the blocked ones too).</summary>
        public static List<EventCandidate> Eligible(World w, CareerState s, IEnumerable<EventArchetype> archetypes, EventTrigger trigger, string key, Breakdown bd = null)
        {
            var list = new List<EventCandidate>();
            foreach (var a in archetypes)
            {
                var why = Blocked(w, s, a);
                if (why != null)
                {
                    bd?.Add(a.Id, 0, why);
                    continue;
                }

                var rng = Rng.For(s.Seed, "event", "subjects", key, a.Id, s.Today.Day);
                var c = EventEligibility.Check(new EventContext(w, s, trigger), a, ref rng);
                if (c == null)
                {
                    bd?.Add(a.Id, 0, "not eligible");
                    continue;
                }

                if (bd != null)
                {
                    var p = bd.Add(a.Id, c.Weight, "eligible");
                    foreach (var b in c.Boosted) p.Add("booster " + b.When, b.Factor);
                    foreach (var kv in c.Subjects) p.Add("subject " + kv.Key, 0, kv.Value.Key);
                }

                list.Add(c);
            }

            return list;
        }

        /// <summary>A weighted, seeded pick.</summary>
        public static EventCandidate Choose(IReadOnlyList<EventCandidate> list, ref Rng rng)
        {
            if (list.Count == 0) return null;
            double sum = list.Sum(c => c.Weight);
            double x = rng.NextDouble() * sum;
            foreach (var c in list)
            {
                x -= c.Weight;
                if (x < 0) return c;
            }

            return list[list.Count - 1];
        }

        // ---- firing ----

        /// <summary>
        /// Fires a candidate: logs the event, draws its circumstances and luck once, creates any new person it needs, words it, opens
        /// a decision's offer and runs its consequences. Returns what the consequences did (the spark hook reads HoldSpark).
        /// </summary>
        public static EventEffects Fire(Career c, CareerState s, EventCandidate cand, EventTrigger trigger = null, string key = null)
        {
            var a = cand.Archetype;
            var luckRng = Rng.For(s.Seed, "event", "luck", key ?? "", a.Id, s.Today.Day);
            var ev = new EventRecord
            {
                Id = s.TakeEventId(), Archetype = a.Id, Date = s.Today, Format = a.Format,
                Subjects = cand.Subjects.ToDictionary(kv => kv.Key, kv => kv.Value.Copy()),
                Circumstances = new EventCircumstances { LuckSeed = luckRng.NextULong() },
            };
            var variants = cand.Variants != null && cand.Variants.Count > 0 ? cand.Variants : a.Variants;
            var vr = Rng.For(ev.Circumstances.LuckSeed, "variant");
            var variant = variants[vr.Int(0, variants.Count)];
            ev.Variant = variant.Id;
            s.EventLog.Add(ev);

            var fx = new EventEffects(c, s, ev, a, trigger);
            EventCast.ResolveNew(fx);
            var cs = ev.Circumstances;
            cs.PersonId = fx.First(SubjectKind.Person) is EventSubject p && int.TryParse(p.Id, out var pid) ? pid : (int?) null;
            cs.ArtistKey = fx.First(SubjectKind.Artist)?.Id;
            cs.VenueId = fx.First(SubjectKind.Venue)?.Id;
            cs.PlaceId = fx.First(SubjectKind.Place)?.Id;
            ev.Line = variant.Lines.Count == 0 ? null : EventText.Fill(c.World, s, variant.Lines[vr.Int(0, variant.Lines.Count)], ev.Subjects);
            ReviewQuotes.ForEvent(c.World, s, c, ev, fx);
            if (a.Format == EventFormat.Decision) fx.Offer = EventOffers.OpenDecision(fx);
            EventConsequences.Run(a.Consequences, fx);
            return fx;
        }

        /// <summary>The archetypes that can fire: drafts (waiting on a later ticket) never do.</summary>
        private static IEnumerable<EventArchetype> Archetypes(World w) => (w.Events?.Archetypes ?? Enumerable.Empty<EventArchetype>()).Where(a => !a.Draft);

        /// <summary>A simulation-driven event for one trigger: at most one, weighted among the archetypes that answer it.</summary>
        internal static EventEffects Simulated(Career c, CareerState s, EventTrigger trigger, string key, Breakdown bd = null)
        {
            var w = c.World;
            var pool = Archetypes(w).Where(a => a.Source == EventSource.Simulation && TriggerKinds(a).Contains(trigger.Kind));
            var part = bd?.Add(key, 0, "trigger " + trigger.Kind);
            var list = Eligible(w, s, pool, trigger, key, part);
            var rng = Rng.For(s.Seed, "event", "pick", key, s.Today.Day);
            var pick = Choose(list, ref rng);
            if (pick == null) return null;
            if (part != null) part.Value = 1;
            part?.Add("picked " + pick.Archetype.Id, pick.Weight);
            return Fire(c, s, pick, trigger, key);
        }

        // ---- the hooks ----

        /// <summary>The daily pass: expiring offers, then each frequency band's chance. Returns the events that fired.</summary>
        public static List<EventRecord> Day(Career c, CareerState s, Breakdown bd = null)
        {
            var w = c.World;
            var t = w.Tuning.Events;
            var fired = new List<EventRecord>();
            EventCast.EnsureLocals(w, s);
            Expire(c, s);
            double activity = Activity(w, s, bd);
            foreach (EventBand band in Enum.GetValues(typeof(EventBand)))
            {
                var bt = t.Bands.For(band);
                var part = bd?.Add(band.ToString().ToLowerInvariant(), 0);
                var last = LastDayIn(w, s, band);
                if (last.HasValue && s.Today.Day - last.Value < bt.MinGapDays)
                {
                    part?.Add("gap", s.Today.Day - last.Value, "under minGapDays " + bt.MinGapDays);
                    continue;
                }

                double chance = bt.MeanDays > 0 ? activity / bt.MeanDays : 0;
                var roll = Rng.For(s.Seed, "event", "band", band, s.Today.Day).NextDouble();
                part?.Add("chance", chance, "activity / meanDays " + bt.MeanDays);
                part?.Add("roll", roll);
                if (!(roll < chance)) continue;

                var pool = Archetypes(w).Where(a => a.Band == band && a.Source != EventSource.Simulation);
                string key = "day:" + band;
                var list = Eligible(w, s, pool, null, key, part);
                var rng = Rng.For(s.Seed, "event", "pick", key, s.Today.Day);
                var pick = Choose(list, ref rng);
                if (pick == null) continue;
                if (part != null) part.Value = 1;
                part?.Add("picked " + pick.Archetype.Id, pick.Weight);
                fired.Add(Fire(c, s, pick, null, key).Event);
            }

            return fired;
        }

        private static readonly ConditionalWeakTable<EventsData, Dictionary<string, EventBand>> BandCache = new ConditionalWeakTable<EventsData, Dictionary<string, EventBand>>();

        /// <summary>The day of the latest event in a band (any source), or null.</summary>
        private static int? LastDayIn(World w, CareerState s, EventBand band)
        {
            if (w.Events == null) return null;
            var bands = BandCache.GetValue(w.Events, d => d.Archetypes.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First().Band));
            for (int i = s.EventLog.Count - 1; i >= 0; i--)
            {
                var e = s.EventLog[i];
                if (e != null && e.Archetype != null && bands.TryGetValue(e.Archetype, out var b) && b == band) return e.Date.Day;
            }

            return null;
        }

        /// <summary>The Monday pass, after the week's listening: the week's simulation-driven events, then the digest.</summary>
        public static List<EventRecord> Monday(Career c, CareerState s, IReadOnlyList<ListeningEvent> week, Breakdown bd = null)
        {
            EventCast.EnsureLocals(c.World, s);
            var fired = new List<EventRecord>();
            int n = 0;
            foreach (var ev in week ?? new List<ListeningEvent>())
            {
                EventTrigger trigger = null;
                switch (ev.Kind)
                {
                    case ListeningEventKind.RadioAdded:
                        trigger = new EventTrigger { Kind = "radio", RecordingId = ev.RecordingId, SceneId = ev.SceneId };
                        break;
                    case ListeningEventKind.Reviewed:
                        trigger = new EventTrigger { Kind = "review", ReleaseId = ev.ReleaseId, PublicationId = ev.PublicationId };
                        break;
                    case ListeningEventKind.Reassessed:
                        trigger = new EventTrigger { Kind = "reassessment", ReleaseId = ev.ReleaseId, PublicationId = ev.PublicationId };
                        break;
                }

                if (trigger == null) continue;
                var fx = Simulated(c, s, trigger, trigger.Kind + ":" + n++, bd);
                if (fx != null) fired.Add(fx.Event);
            }

            var weekly = Simulated(c, s, new EventTrigger { Kind = "week" }, "week", bd);
            if (weekly != null) fired.Add(weekly.Event);
            EventText.Digest(c, s);
            return fired;
        }

        /// <summary>Gig-driven events, after the gig is resolved.</summary>
        public static List<EventRecord> AfterGig(Career c, CareerState s, GigRecord gig, Breakdown bd = null)
        {
            EventCast.EnsureLocals(c.World, s);
            var fx = Simulated(c, s, new EventTrigger { Kind = "gig", GigId = gig.Id }, "gig:" + gig.Id, bd);
            return fx == null ? new List<EventRecord>() : new List<EventRecord> { fx.Event };
        }

        /// <summary>The spark's size word from its size draw's quantile (events.sparkMagnitudes).</summary>
        public static string SparkSize(Tuning t, double quantile)
        {
            var m = t.Events.SparkMagnitudes;
            return quantile >= m.Huge ? "huge" : quantile >= m.Large ? "large" : quantile >= m.Medium ? "medium" : "small";
        }

        /// <summary>
        /// A spark's story, asked before its contacts are added. The spark itself is already decided. Returns true when the story
        /// holds the contacts (a decision); with no fitting story (or all cooling down) it's delivered with the S2 spark words.
        /// </summary>
        internal static bool Spark(Career c, CareerState s, Recording rec, string sceneId, double contacts, double quantile, ListeningEvent ev)
        {
            EventCast.EnsureLocals(c.World, s);
            var trigger = new EventTrigger
            {
                Kind = "spark", RecordingId = rec.Id, SceneId = sceneId, Size = SparkSize(c.Tuning, quantile), Contacts = contacts,
            };
            var fx = Simulated(c, s, trigger, "spark:" + rec.Id);
            if (fx == null) return false;
            ev.EventId = fx.Event.Id;
            return fx.HoldSpark;
        }

        /// <summary>Offers past their window expire (as a decline: nothing but the log changes; a held spark is dropped).</summary>
        internal static void Expire(Career c, CareerState s)
        {
            foreach (var o in s.Offers.Where(o => o != null && o.IsOpen && o.Closes < s.Today).ToList())
            {
                o.Status = OfferStatus.Expired;
                o.AnsweredOn = s.Today;
                var ev = s.EventLog.FirstOrDefault(e => e.Id == o.EventId);
                if (ev != null && ev.OfferId == o.Id)
                {
                    ev.Answer = "expired";
                    ev.AnsweredOn = s.Today;
                }

                s.HeldSparks.RemoveAll(h => h.OfferId == o.Id);
            }
        }
    }
}
