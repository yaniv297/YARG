using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BandCareer.Sim
{
    /// <summary>
    /// An event's words: a variant's line with its {slot} placeholders filled from this career's facts (the song's title, the
    /// person's made-up name, the venue...). T66 adds variety, importance and the full digest rules on top.
    /// </summary>
    public static class EventText
    {
        private static readonly Regex Slot = new Regex(@"\{([A-Za-z][A-Za-z0-9]*)\}");

        /// <summary>A subject in words.</summary>
        public static string Name(World w, CareerState s, EventSubject x)
        {
            if (x == null || x.Id == null) return "";
            int.TryParse(x.Id, out var n);
            switch (x.Kind)
            {
                case "song": return SongTitle(w, s, x.Id);
                case "recording":
                    var rec = s.Recordings.FirstOrDefault(r => r.Id == n);
                    return rec == null ? x.Id : SongTitle(w, s, rec.SongKey);
                case "album": return s.Releases.FirstOrDefault(r => r.Id == n)?.Title ?? x.Id;
                case "venue": return w.City.Venues.FirstOrDefault(v => v.Id == x.Id)?.Name ?? x.Id;
                case "place": return w.City.Places?.FirstOrDefault(v => v.Id == x.Id)?.Name ?? x.Id;
                case "person":
                    if (x.Id.StartsWith(EventSelectors.NewPerson, StringComparison.Ordinal)) return "someone";
                    return s.Cast.FirstOrDefault(c => c.Id == n)?.Name ?? x.Id;
                case "artist": return w.RealArtist(x.Id)?.Name ?? (s.Roster.TryGetValue(x.Id, out var ra) ? ra.Name : x.Id);
                case "scene": return w.Scenes.FirstOrDefault(sc => sc.Id == x.Id)?.Name ?? x.Id;
                case "publication": return w.Publications?.FirstOrDefault(p => p.Id == x.Id)?.Name ?? x.Id;
                case "media": return w.Events.Media.FirstOrDefault(m => m.Id == x.Id)?.Name ?? x.Id;
                default: return x.Id;
            }
        }

        private static string SongTitle(World w, CareerState s, string key) =>
            (s.Repertoire.TryGetValue(key, out var e) ? e.Song?.Title : null) ?? w.Songs?.Song(key)?.Title ?? key;

        /// <summary>The line with every {slot} it names filled; an unknown placeholder is left as it is.</summary>
        public static string Fill(World w, CareerState s, string line, IReadOnlyDictionary<string, EventSubject> subjects) =>
            line == null ? null : Slot.Replace(line, m => subjects != null && subjects.TryGetValue(m.Groups[1].Value, out var x) ? Name(w, s, x) : m.Value);

        /// <summary>Posts the event's words as a message of this kind, linked to the event, its person, venue, recording and record.</summary>
        internal static Message Post(EventEffects fx, string kind)
        {
            var e = fx.Event;
            int? Id(EventSubject x) => x != null && int.TryParse(x.Id, out var v) ? v : (int?) null;
            var rec = Id(fx.First(SubjectKind.Recording)) ?? fx.Trigger?.RecordingId;
            var rel = Id(fx.First(SubjectKind.Album)) ?? fx.Trigger?.ReleaseId;
            var m = fx.Career.Post(fx.State, kind, fx.Archetype.Name, e.Line ?? "", recordingId: rec, releaseId: rel, id: fx.State.TakeEventId());
            m.EventId = e.Id;
            m.PersonId = e.Circumstances?.PersonId;
            m.VenueId = e.Circumstances?.VenueId ?? e.Circumstances?.PlaceId;
            return m;
        }

        /// <summary>Monday's "Around the scene": every digest item not sent yet, in one message, only when there is at least one.</summary>
        internal static Message Digest(Career c, CareerState s)
        {
            var items = s.EventLog.Where(e => e != null && e.Digest && !e.MessageId.HasValue && e.Date <= s.Today).ToList();
            if (items.Count == 0) return null;
            var m = c.Post(s, "digest", "Around the scene", string.Join(" ", items.Select(e => e.Line).Where(l => !string.IsNullOrEmpty(l))), id: s.TakeEventId());
            foreach (var e in items) e.MessageId = m.Id;
            return m;
        }
    }

    /// <summary>Offers: opened with a window from events.windows, a special gig's date and conflicts, booked when accepted (T64 adds the rest).</summary>
    public static class EventOffers
    {
        /// <summary>Open offers that count toward events.maxOpenOffers (release ideas are the player's own actions, not counted).</summary>
        public static int OpenCount(CareerState s) => s.Offers.Count(o => o != null && o.IsOpen && o.Kind != "releaseIdea");

        private static int WindowDays(EventEffects fx, string kind)
        {
            var w = fx.World.Tuning.Events.Windows.TryGetValue(kind, out var r) && r != null && r.Length == 2 ? r : new[] { 7, 14 };
            var rng = fx.Luck("window");
            return Math.Max(1, rng.Int(w[0], w[1] + 1));
        }

        private static Offer New(EventEffects fx, string kind)
        {
            var o = new Offer
            {
                Id = fx.State.TakeEventId(), EventId = fx.Event.Id, Archetype = fx.Archetype.Id, Kind = kind, Opens = fx.Today, Status = OfferStatus.Open,
                Circumstances = fx.Event.Circumstances?.Copy() ?? new EventCircumstances(),
            };
            fx.State.Offers.Add(o);
            if (!fx.Event.OfferId.HasValue) fx.Event.OfferId = o.Id;
            return o;
        }

        /// <summary>What would clash with a gig on this day, in plain words (a booked gig, studio days). Empty = free.</summary>
        public static List<string> Conflicts(Career c, CareerState s, GameDate day, string venueId)
        {
            var list = new List<string>();
            foreach (var b in s.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date == day))
                list.Add("a gig at " + (c.World.City.Venues.FirstOrDefault(v => v.Id == b.VenueId)?.Name ?? b.VenueId) + " that day");
            if (c.InStudio(s, day)) list.Add("studio days");
            if (venueId != null && VenueClosures.ClosedOn(s, venueId, day)) list.Add("the venue is closed then");
            return list;
        }

        /// <summary>An opportunity: its window, and for a special gig its date (a free day when there is one) and conflicts.</summary>
        internal static Offer Open(EventEffects fx, OfferSpec spec)
        {
            var o = New(fx, spec.Kind);
            var person = fx.Subject(spec.Person) ?? fx.Subject(spec.Headliner);
            var headliner = fx.Subject(spec.Headliner) ?? fx.Subject(spec.Person);
            if (person != null && person.Is(SubjectKind.Person) && int.TryParse(person.Id, out var pid)) o.PersonId = pid;
            else if (headliner != null && headliner.Is(SubjectKind.Person) && int.TryParse(headliner.Id, out var hid)) o.PersonId = hid;
            if (headliner != null && headliner.Is(SubjectKind.Artist)) o.ArtistKey = headliner.Id;
            else if (person != null && person.Is(SubjectKind.Artist)) o.ArtistKey = person.Id;
            int days = WindowDays(fx, spec.Kind);
            string venue = fx.Subject(spec.Venue)?.Id;
            string place = fx.Subject(spec.Place)?.Id;
            if (venue != null || place != null)
            {
                var w = fx.World.Tuning.Events.Windows.TryGetValue(spec.Kind, out var r) && r != null && r.Length == 2 ? r : new[] { days, days };
                var order = new List<int> { days };
                for (int d = days - 1; d >= Math.Max(1, w[0]); d--) order.Add(d);
                for (int d = days + 1; d <= w[1]; d++) order.Add(d);
                int pick = order.FirstOrDefault(d => Conflicts(fx.Career, fx.State, fx.Today.AddDays(d), venue ?? place).Count == 0);
                if (pick == 0) pick = days;
                o.GigDate = fx.Today.AddDays(pick);
                o.Closes = o.GigDate.Value.AddDays(-1);
                o.Conflicts = Conflicts(fx.Career, fx.State, o.GigDate.Value, venue ?? place);
                // A normal gig offer (the local scene's invitations) books an ordinary gig: no special spec.
                o.Special = spec.Normal ? null : new SpecialGig { Kind = spec.Kind, PlaceId = place, Brief = spec.Brief, OfferId = o.Id, Request = Request(fx, spec.Request) };
                o.Circumstances.VenueId = venue ?? o.Circumstances.VenueId;
                o.Circumstances.PlaceId = place ?? o.Circumstances.PlaceId;
            }
            else o.Closes = fx.Today.AddDays(days);

            if (spec.Idea != null)
                o.Idea = new ReleaseIdea { Kind = spec.Idea, RecordingId = fx.Recording(fx.First(SubjectKind.Recording) ?? fx.First(SubjectKind.Song))?.Id, ReleaseId = fx.Release(fx.First(SubjectKind.Album))?.Id };
            var m = EventText.Post(fx, "offer");
            if (!fx.Event.MessageId.HasValue) fx.Event.MessageId = m.Id;
            return o;
        }

        private static Booking BookNormal(EventEffects fx, Offer o)
        {
            var w = fx.World;
            var s = fx.State;
            var venue = o.Circumstances?.VenueId == null ? null : w.City.Venues.FirstOrDefault(v => v.Id == o.Circumstances.VenueId);
            if (venue == null) return null;
            var deal = Deals.Offered(w, s, venue);
            var b = new Booking { Id = s.TakeEventId(), VenueId = venue.Id, Date = o.GigDate.Value, BookedOn = fx.Today, Status = BookingStatus.Booked, Deal = deal, Turnout = w.Tuning.Events.OfferTurnout };
            s.Bookings.Add(b);
            int reserve = Math.Min(deal.Costs, Math.Max(0, Money.Available(s)));
            if (reserve > 0) Money.Reserve(s, LedgerKinds.GigCosts, reserve, booking: b.Id); // MONEY T127: the gig's costs, set aside
            o.BookingId = b.Id;
            return b;
        }

        private static SetlistRequest Request(EventEffects fx, RequestSpec r)
        {
            if (r == null) return null;
            var req = new SetlistRequest { Kind = r.Kind };
            var x = fx.Subject(r.Slot);
            switch (r.Kind)
            {
                case "song":
                    if (x != null && x.Is(SubjectKind.Song)) req.SongKeys.Add(x.Id);
                    else if (fx.Recording(x) != null) req.SongKeys.Add(fx.Recording(x).SongKey);
                    break;
                case "album":
                    var rel = fx.Release(x);
                    if (rel != null)
                    {
                        req.ReleaseId = rel.Id;
                        foreach (var t in rel.Tracks)
                        {
                            var rec = fx.State.Recordings.FirstOrDefault(rr => rr.Id == t);
                            if (rec != null) req.SongKeys.Add(rec.SongKey);
                        }
                    }

                    break;
                case "firstSetlist":
                    var first = fx.State.Gigs.OrderBy(g => g.Date.Day).ThenBy(g => g.Id).FirstOrDefault();
                    if (first != null) req.SongKeys.AddRange(first.SongKeys);
                    break;
            }

            return req;
        }

        /// <summary>A decision waits on an answer: an offer of kind "decision" with its window, and its message.</summary>
        internal static Offer OpenDecision(EventEffects fx)
        {
            var o = New(fx, "decision");
            o.Closes = fx.Today.AddDays(WindowDays(fx, "decision"));
            o.PersonId = fx.Event.Circumstances?.PersonId;
            o.ArtistKey = fx.Event.Circumstances?.ArtistKey;
            var m = EventText.Post(fx, "offer");
            if (!fx.Event.MessageId.HasValue) fx.Event.MessageId = m.Id;
            return o;
        }

        /// <summary>An S2/S3 action opened for the player (they still do it through the normal commands).</summary>
        internal static Offer OpenIdea(EventEffects fx, string idea, Recording rec, Release rel)
        {
            var o = New(fx, "releaseIdea");
            o.Closes = fx.Today.AddDays(WindowDays(fx, "releaseIdea"));
            o.Idea = new ReleaseIdea { Kind = idea, RecordingId = rec?.Id, ReleaseId = rel?.Id };
            return o;
        }

        /// <summary>
        /// The accepted offer's gig, booked on its date: a booking with a Special spec, or for a normal gig offer (no Special) an
        /// ordinary booking at the venue. The host carries the night's costs: promoter-backed (the promoter's share of the door, never
        /// a loss) where the venue isn't a flat-fee pub, the pub's flat fee where it is. Billing, set length and crowd are the usual ones.
        /// </summary>
        internal static Booking Book(EventEffects fx)
        {
            var o = fx.Offer;
            if (o?.GigDate == null || o.BookingId.HasValue) return null;
            if (o.Special == null) return BookNormal(fx, o);
            string where = o.Circumstances?.VenueId ?? o.Special?.PlaceId;
            if (where == null) return null;
            var b = new Booking { Id = fx.State.TakeEventId(), VenueId = where, Date = o.GigDate.Value, BookedOn = fx.Today, Status = BookingStatus.Booked, Special = o.Special?.Copy() };
            fx.State.Bookings.Add(b);
            o.BookingId = b.Id;
            return b;
        }
    }

    /// <summary>T64-lite: what happens to an accepted offer's booking when the band cancels it.</summary>
    public static class EventLetDowns
    {
        /// <summary>
        /// The band cancelled a gig it got from an offer: the offer is cancelled (with the days of notice), and the person who offered
        /// it remembers a let-down and cools a little (more on short notice). Declining an offer never does this. No offer, no change.
        /// </summary>
        internal static void BookingCancelled(CareerState s, int bookingId)
        {
            var o = s.Offers.FirstOrDefault(x => x != null && x.BookingId == bookingId && x.Status == OfferStatus.Accepted);
            if (o == null) return;
            o.Status = OfferStatus.Cancelled;
            o.NoticeDays = o.GigDate.HasValue ? Math.Max(0, o.GigDate.Value.Day - s.Today.Day) : 0;
            var p = o.PersonId.HasValue ? s.Cast.FirstOrDefault(c => c != null && c.Id == o.PersonId.Value) : null;
            if (p == null) return;
            p.LetDowns++;
            p.Warmth = Math.Max(-1, p.Warmth - (o.NoticeDays < 7 ? 0.3 : 0.15));
        }
    }

    /// <summary>
    /// The save's recurring people, created from the event's luck when an event first needs someone of a role (T59 adds the cast
    /// size, careers over the years and let-downs). Made-up names from cast.json.
    /// </summary>
    public static class EventCast
    {
        internal static CastMember Create(EventEffects fx, string roleId)
        {
            var w = fx.World;
            var s = fx.State;
            var rng = fx.Luck("cast:" + roleId);
            var role = w.Cast.HasRole(roleId) ? w.Cast.Role(roleId) : new CastRoleDef { Id = roleId, Name = roleId };
            var p = new CastMember { Id = s.TakeEventId(), Role = roleId, MetOn = fx.Today, StepDay = rng.Int(0, 365) };
            p.Name = MakeName(w.Cast.Names, role, s, ref rng) ?? role.Name + " " + p.Id;
            double Trait(string t)
            {
                var r = role.Personality.TryGetValue(t, out var x) && x != null && x.Length == 2 ? x : new[] { 0.0, 1.0 };
                return rng.Range(r[0], r[1]);
            }

            p.Personality = new Personality { Curiosity = Trait("curiosity"), Risk = Trait("risk"), Influence = Trait("influence"), Loyalty = Trait("loyalty"), WorkingStyle = Trait("workingStyle") };
            p.LinkedKind = role.Linked;
            switch (role.Linked)
            {
                case "publication": p.LinkedId = fx.First(SubjectKind.Publication)?.Id ?? fx.Trigger?.PublicationId; break;
                case "venue": p.LinkedId = fx.First(SubjectKind.Venue)?.Id; break;
                case "place": p.LinkedId = fx.First(SubjectKind.Place)?.Id; break;
            }

            p.Scene = fx.Trigger?.SceneId ?? fx.First(SubjectKind.Scene)?.Id;
            if (role.Band) p.Size = 1;
            p.Events.Add(fx.Event.Id);
            s.Cast.Add(p);
            return p;
        }

        /// <summary>
        /// The city's local scene (cast.json "locals") joins the save's cast the first time the engine runs there: the same named
        /// bands, promoters, presenter and blogger in every save of that city, so the early game keeps meeting the same faces. Their
        /// personality is from the data (the middle of the role's range where it gives none); only their yearly career day is seeded.
        /// </summary>
        public static void EnsureLocals(World w, CareerState s)
        {
            var city = w?.City?.Id;
            if (city == null || w.Cast == null || w.Cast.Locals.Count == 0) return;
            foreach (var l in w.Cast.LocalsIn(city))
            {
                if (s.Cast.Any(c => c != null && c.Key == l.Key)) continue;
                var role = w.Cast.HasRole(l.Role) ? w.Cast.Role(l.Role) : null;
                double Trait(string t)
                {
                    if (l.Personality.TryGetValue(t, out var v)) return v;
                    return role != null && role.Personality.TryGetValue(t, out var r) && r != null && r.Length == 2 ? (r[0] + r[1]) / 2 : 0.5;
                }

                var rng = Rng.For(s.Seed, "event", "local", l.Key);
                s.Cast.Add(new CastMember
                {
                    Id = s.TakeEventId(), Key = l.Key, Role = l.Role, Name = l.Name, Scene = l.Scene, Size = l.Size, Step = l.Step, MetOn = s.Today,
                    StepDay = rng.Int(0, 365), LinkedKind = l.Venue != null ? "venue" : role?.Linked, LinkedId = l.Venue,
                    Personality = new Personality
                    {
                        Curiosity = Trait("curiosity"), Risk = Trait("risk"), Influence = Trait("influence"), Loyalty = Trait("loyalty"), WorkingStyle = Trait("workingStyle"),
                    },
                });
            }
        }

        private static string MakeName(CastNames n, CastRoleDef role, CareerState s, ref Rng rng)
        {
            for (int i = 0; i < 8; i++)
            {
                string name;
                if (role.Band)
                {
                    if (n.BandWords.Count == 0 || n.BandNouns.Count == 0) return null;
                    name = "The " + n.BandWords[rng.Int(0, n.BandWords.Count)] + " " + n.BandNouns[rng.Int(0, n.BandNouns.Count)];
                }
                else
                {
                    if (n.First.Count == 0 || n.Last.Count == 0) return null;
                    name = n.First[rng.Int(0, n.First.Count)] + " " + n.Last[rng.Int(0, n.Last.Count)];
                }

                if (s.Cast.All(c => c.Name != name)) return name;
            }

            return null;
        }

        /// <summary>Every "new:role" subject becomes a new person of that role before the consequences run.</summary>
        internal static void ResolveNew(EventEffects fx)
        {
            foreach (var slot in fx.Event.Subjects.Keys.ToList())
            {
                var x = fx.Event.Subjects[slot];
                if (!x.Is(SubjectKind.Person) || !x.Id.StartsWith(EventSelectors.NewPerson, StringComparison.Ordinal)) continue;
                var p = Create(fx, x.Id.Substring(EventSelectors.NewPerson.Length));
                fx.Event.Subjects[slot] = new EventSubject(SubjectKind.Person, p.Id.ToString());
            }
        }
    }

    /// <summary>Threads: the events of one story (T60 adds dormancy, waking and the families' steps).</summary>
    public static class EventThreads
    {
        private static List<int> People(EventEffects fx) =>
            fx.Event.Subjects.Values.Select(fx.Person).Where(p => p != null).Select(p => p.Id).Distinct().ToList();

        internal static EventThread Start(EventEffects fx, string family)
        {
            var t = new EventThread
            {
                Id = fx.State.TakeEventId(), Family = family, People = People(fx), State = ThreadState.Active, StartedOn = fx.Today, LastActivity = fx.Today,
                Subjects = fx.Event.Subjects.Values.Where(x => !x.Is(SubjectKind.Person)).Select(x => x.Copy()).ToList(),
                Steps = { fx.Archetype.Id }, Events = { fx.Event.Id },
            };
            fx.State.Threads.Add(t);
            fx.Event.ThreadId = t.Id;
            return t;
        }

        internal static EventThread Advance(EventEffects fx, string family, bool complete)
        {
            var people = People(fx);
            var keys = new HashSet<string>(fx.Event.Subjects.Values.Select(x => x.Key));
            var open = fx.State.Threads.Where(t => t.Family == family && t.State != ThreadState.Completed).OrderByDescending(t => t.LastActivity.Day).ThenByDescending(t => t.Id).ToList();
            var thread = open.FirstOrDefault(t => t.People.Any(people.Contains) || t.Subjects.Any(x => keys.Contains(x.Key))) ?? open.FirstOrDefault();
            if (thread == null) thread = Start(fx, family);
            else
            {
                if (!thread.Events.Contains(fx.Event.Id))
                {
                    thread.Steps.Add(fx.Archetype.Id);
                    thread.Events.Add(fx.Event.Id);
                }

                foreach (var p in people)
                    if (!thread.People.Contains(p)) thread.People.Add(p);
                thread.LastActivity = fx.Today;
                thread.State = ThreadState.Active;
                fx.Event.ThreadId = thread.Id;
            }

            if (complete) thread.State = ThreadState.Completed;
            return thread;
        }
    }
}
