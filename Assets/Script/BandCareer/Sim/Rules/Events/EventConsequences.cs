using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>A compiled consequence: what it does to the state the engine owns.</summary>
    public delegate void ConsequenceFn(EventEffects fx);

    /// <summary>
    /// What a consequence works on: the event that fired (its record, archetype, subjects and trigger), its offer when it has one,
    /// and the state the engine already owns (a copy inside Continue, PlayGig or an answer). Random draws come from the event's own
    /// luck seed, so a reload never rerolls them.
    /// </summary>
    public sealed class EventEffects
    {
        public Career Career { get; }
        public World World => Career.World;
        public CareerState State { get; }
        public EventRecord Event { get; }
        public EventArchetype Archetype { get; }
        public EventTrigger Trigger { get; }
        /// <summary>The event's offer (opportunities, decisions), or null.</summary>
        public Offer Offer { get; internal set; }
        /// <summary>accepted, declined, expired or a decision's option id while an answer's consequences run; null when it fires.</summary>
        public string Answer { get; internal set; }
        /// <summary>Set by holdSpark while a spark's story is told: the spark's contacts wait on the decision.</summary>
        public bool HoldSpark { get; internal set; }

        private int _draws;

        public EventEffects(Career career, CareerState state, EventRecord ev, EventArchetype archetype, EventTrigger trigger = null, Offer offer = null)
        {
            Career = career ?? throw new ArgumentNullException(nameof(career));
            State = state ?? throw new ArgumentNullException(nameof(state));
            Event = ev ?? throw new ArgumentNullException(nameof(ev));
            Archetype = archetype ?? throw new ArgumentNullException(nameof(archetype));
            Trigger = trigger;
            Offer = offer;
        }

        public GameDate Today => State.Today;

        /// <summary>A stream from the event's luck seed. Each call gives a new stream; the order of consequences fixes them.</summary>
        public Rng Luck(string what) => Rng.For(Event.Circumstances?.LuckSeed ?? 0, what, Answer ?? "", _draws++);

        public EventSubject Subject(string slot) => slot != null && Event.Subjects.TryGetValue(slot, out var s) ? s : null;

        /// <summary>The first subject of a kind, in slot order.</summary>
        public EventSubject First(SubjectKind kind)
        {
            foreach (var spec in Archetype.Subjects)
                if (spec.Kind == kind && Event.Subjects.TryGetValue(spec.Slot, out var s)) return s;
            return Event.Subjects.Values.FirstOrDefault(x => x.Is(kind));
        }

        /// <summary>The slot's subject, or the first of the kinds when no slot is named.</summary>
        public EventSubject SlotOr(string slot, params SubjectKind[] kinds)
        {
            if (slot != null) return Subject(slot);
            foreach (var k in kinds)
            {
                var s = First(k);
                if (s != null) return s;
            }

            return null;
        }

        public CastMember Person(EventSubject s) =>
            s != null && s.Is(SubjectKind.Person) && int.TryParse(s.Id, out var id) ? State.Cast.FirstOrDefault(c => c.Id == id) : null;

        public Recording Recording(EventSubject s)
        {
            if (s == null) return null;
            if (s.Is(SubjectKind.Recording) && int.TryParse(s.Id, out var id)) return State.Recordings.FirstOrDefault(r => r.Id == id);
            if (s.Is(SubjectKind.Song)) return State.Recordings.Where(r => r.SongKey == s.Id).OrderBy(r => r.Id).FirstOrDefault();
            return null;
        }

        public Release Release(EventSubject s) =>
            s != null && s.Is(SubjectKind.Album) && int.TryParse(s.Id, out var id) ? State.Releases.FirstOrDefault(r => r.Id == id) : null;
    }

    /// <summary>
    /// The named consequences events.json may use (specs/S4-events.md "Consequences"). Each is compiled once from its arguments
    /// (unknown or bad arguments fail the load, naming the archetype) and goes through an existing mechanic. None ever removes a
    /// recording, mastery, a repertoire song, a release, fan history or a gig record, and none gives or takes fans: fans only change
    /// through gigs, listening and the S3 change rules.
    /// </summary>
    public static class EventConsequences
    {
        private delegate ConsequenceFn Compiler(DataArgs a, CompileScope s);

        private static readonly Dictionary<string, Compiler> Registry = new Dictionary<string, Compiler>
        {
            // words
            ["post"] = Post,
            ["digest"] = Digest,
            ["history"] = History,
            // offers
            ["offer"] = MakeOffer,
            ["specialGig"] = SpecialGig,
            ["releaseIdea"] = ReleaseIdea,
            // exposure, through existing paths only
            ["deliverSpark"] = DeliverSpark,
            ["holdSpark"] = HoldSpark,
            ["dropSpark"] = DropSpark,
            ["exposure"] = Exposure,
            // money
            ["cost"] = Cost,
            ["fee"] = Fee,
            // setbacks
            ["turnout"] = Turnout,
            ["cancelNoFault"] = CancelNoFault,
            ["moveStudioSession"] = MoveStudioSession,
            ["firstWeekReach"] = FirstWeekReach,
            ["delayReview"] = DelayReview,
            // people and threads
            ["meet"] = Meet,
            ["warmth"] = Warmth,
            ["careerStep"] = CareerStep,
            ["startThread"] = StartThread,
            ["advanceThread"] = AdvanceThread,
            ["completeThread"] = CompleteThread,
            // the world
            ["closeVenue"] = CloseVenue,
            ["closePublication"] = ClosePublication,
            ["endShow"] = EndShow,
        };

        public static IReadOnlyCollection<string> Names => Registry.Keys;

        public static bool Has(string name) => Registry.ContainsKey(name);

        /// <summary>Compiles one consequence. The scope's slots are the archetype's subjects.</summary>
        public static ConsequenceFn Compile(string name, JToken args, CompileScope scope)
        {
            if (!Registry.TryGetValue(name, out var compile)) throw new EventDataException(scope.Where + ": unknown consequence '" + name + "'");
            if (args != null && args.Type != JTokenType.Object && args.Type != JTokenType.Null)
                throw new EventDataException(scope.Where + ": consequence " + name + " takes an object of arguments");
            var a = new DataArgs(args is JObject o ? o : new JObject(), scope.Where + ", consequence " + name);
            var fn = compile(a, scope);
            a.Done();
            return fn;
        }

        public static void Run(IEnumerable<ConsequenceSpec> list, EventEffects fx)
        {
            foreach (var c in list ?? Enumerable.Empty<ConsequenceSpec>())
                c.Run?.Invoke(fx);
        }

        // ---- helpers ----

        private static (int min, int max) Amount(DataArgs a)
        {
            var amount = a.Int("amount");
            var min = a.Int("min");
            var max = a.Int("max");
            if (amount.HasValue && (min.HasValue || max.HasValue)) throw a.Fail("give amount, or min and max, not both");
            if (amount.HasValue) min = max = amount;
            if (!min.HasValue || !max.HasValue) throw a.Fail("needs amount, or min and max");
            if (min < 0) throw a.Fail("amounts are never below 0");
            if (min > max) throw a.Fail("min is above max");
            return (min.Value, max.Value);
        }

        private static int Draw(EventEffects fx, string what, (int min, int max) r)
        {
            var rng = fx.Luck(what);
            return rng.Int(r.min, r.max + 1);
        }

        private static double Factor(DataArgs a, string key = "factor")
        {
            var f = a.Double(key) ?? throw a.Fail("needs " + key);
            if (!(f > 0) || f > 2) throw a.Fail(key + " " + f + " must be above 0 and at most 2");
            return f;
        }

        private static string PersonSlot(DataArgs a, CompileScope s, string key = "person", bool required = false)
        {
            var slot = s.Slot(a, key, SubjectKind.Person);
            if (required && slot == null)
            {
                if (s.Slots.Count(x => x.Value == SubjectKind.Person) == 0) throw a.Fail("needs a person: the archetype picks nobody");
            }

            return slot;
        }

        private static string Family(DataArgs a, CompileScope s)
        {
            var fam = a.String("family") ?? s.Archetype?.Family;
            if (fam == null) throw a.Fail("needs a family (the archetype has none)");
            if (s.Data != null && s.Data.Families.Count > 0 && s.Data.Families.All(f => f.Id != fam)) throw a.Fail("unknown family '" + fam + "'");
            return fam;
        }

        private static bool Triggers(CompileScope s, string kind)
        {
            if (s.Archetype == null) return true;
            return EventEngine.TriggerKinds(s.Archetype).Contains(kind);
        }

        // ---- words ----

        /// <summary>Its own message in the inbox (kind "event"), linked to the event, its person, venue, recording and record.</summary>
        private static ConsequenceFn Post(DataArgs a, CompileScope s) => fx =>
        {
            if (fx.Event.MessageId.HasValue && fx.Answer == null) return;
            var m = EventText.Post(fx, "event");
            if (!fx.Event.MessageId.HasValue) fx.Event.MessageId = m.Id;
        };

        /// <summary>An item for Monday's "Around the scene" digest.</summary>
        private static ConsequenceFn Digest(DataArgs a, CompileScope s) => fx => fx.Event.Digest = true;

        /// <summary>The event joins the history of a subject (a song, recording, album, venue, place or person page).</summary>
        private static ConsequenceFn History(DataArgs a, CompileScope s)
        {
            var slot = a.Required("on");
            if (!s.Slots.ContainsKey(slot)) throw a.Fail("on names slot '" + slot + "', which the archetype doesn't pick");
            return fx =>
            {
                if (fx.Subject(slot) != null && !fx.Event.History.Contains(slot)) fx.Event.History.Add(slot);
            };
        }

        // ---- offers ----

        /// <summary>Opens the archetype's offer with its window (events.windows), its special gig or release idea, and its message.</summary>
        private static ConsequenceFn MakeOffer(DataArgs a, CompileScope s)
        {
            if (s.Archetype != null && s.Archetype.Offer == null) throw a.Fail("the archetype has no offer to make");
            return fx =>
            {
                if (fx.Offer != null || fx.Archetype.Offer == null) return;
                fx.Offer = EventOffers.Open(fx, fx.Archetype.Offer);
            };
        }

        /// <summary>Books the accepted offer's special gig on its date (a booking with a Special spec, played through PlayGig).</summary>
        private static ConsequenceFn SpecialGig(DataArgs a, CompileScope s) => fx => EventOffers.Book(fx);

        /// <summary>Opens an S2/S3 action for the player (promote the B-side, release an unused recording...). They still do it themselves.</summary>
        private static ConsequenceFn ReleaseIdea(DataArgs a, CompileScope s)
        {
            var idea = a.OneOf("idea", EventVocabulary.ReleaseIdeas) ?? throw a.Fail("needs idea");
            var recSlot = s.Slot(a, "recording", SubjectKind.Recording, SubjectKind.Song);
            var relSlot = s.Slot(a, "release", SubjectKind.Album);
            return fx => EventOffers.OpenIdea(fx, idea, fx.Recording(fx.SlotOr(recSlot, SubjectKind.Recording, SubjectKind.Song)),
                fx.Release(fx.SlotOr(relSlot, SubjectKind.Album)));
        }

        // ---- sparks ----

        /// <summary>
        /// The spark reaches people. Told with the spark, that's what happens anyway; answering a decision that held it, its contacts
        /// go to the recording's pending exposure, counted next Monday: the same contacts the spark would have added.
        /// </summary>
        private static ConsequenceFn DeliverSpark(DataArgs a, CompileScope s) => fx =>
        {
            foreach (var held in HeldFor(fx).ToList())
            {
                var rec = fx.State.Recordings.FirstOrDefault(r => r.Id == held.RecordingId);
                if (rec != null) rec.In(held.SceneId).Pending += held.Size;
                fx.State.HeldSparks.Remove(held);
            }
        };

        /// <summary>The spark's contacts wait on the decision (the archetype must be a decision told with a spark).</summary>
        private static ConsequenceFn HoldSpark(DataArgs a, CompileScope s)
        {
            if (s.Archetype != null && s.Archetype.Format != EventFormat.Decision) throw a.Fail("only a decision can hold a spark");
            if (!Triggers(s, "spark")) throw a.Fail("only a spark's story can hold it (add a trigger spark condition)");
            return fx =>
            {
                var t = fx.Trigger;
                if (t?.Kind != "spark" || !t.RecordingId.HasValue || t.SceneId == null) return;
                fx.HoldSpark = true;
                fx.State.HeldSparks.Add(new HeldSpark
                {
                    RecordingId = t.RecordingId.Value, SceneId = t.SceneId, Size = t.Contacts, Date = fx.Today, OfferId = fx.Offer?.Id, EventId = fx.Event.Id,
                });
            };
        }

        /// <summary>A held spark's contacts are dropped: nobody new hears it through this.</summary>
        private static ConsequenceFn DropSpark(DataArgs a, CompileScope s) => fx =>
        {
            foreach (var held in HeldFor(fx).ToList()) fx.State.HeldSparks.Remove(held);
        };

        /// <summary>
        /// A few new people hear a released recording (a local radio play, a blog post): min to max contacts, drawn once, go to its
        /// pending exposure in one scene and are counted next Monday like word of mouth. The scene is the person's (a presenter's
        /// or blogger's), else the trigger's, else where the band has most fans. Small numbers: the local scene, not a spark.
        /// </summary>
        private static ConsequenceFn Exposure(DataArgs a, CompileScope s)
        {
            var r = Amount(a);
            var recSlot = s.Slot(a, "recording", SubjectKind.Recording, SubjectKind.Song);
            var personSlot = s.Slot(a, "person", SubjectKind.Person);
            return fx =>
            {
                var x = fx.SlotOr(recSlot, SubjectKind.Recording, SubjectKind.Song);
                // A song: its released recording people have heard most (a demo of it may come first by id).
                var rec = x != null && x.Is(SubjectKind.Song)
                    ? fx.State.Recordings.Where(r => r.SongKey == x.Id && r.IsOut(fx.Today)).OrderByDescending(r => r.TotalListens).ThenBy(r => r.Id).FirstOrDefault()
                    : fx.Recording(x);
                if (rec == null || !rec.IsOut(fx.Today)) return;
                var scene = fx.Person(fx.SlotOr(personSlot, SubjectKind.Person))?.Scene ?? fx.Trigger?.SceneId
                            ?? fx.State.Fans.Where(kv => kv.Value != null).OrderByDescending(kv => kv.Value.Total).ThenBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key).FirstOrDefault()
                            ?? fx.World.Scenes.FirstOrDefault()?.Id;
                if (scene == null) return;
                rec.In(scene).Pending += Draw(fx, "exposure", r);
            };
        }

        private static IEnumerable<HeldSpark> HeldFor(EventEffects fx) => fx.State.HeldSparks.Where(h => h.EventId == fx.Event.Id);

        // ---- money ----

        /// <summary>A bill (a repair, a breakdown): amount, or min and max drawn once from the event's luck.</summary>
        private static ConsequenceFn Cost(DataArgs a, CompileScope s)
        {
            var r = Amount(a);
            return fx => Money.Bill(fx.State, LedgerKinds.Event, Draw(fx, "cost", r), eventId: fx.Event?.Id); // MONEY T127: never below zero
        }

        /// <summary>A fee: on the offer's special gig when there is one (paid when it's played), else paid now.</summary>
        private static ConsequenceFn Fee(DataArgs a, CompileScope s)
        {
            var r = Amount(a);
            return fx =>
            {
                int fee = Draw(fx, "fee", r);
                if (fx.Offer?.Special != null) fx.Offer.Special.Fee = fee;
                else Money.Record(fx.State, LedgerKinds.Event, fee, eventId: fx.Event?.Id); // MONEY T127
            };
        }

        // ---- setbacks ----

        /// <summary>A factor on the attendance of the next booked gig within `days` (default 1): bad weather, a strike. Nothing else.</summary>
        private static ConsequenceFn Turnout(DataArgs a, CompileScope s)
        {
            double factor = Factor(a);
            int days = a.Int("days", 1);
            return fx =>
            {
                var b = NextBooking(fx, days);
                if (b != null) b.Turnout = (b.Turnout ?? 1) * factor;
            };
        }

        private static Booking NextBooking(EventEffects fx, int days) =>
            fx.State.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= fx.Today && b.Date <= fx.Today.AddDays(days))
                .OrderBy(b => b.Date.Day).ThenBy(b => b.Id).FirstOrDefault();

        /// <summary>
        /// Cancels a booking with nobody at fault: no cooldown, no cost, no buzz lost. The next gig within `days` (default 1), or every
        /// booked gig at the venue slot's venue from today.
        /// </summary>
        private static ConsequenceFn CancelNoFault(DataArgs a, CompileScope s)
        {
            int days = a.Int("days", 1);
            var venueSlot = s.Slot(a, "venue", SubjectKind.Venue);
            return fx =>
            {
                if (venueSlot != null)
                {
                    var v = fx.Subject(venueSlot)?.Id;
                    foreach (var b in fx.State.Bookings.Where(b => b.Status == BookingStatus.Booked && b.VenueId == v && b.Date >= fx.Today))
                    {
                        b.Status = BookingStatus.Cancelled;
                        Money.Release(fx.State, b.Id); // MONEY: nobody's fault, so it all comes back
                    }

                    return;
                }

                var next = NextBooking(fx, days);
                if (next == null) return;
                next.Status = BookingStatus.Cancelled;
                Money.Release(fx.State, next.Id);
            };
        }

        /// <summary>
        /// A studio session still running is pushed back `days`: its days after today move later, and so do its recordings made on
        /// them. Never onto a booked gig (then nothing moves).
        /// </summary>
        private static ConsequenceFn MoveStudioSession(DataArgs a, CompileScope s)
        {
            int days = a.Int("days") ?? throw a.Fail("needs days");
            if (days < 1 || days > 60) throw a.Fail("days " + days + " isn't 1-60");
            return fx =>
            {
                var today = fx.Today;
                var session = fx.State.StudioSessions.Where(x => x.Last > today).OrderBy(x => x.First.Day).FirstOrDefault();
                if (session == null) return;
                int from = Math.Max(session.First.Day, today.Day + 1);
                var newLast = session.Last.AddDays(days);
                if (fx.State.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date.Day >= from && b.Date <= newLast)) return;
                var oldLast = session.Last;
                session.Last = newLast;
                if (session.First.Day > today.Day) session.First = session.First.AddDays(days);
                foreach (var r in fx.State.Recordings.Where(r => r.RecordedOn.Day >= from && r.RecordedOn <= oldLast && r.ProjectId == session.ProjectId))
                    r.RecordedOn = r.RecordedOn.AddDays(days);
                if (session.ProjectId.HasValue)
                {
                    var p = fx.State.Projects.FirstOrDefault(x => x.Id == session.ProjectId);
                    if (p != null && p.LastSessionOn.HasValue && p.LastSessionOn.Value < newLast) p.LastSessionOn = newLast;
                }
            };
        }

        /// <summary>A factor on the first-week following of the next release out within `days` (default 28), or the album slot's record.</summary>
        private static ConsequenceFn FirstWeekReach(DataArgs a, CompileScope s)
        {
            double factor = Factor(a);
            int days = a.Int("days", 28);
            var relSlot = s.Slot(a, "release", SubjectKind.Album);
            return fx =>
            {
                var rel = relSlot != null
                    ? fx.Release(fx.Subject(relSlot))
                    : fx.State.Releases.Where(r => r.Date > fx.Today && r.Date <= fx.Today.AddDays(days)).OrderBy(r => r.Date.Day).ThenBy(r => r.Id).FirstOrDefault();
                if (rel == null || rel.Date.Day + 7 <= fx.Today.Day) return;
                rel.FirstWeekReach = (rel.FirstWeekReach ?? 1) * factor;
            };
        }

        /// <summary>
        /// A publication's review of an EP or album comes `weeks` later (1-8): it decides on the record then instead of in release week.
        /// The record is the album slot's, else the next EP or album out within 28 days; the publication the slot's, else one drawn.
        /// </summary>
        private static ConsequenceFn DelayReview(DataArgs a, CompileScope s)
        {
            int weeks = a.Int("weeks") ?? throw a.Fail("needs weeks");
            if (weeks < 1 || weeks > 8) throw a.Fail("weeks " + weeks + " isn't 1-8");
            var pubSlot = s.Slot(a, "publication", SubjectKind.Publication);
            var relSlot = s.Slot(a, "release", SubjectKind.Album);
            return fx =>
            {
                var rel = relSlot != null
                    ? fx.Release(fx.Subject(relSlot))
                    : fx.State.Releases.Where(r => r.Kind != ReleaseKind.Single && r.Date >= fx.Today && r.Date <= fx.Today.AddDays(28))
                        .OrderBy(r => r.Date.Day).ThenBy(r => r.Id).FirstOrDefault();
                if (rel == null || rel.Kind == ReleaseKind.Single || rel.Date < fx.Today) return;
                string pub = pubSlot != null ? fx.Subject(pubSlot)?.Id : null;
                if (pub == null)
                {
                    var pubs = fx.World.Publications ?? new List<PublicationDef>();
                    if (pubs.Count == 0) return;
                    var rng = fx.Luck("delayReview");
                    pub = pubs[rng.Int(0, pubs.Count)].Id;
                }

                if (!fx.State.Press.TryGetValue(pub, out var mem))
                {
                    mem = new PublicationMemory();
                    fx.State.Press[pub] = mem;
                }

                if (mem.Reviews.Any(r => r.ReleaseId == rel.Id) || mem.Passed.Contains(rel.Id) || mem.Delayed.Any(d => d.ReleaseId == rel.Id)) return;
                mem.Delayed.Add(new DelayedReview { ReleaseId = rel.Id, Until = rel.Date.AddDays(7 * weeks), EventId = fx.Event.Id });
            };
        }

        // ---- people and threads ----

        /// <summary>
        /// The band meets someone: the person slot's (a new person is created for a "new:" subject before consequences run), else the
        /// first subject of the role, else a new person of the role. Their history gets the event.
        /// </summary>
        private static ConsequenceFn Meet(DataArgs a, CompileScope s)
        {
            var slot = s.Slot(a, "person", SubjectKind.Person);
            var role = s.Role(a, "role");
            if (slot == null && role == null) throw a.Fail("needs person (a slot) or role");
            return fx =>
            {
                CastMember p = slot != null ? fx.Person(fx.Subject(slot)) : null;
                if (p == null && role != null)
                    p = fx.Event.Subjects.Values.Select(fx.Person).FirstOrDefault(x => x != null && x.Role == role)
                        ?? EventCast.Create(fx, role);
                if (p != null && !p.Events.Contains(fx.Event.Id)) p.Events.Add(fx.Event.Id);
            };
        }

        /// <summary>A person's warmth moves by `by` (-1..1), kept within -1..1. Never used for a decline.</summary>
        private static ConsequenceFn Warmth(DataArgs a, CompileScope s)
        {
            var slot = PersonSlot(a, s, "person", true);
            double by = a.Double("by") ?? throw a.Fail("needs by");
            if (by < -1 || by > 1 || by == 0) throw a.Fail("by " + by + " must be -1..1 and not 0");
            return fx =>
            {
                var p = fx.Person(fx.SlotOr(slot, SubjectKind.Person));
                if (p != null) p.Warmth = Math.Max(-1, Math.Min(1, p.Warmth + by));
            };
        }

        /// <summary>A person climbs `steps` (default 1) on their role's ladder, never past its top, and it goes in their career.</summary>
        private static ConsequenceFn CareerStep(DataArgs a, CompileScope s)
        {
            var slot = PersonSlot(a, s, "person", true);
            int steps = a.Int("steps", 1);
            if (steps < 1) throw a.Fail("steps below 1");
            return fx =>
            {
                var p = fx.Person(fx.SlotOr(slot, SubjectKind.Person));
                if (p == null) return;
                int top = fx.World.Cast.HasRole(p.Role) ? Math.Max(0, fx.World.Cast.Role(p.Role).Ladder.Count - 1) : p.Step;
                int to = Math.Min(top, p.Step + steps);
                if (to == p.Step) return;
                p.Step = to;
                p.Career.Add(new CareerStepRecord { Date = fx.Today, Step = to, LinkedId = p.LinkedId });
            };
        }

        /// <summary>A new thread of the family (the archetype's by default) with this event's people and subjects.</summary>
        private static ConsequenceFn StartThread(DataArgs a, CompileScope s)
        {
            var fam = Family(a, s);
            return fx => EventThreads.Start(fx, fam);
        }

        /// <summary>The family's thread sharing a person or subject with this event (else its latest) takes a step; none = a new one.</summary>
        private static ConsequenceFn AdvanceThread(DataArgs a, CompileScope s)
        {
            var fam = Family(a, s);
            return fx => EventThreads.Advance(fx, fam, false);
        }

        /// <summary>As advanceThread, and the thread is completed (it stays in the history).</summary>
        private static ConsequenceFn CompleteThread(DataArgs a, CompileScope s)
        {
            var fam = Family(a, s);
            return fx => EventThreads.Advance(fx, fam, true);
        }

        // ---- the world ----

        public static readonly string[] ClosureKinds = { "temporary", "farewell", "permanent" };

        /// <summary>
        /// A venue closes (the venue slot's, else the first venue): temporary (minDays..maxDays, then it reopens; bookings in that
        /// stretch are cancelled with nobody at fault), farewell (a historic venue, for good after the offer's farewell night) or
        /// permanent (very rare). Never for good when the venue is iconic or the city's last open venue of its size.
        /// </summary>
        private static ConsequenceFn CloseVenue(DataArgs a, CompileScope s)
        {
            var slot = s.Slot(a, "venue", SubjectKind.Venue);
            if (slot == null && s.Archetype != null && !s.Slots.Values.Contains(SubjectKind.Venue)) throw a.Fail("needs a venue: the archetype picks none");
            var kind = (ClosureKind) Enum.Parse(typeof(ClosureKind), a.OneOf("kind", ClosureKinds) ?? throw a.Fail("needs kind (temporary, farewell, permanent)"), true);
            int min = a.Int("minDays", 0), max = a.Int("maxDays", 0);
            if (kind == ClosureKind.Temporary)
            {
                if (min < 1 || max < min) throw a.Fail("a temporary closure needs minDays and maxDays (1 or more, in order)");
            }
            else if (a.Has("minDays") || a.Has("maxDays")) throw a.Fail("only a temporary closure has minDays and maxDays");

            var reason = a.String("reason");
            return fx =>
            {
                var id = fx.SlotOr(slot, SubjectKind.Venue)?.Id;
                var venue = id == null ? null : fx.World.City.Venues.FirstOrDefault(v => v.Id == id);
                if (venue == null) return;
                if (kind == ClosureKind.Temporary)
                {
                    var rng = fx.Luck("closeVenue");
                    var reopens = fx.Today.AddDays(rng.Int(min, max + 1));
                    VenueClosures.Close(fx.State, venue.Id, fx.Today, reopens, kind, reason, fx.Event.Id);
                    return;
                }

                if (kind == ClosureKind.Farewell && !venue.Historic) return;
                var from = fx.Today;
                if (kind == ClosureKind.Farewell && fx.Offer?.GigDate != null && fx.Offer.GigDate.Value >= fx.Today) from = fx.Offer.GigDate.Value.AddDays(1);
                if (!VenueClosures.CanCloseForGood(fx.World, fx.State, venue)) return;
                VenueClosures.Close(fx.State, venue.Id, from, null, kind, reason, fx.Event.Id);
            };
        }

        /// <summary>A publication closes in this save: it's never picked again. Its reviews stay.</summary>
        private static ConsequenceFn ClosePublication(DataArgs a, CompileScope s)
        {
            var slot = s.Slot(a, "publication", SubjectKind.Publication);
            if (slot == null && s.Archetype != null && !s.Slots.Values.Contains(SubjectKind.Publication)) throw a.Fail("needs a publication: the archetype picks none");
            return fx =>
            {
                var id = fx.SlotOr(slot, SubjectKind.Publication)?.Id;
                if (id == null || fx.State.ClosedOutlets.Any(c => c.Kind == "publication" && c.Id == id)) return;
                fx.State.ClosedOutlets.Add(new ClosedOutlet { Kind = "publication", Id = id, On = fx.Today, EventId = fx.Event.Id });
            };
        }

        /// <summary>A made-up show, film series, game or station ends in this save. A real one never does (that would be a claim about it).</summary>
        private static ConsequenceFn EndShow(DataArgs a, CompileScope s)
        {
            var slot = s.Slot(a, "show", SubjectKind.Media);
            if (slot == null && s.Archetype != null && !s.Slots.Values.Contains(SubjectKind.Media)) throw a.Fail("needs a show: the archetype picks no media");
            return fx =>
            {
                var id = fx.SlotOr(slot, SubjectKind.Media)?.Id;
                var item = id == null ? null : fx.World.Events.Media.FirstOrDefault(m => m.Id == id);
                if (item == null || item.Real || fx.State.ClosedOutlets.Any(c => c.Kind == "show" && c.Id == id)) return;
                fx.State.ClosedOutlets.Add(new ClosedOutlet { Kind = "show", Id = id, On = fx.Today, EventId = fx.Event.Id });
            };
        }
    }

    /// <summary>
    /// Venue closures (specs/S4-events.md "Venue closures"): for a while with a reopening date, or for good after a farewell night
    /// or the very rare permanent closure. Iconic venues and a city's last open venue of a size never close for good. Bookings at a
    /// closed venue in that stretch are cancelled with nobody at fault (no cooldown, no cost, no buzz lost).
    /// </summary>
    public static class VenueClosures
    {
        public static bool ClosedForGood(CareerState s, string venueId) => s.VenueClosures.Any(c => c.VenueId == venueId && !c.ReopensOn.HasValue);

        public static bool ClosedOn(CareerState s, string venueId, GameDate d) => s.VenueClosures.Any(c => c.VenueId == venueId && c.ClosedOn(d));

        /// <summary>Not iconic, and another venue of its size (tier) in the city stays open for good.</summary>
        public static bool CanCloseForGood(World w, CareerState s, VenueDef venue)
        {
            if (venue == null || venue.Iconic || ClosedForGood(s, venue.Id)) return false;
            return w.City.Venues.Any(v => v.Id != venue.Id && v.Tier == venue.Tier && !ClosedForGood(s, v.Id));
        }

        internal static void Close(CareerState s, string venueId, GameDate from, GameDate? reopens, ClosureKind kind, string reason, int? eventId)
        {
            if (s.VenueClosures.Any(c => c.VenueId == venueId && c.ClosedOn(from))) return;
            s.VenueClosures.Add(new VenueClosure { VenueId = venueId, From = from, ReopensOn = reopens, Kind = kind, Reason = reason, EventId = eventId });
            foreach (var b in s.Bookings.Where(b => b.Status == BookingStatus.Booked && b.VenueId == venueId && b.Date >= from && (!reopens.HasValue || b.Date < reopens.Value)))
            {
                b.Status = BookingStatus.Cancelled;
                Money.Release(s, b.Id); // MONEY: nobody's fault, so it all comes back
            }
        }
    }
}
