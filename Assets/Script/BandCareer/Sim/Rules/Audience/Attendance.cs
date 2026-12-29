using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Who wants to come to a gig and who gets in (S1 §4.4).</summary>
    public static class Attendance
    {
        public static Crowd Compute(World world, CareerState state, VenueDef venue, GameDate date, bool forecast)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (venue == null) throw new ArgumentNullException(nameof(venue));

            var t = world.Tuning;
            var a = t.Attendance;
            // Away (the road, first step): a few keen fans travel, fans who live there come, people who know the records are
            // curious, and the venue's regulars as anywhere. Friends and family, the London talk and London's fatigue stay home.
            bool away = world.IsAway(venue);
            var city = world.CityOf(venue);
            var bd = new Breakdown("Attendance", 0, (forecast ? "forecast" : "actual") + " at " + venue.Id + " on day " + date.Day);

            // ---- the band's history as of the gig date ----
            GameDate? lastGig = state.LastGigDate;
            GameDate? lastHere = state.Venues.TryGetValue(venue.Id, out var rel) ? rel.LastPlayed : null;
            int friendsGigs = state.FriendsGigs;
            double buzz = state.Buzz;
            if (forecast)
            {
                foreach (var b in state.Bookings)
                {
                    if (b.Status != BookingStatus.Booked || !(b.Date < date)) continue;
                    if (!lastGig.HasValue || b.Date > lastGig.Value) lastGig = b.Date;
                    if (b.VenueId == venue.Id && (!lastHere.HasValue || b.Date > lastHere.Value)) lastHere = b.Date;
                    friendsGigs++;
                }

                buzz = DecayedBuzz(t, state.Buzz, state.Today, date);
            }

            // MONEY T145: what the band spent on promoting this show
            var show = state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.VenueId == venue.Id && b.Date == date && b.PromoSpend > 0);
            double promoFans = show == null ? 0 : ShowPromo.FansLift(t.Money, show.PromoSpend);
            var promoted = show == null ? new Dictionary<string, double>() : ShowPromo.Newcomers(world, state, show.PromoSpend, ShowPromo.Recent(world, state, show));

            // ---- friends and family ----
            var demand = new List<CrowdSegment>();
            var friendsPart = bd.Add("Friends and family", 0);
            double fade = Math.Pow(t.Start.FriendsFade, Math.Max(0, friendsGigs - t.Start.FriendsFadeAfterGigs));
            if (venue.Capacity >= t.Start.FriendsBigRoom) fade = Math.Max(fade, t.Start.FriendsBigRoomFloor); // a big night: they come
            double friends = away ? 0 : t.Start.Friends * t.Start.PFriends * fade;
            friendsPart.Add("friends", t.Start.Friends);
            friendsPart.Add("pFriends", t.Start.PFriends);
            friendsPart.Add("fade", fade, friendsGigs + " gigs with friends");
            friendsPart.Value = friends;
            var raw = new List<double>();
            demand.Add(new CrowdSegment { SceneId = null, Group = CrowdGroup.Friends });
            raw.Add(friends);

            // ---- fans, by scene ----
            double casFatigue = 1, devFatigue = 1, estFatigue = 1;
            int? daysSinceGig = lastGig.HasValue ? date.DaysSince(lastGig.Value) : (int?) null;
            double load = GigLoad(world, state, date, forecast, out bool launch, out double headline); // T138: how much London has seen of them lately
            if (load > 0 && !away)
            {
                double big = a.FanFatigue.BigShows * headline; // RoadSim 12-21: big shows tire every fan alike
                casFatigue = 1 / (1 + a.FanFatigue.Casual * load + big);
                estFatigue = 1 / (1 + a.FanFatigue.Established * load + big);
                devFatigue = 1 / (1 + a.FanFatigue.Devoted * load + big);
            }

            var fanPart = bd.Add("Fans", 0, daysSinceGig.HasValue ? daysSinceGig.Value + " days since last gig" : "no gig yet");
            fanPart.Add("gigs lately", load, launch ? "recent ones count most; halved: a new record is just out" : "recent ones count most");
            if (headline > 0) fanPart.Add("big shows lately", headline, "part of the above: share of the fans each one reached");
            fanPart.Add("fan fatigue devoted", devFatigue);
            fanPart.Add("fan fatigue established", estFatigue);
            fanPart.Add("fan fatigue casual", casFatigue);
            double fansTotal = 0;
            foreach (var scene in world.Scenes)
            {
                if (!state.Fans.TryGetValue(scene.Id, out var fans) || fans.Total <= 0) continue;
                double aff = venue.Affinity(scene.Id);
                double pDev = Math.Min(1, a.PDevoted * scene.LiveCommitment), pCas = Math.Min(1, a.PCasual * scene.LiveCommitment);
                double livesAway = Career.AwayFans(state, scene.Id);
                if (away)
                {
                    double there = Career.FansIn(state, city.Id, scene.Id);
                    double travel = (fans.Devoted * TravelDevoted + fans.Established * TravelEstablished + Math.Max(0, fans.Casual - livesAway) * TravelCasual)
                                    * scene.LiveCommitment * (a.DevFloor + (1 - a.DevFloor) * aff) * TravelShare(world, world.Where(venue));
                    double locals = there * pCas * (a.CasFloor + (1 - a.CasFloor) * aff);
                    fansTotal += travel + locals;
                    var ap = fanPart.Add(scene.Id, travel + locals, "away: " + city.Name);
                    ap.Add("travel from home", travel);
                    ap.Add("fans who live here", locals);
                    demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Devoted });
                    raw.Add(travel);
                    demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Casual });
                    raw.Add(locals);
                    continue;
                }

                double dormantShare = world.Tuning.Fans.DormantAttendance; // FANS T89: dormant fans come rarely
                double tour = 1 + Announcements.TourDemand(world, state); // FANS T92: an announced comeback tour
                double dev = (fans.Devoted + fans.DevotedDormant * dormantShare) * pDev * (a.DevFloor + (1 - a.DevFloor) * aff) * devFatigue;
                double cas = (Math.Max(0, fans.Casual - livesAway) + fans.CasualDormant * dormantShare) * pCas * (a.CasFloor + (1 - a.CasFloor) * aff) * casFatigue;
                // T137: newly won fans come far more readily than long-time casual ones, and don't tire of it yet.
                double keen = WordOfMouth.Keen(world, state, scene.Id, date);
                if (keen > 0)
                {
                    double pKeen = Math.Min(1, world.Tuning.Talk.PKeen * scene.LiveCommitment) / (1 + a.FanFatigue.Casual * headline);
                    cas += keen * Math.Max(0, pKeen - pCas * casFatigue) * (a.CasFloor + (1 - a.CasFloor) * aff);
                }
                // PACKED T97: people turned away lately are keener to come (they're fans who wanted in; nobody is invented).
                if (state.TurnedAway != null && state.TurnedAway.TryGetValue(scene.Id, out var turned)) cas += turned * world.Tuning.Atmosphere.TurnedAwayReturn;
                double pEst = Math.Min(1, a.PEstablished * scene.LiveCommitment);
                double est = (fans.Established + fans.EstablishedDormant * dormantShare) * pEst * (a.DevFloor + (1 - a.DevFloor) * aff) * estFatigue;
                dev *= tour;
                est *= tour;
                cas *= tour * (1 + promoFans);
                fansTotal += dev + est + cas;
                var p = fanPart.Add(scene.Id, dev + est + cas, "affinity " + aff.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
                if (scene.LiveCommitment != 1) p.Add("live commitment", scene.LiveCommitment);
                p.Add("devoted", dev);
                if (est > 0) p.Add("established", est);
                p.Add("casual", cas);
                demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Devoted });
                raw.Add(dev);
                demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Established });
                raw.Add(est);
                demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Casual });
                raw.Add(cas);
            }

            fanPart.Value = fansTotal;

            // ---- curious locals ----
            double venueFatigue = 1;
            int? daysSinceHere = lastHere.HasValue ? date.DaysSince(lastHere.Value) : (int?) null;
            if (daysSinceHere.HasValue)
            {
                if (daysSinceHere.Value < 14) venueFatigue = a.VenueFatigue.Under14;
                else if (daysSinceHere.Value < 30) venueFatigue = a.VenueFatigue.Under30;
            }

            int regulars = (int) Math.Round(world.Regulars(venue) * Career.SharedBillCrowd(world, state, venue.Id, date));
            bool damaged = state.LiveRepDamagedUntil.HasValue && date < state.LiveRepDamagedUntil.Value;
            double repFactor = damaged ? t.Resolution.RepLocalFactor : 1;
            // Away, a city that knows the band as a live act sends more curious locals.
            double standing = away ? Career.LiveStanding(state, city?.Id) : 0;
            repFactor *= 1 + Career.LiveStandingBonus * standing;
            var localPart = bd.Add("Locals", 0, regulars + " regulars");
            localPart.Add("buzz", buzz);
            if (standing > 0) localPart.Add("live standing", 1 + Career.LiveStandingBonus * standing, "how well the city knows the band live");
            if (damaged) localPart.Add("live reputation", repFactor, "damaged until " + state.LiveRepDamagedUntil.Value);
            localPart.Add("venue fatigue", venueFatigue, daysSinceHere.HasValue ? daysSinceHere.Value + " days since last here" : "never played here");
            double localTotal = 0;
            foreach (var kv in venue.Scenes.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                var scene = world.Scenes.FirstOrDefault(s => s.Id == kv.Key);
                if (scene == null) continue;
                double idFit = IdentityFit(world, state, scene);
                double n = regulars * venue.Share(kv.Key) * (a.LocalBase + (away ? buzz * AwayBuzz : buzz) * a.LocalBuzz + idFit * a.LocalFit) * venueFatigue * repFactor;
                var p = localPart.Add(kv.Key, n, "identity fit " + idFit.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
                localTotal += n;
                demand.Add(new CrowdSegment { SceneId = kv.Key, Group = CrowdGroup.Local });
                raw.Add(n);
            }

            localPart.Value = localTotal;

            // ---- word of mouth (T136): friends of fans and curious newcomers. They follow the band, not the venue. ----
            var talkPart = bd.Add("Word of mouth", 0);
            // The other band on the bill brings their own people: new faces, of their scene.
            var shared = state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.VenueId == venue.Id && b.Date == date && b.Guest != null);
            var guest = Career.GuestSetOf(world, state, shared);
            if (away)
            {
                // People there who have heard the records: their share of the scene's listeners, by the city's size.
                foreach (var scene in world.Scenes)
                {
                    // T170: one person who knows five of the band's songs is one person: the best-known recording, plus a little
                    // for the rest (they were summed, which made a band's records fill rooms abroad far too easily).
                    var known = state.Recordings.Select(r => r.Scenes.TryGetValue(scene.Id, out var x) ? x.PublicAware + x.FansHeard : 0).ToList();
                    double aware = known.Count == 0 ? 0 : known.Max() + DemandUncertainty.OtherRecords * (known.Sum() - known.Max());
                    double size = Math.Max(1, Listening.WorldSize(t.Release, scene.Id));
                    double cityShare = (city.SceneAudience.TryGetValue(scene.Id, out var aud) ? aud : 0) / size;
                    double n = aware * cityShare * RecordsCome * (a.CasFloor + (1 - a.CasFloor) * venue.Affinity(scene.Id));
                    if (n <= 0) continue;
                    talkPart.Add(scene.Id, n, "know the records");
                    talkPart.Value += n;
                    demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Curious });
                    raw.Add(n);
                }
            }

            foreach (var scene in away ? Enumerable.Empty<SceneDef>() : world.Scenes)
            {
                double theirs = guest != null && guest.Scene == scene.Id ? guest.Fans : 0;
                double come = WordOfMouth.ComeShare(world, venue, scene.Id);
                double brought = come * WordOfMouth.Expected(world, state, state.TalkFriends, scene.Id, date, forecast);
                double curious = come * repFactor * WordOfMouth.Expected(world, state, state.TalkCurious, scene.Id, date, forecast);
                promoted.TryGetValue(scene.Id, out var heard);
                heard *= repFactor * (a.CasFloor + (1 - a.CasFloor) * venue.Affinity(scene.Id));
                curious += heard + theirs;
                if (brought + curious <= 0) continue;
                var p = talkPart.Add(scene.Id, brought + curious);
                p.Add("friends of fans", brought);
                p.Add("curious newcomers", curious - heard - theirs);
                if (theirs > 0) p.Add("there for " + guest.Name, theirs);
                if (heard > 0) p.Add("show promotion", heard, show.PromoSpend + " pounds");
                talkPart.Value += brought + curious;
                demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Brought });
                raw.Add(brought);
                demand.Add(new CrowdSegment { SceneId = scene.Id, Group = CrowdGroup.Curious });
                raw.Add(curious);
            }

            // ---- the road: opening for a bigger act, its crowd fills the place. New to the band, all of them. ----
            var supporting = state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.VenueId == venue.Id && b.Date == date && b.Supporting != null);
            if (supporting != null)
            {
                var act = world.RealArtist(supporting.Supporting);
                string sceneId = act?.Scene != null && world.Scenes.Any(x => x.Id == act.Scene) ? act.Scene : world.Scenes[0].Id;
                double theirs = Math.Max(0, venue.Capacity * Career.HeadlinerFill - raw.Sum());
                bd.Add("there for " + (act?.Name ?? "the main act"), theirs);
                demand.Add(new CrowdSegment { SceneId = sceneId, Group = CrowdGroup.Curious });
                raw.Add(theirs);
            }

            // ---- a festival stage: festival-goers wander over, early in the day a thin crowd, mostly new to the band ----
            var festival = venue.FestivalId == null ? null : world.Festival(venue.FestivalId);
            if (festival != null)
            {
                // Top of the main stage's bill: the field is full for the headliner.
                bool top = state.Bookings.Any(b => b.Status != BookingStatus.Cancelled && b.VenueId == venue.Id && b.Date == date && b.Headline);
                double people = venue.Capacity * (top ? Career.HeadlineFill : Career.SlotFill(venue.StageKind));
                double mix = Math.Max(1e-9, festival.SceneMix.Values.Sum());
                bd.Add("festival-goers", people, festival.Name);
                foreach (var kv in festival.SceneMix.Where(kv => world.Scenes.Any(x => x.Id == kv.Key)).OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    demand.Add(new CrowdSegment { SceneId = kv.Key, Group = CrowdGroup.Curious });
                    raw.Add(people * kv.Value / mix);
                }
            }

            // ---- noise ----
            double noise = 1;
            if (!forecast) noise = 1 + Rng.For(state.Seed, "attendance", venue.Id, date.Day).Signed(a.AttendanceNoise);
            bd.Add("noise factor", noise, forecast ? "forecast: none" : "seeded");
            // S4: an event's factor on this gig's turnout (bad weather, a strike). A surprise: never in the forecast.
            var turnout = forecast ? null : state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.VenueId == venue.Id && b.Date == date && b.Turnout.HasValue);
            if (turnout != null)
            {
                double factor = turnout.Turnout.Value / (guest == null ? 1 : Career.OldGuestTurnout(turnout));
                noise *= factor;
                bd.Add("event turnout", factor);
            }

            // ---- T170: the uncertain part away from home ----
            // People who only know the records may come in far greater or smaller numbers than anyone could tell: partly the
            // same across the tour (demand in that country was misjudged), partly this city's own. Fans who live there, fans who
            // travel and a city's live standing are steady demand.
            double sShared = 0, sCity = 0, wide = 1;
            if (away)
            {
                double settle = 1 - DemandUncertainty.StandingSettles * Career.LiveStanding(state, city?.Id);
                sShared = (world.Abroad(city) ? DemandUncertainty.SharedAbroad : DemandUncertainty.SharedHome) * settle;
                sCity = DemandUncertainty.City * settle;
                if (!forecast)
                {
                    var mine = state.Bookings.FirstOrDefault(b => b.VenueId == venue.Id && b.Date == date);
                    object tourKey = mine?.TourId != null ? (object) mine.TourId.Value : date.Day / 45;
                    double zs = DemandUncertainty.Normal(Rng.For(state.Seed, "demand-shared", tourKey, world.LandOf(city))), zc = DemandUncertainty.Normal(Rng.For(state.Seed, "demand-city", venue.Id, date.Day));
                    wide = Math.Exp(sShared * zs + sCity * zc - (sShared * sShared + sCity * sCity) / 2);
                    bd.Add("uncertain demand", wide, "people who only know the records: shared across the tour and this city's own");
                }
            }

            // ---- whole people ----
            for (int i = 0; i < demand.Count; i++)
            {
                double f = demand[i].Group == CrowdGroup.Curious ? wide : 1;
                demand[i].Count = (int) Math.Round(raw[i] * noise * f, MidpointRounding.AwayFromZero);
            }

            var crowd = new Crowd { VenueId = venue.Id, Capacity = venue.Capacity, Breakdown = bd };
            crowd.Demand = demand.Sum(s => s.Count);

            // ---- admission, in priority order ----
            int room = venue.Capacity;
            var groups = new[]
            {
                demand.Where(s => s.Group == CrowdGroup.Friends || s.Group == CrowdGroup.Devoted || s.Group == CrowdGroup.Established).ToList(),
                demand.Where(s => s.Group == CrowdGroup.Casual || s.Group == CrowdGroup.Brought).ToList(),
                demand.Where(s => s.Group == CrowdGroup.Local || s.Group == CrowdGroup.Curious).ToList(),
            };
            var names = new[] { "friends + devoted", "casual + their friends", "locals + curious" };
            // 12-29: when more want in than fit, tickets go by keenness, not strictly in turn: fans buy first and fastest, but
            // the friends they bring and some locals still get in (a strict queue left a sold-out room with nobody new to win).
            var wants = groups.Select(x => x.Sum(s => s.Count)).ToArray();
            var admits = Admit(wants, Keenness, room);
            for (int g = 0; g < groups.Length; g++)
            {
                if (admits[g] < wants[g]) ScaleDown(groups[g], admits[g]);
                room -= admits[g];
                bd.Add("admitted " + names[g], admits[g], "of " + wants[g] + " wanting in");
            }

            crowd.Segments = demand.Where(s => s.Count > 0).ToList();
            crowd.Low = crowd.High = crowd.Attendance;
            if (forecast && away)
            {
                double sd = Math.Sqrt(sShared * sShared + sCity * sCity), curious = demand.Where(x => x.Group == CrowdGroup.Curious).Sum(x => x.Count);
                double steady = crowd.Demand - curious;
                crowd.Low = (int) Math.Min(venue.Capacity, Math.Round(steady + curious * Math.Exp(-1.2816 * sd - sd * sd / 2)));
                crowd.High = (int) Math.Min(venue.Capacity, Math.Round(steady + curious * Math.Exp(1.2816 * sd - sd * sd / 2)));
                bd.Add("likely range", crowd.High - crowd.Low, crowd.Low + " to " + crowd.High);
            }

            bd.Add("demand", crowd.Demand);
            bd.Add("capacity", crowd.Capacity);
            bd.Add("attendance", crowd.Attendance);
            bd.Add("turned away", crowd.TurnedAway);
            bd.Value = crowd.Attendance;
            return crowd;
        }

        /// <summary>
        /// T138: the band's gigs in the last fatigue window before <paramref name="date"/>, recent ones weighing most, plus T144:
        /// the big shows (<paramref name="headline"/>, included). Halved around a release.
        /// </summary>
        /// <summary>The road: shares of home fans who travel to an away gig, the buzz that reaches another city, and the share of people there who know the records who come.</summary>
        /// <summary>Of the fans who'd travel to an away gig, the share who go abroad: a third, fewer again a long way off.</summary>
        public static double TravelShare(World world, CityDef city) => !world.Abroad(city) ? 1 : world.AirLand(city) ? AirTravelShare : world.RoadKm(city) > 1200 ? 0.15 : 0.3;

        /// <summary>Of the fans at home, the share that would fly to see the band in America, Israel or Iceland.</summary>
        public const double AirTravelShare = 0.03;

        private const double TravelDevoted = 0.04, TravelEstablished = 0.015, TravelCasual = 0.003, AwayBuzz = 0.5, RecordsCome = 0.05;

        private static double GigLoad(World world, CareerState state, GameDate date, bool forecast, out bool launch, out double headline)
        {
            var t = world.Tuning.Attendance.FanFatigue;
            // Only gigs at home tire the fans at home.
            var days = new HashSet<int>(state.Gigs.Where(g => !world.IsAway(world.City.Find(g.VenueId))).Select(g => g.Date.Day));
            if (state.LastGigDate.HasValue) days.Add(state.LastGigDate.Value.Day);
            if (forecast) days.UnionWith(state.Bookings.Where(b => b.Status == BookingStatus.Booked && !world.IsAway(world.City.Find(b.VenueId))).Select(b => b.Date.Day));
            double load = days.Where(d => d < date.Day && d > date.Day - t.WindowDays).Sum(d => 1 - (date.Day - d) / t.WindowDays);

            double fans = Math.Max(1, state.Fans.Values.Sum(f => f.Casual + f.Established + f.Devoted));
            double Show(string venueId, int day, int crowd)
            {
                if (day >= date.Day || day <= date.Day - t.HeadlineDays) return 0;
                var venue = world.City.Find(venueId);
                return venue == null ? 0 : t.Headline[venue.Tier - 1] * Math.Min(1, crowd / fans) * (1 - (date.Day - day) / t.HeadlineDays);
            }

            headline = state.Gigs.Sum(g => Show(g.VenueId, g.Date.Day, g.Attendance));
            if (forecast) headline += state.Bookings.Where(b => b.Status == BookingStatus.Booked).Sum(b => Show(b.VenueId, b.Date.Day, world.City.Find(b.VenueId)?.Capacity ?? 0));

            launch = state.Recordings.Any(r => r.ReleasedOn.HasValue && r.ReleasedOn.Value.Day <= date.Day && r.ReleasedOn.Value.Day > date.Day - t.LaunchDays);
            // RoadSim 12-21: a single doesn't make a big show an event again; an EP or album does.
            bool record = !t.BigShowsLaunchNeedsRecord || state.Releases.Any(r => r.Kind != ReleaseKind.Single && r.Date.Day <= date.Day && r.Date.Day > date.Day - t.LaunchDays);
            if (launch && record) headline *= t.LaunchLoad;
            return (launch ? load * t.LaunchLoad : load) + headline;
        }

        /// <summary>T170 tuning: how uncertain demand is away from home.</summary>
        public static class DemandUncertainty
        {
            /// <summary>Spread (log scale) shared by a tour's nights in one land, abroad and in the band's own country.</summary>
            public const double SharedAbroad = 0.45, SharedHome = 0.25;
            /// <summary>Each city's own spread.</summary>
            public const double City = 0.25;
            /// <summary>A proven live act there (standing 1) has this much less of both.</summary>
            public const double StandingSettles = 0.6;
            /// <summary>Records other than the best known add this share of their listeners (the same people, mostly).</summary>
            public const double OtherRecords = 0.25;

            public static double Normal(Rng rng)
            {
                double u1 = Math.Max(1e-12, rng.NextDouble()), u2 = rng.NextDouble();
                return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
            }
        }

        /// <summary>Buzz after the weekly fades between <paramref name="from"/> (exclusive) and <paramref name="to"/> (inclusive).</summary>
        public static double DecayedBuzz(Tuning t, double buzz, GameDate from, GameDate to)
        {
            int mondays = 0;
            for (int d = from.Day + 1; d <= to.Day; d++)
            {
                if (new GameDate(d).IsMonday) mondays++;
            }

            return buzz * Math.Pow(t.Calendar.BuzzWeeklyDecay, mondays);
        }

        /// <summary>Average of max(0, Fit) over the last 3 gigs' songs, or the repertoire before any gig.</summary>
        public static double IdentityFit(World world, CareerState state, SceneDef scene)
        {
            var keys = new List<string>();
            foreach (var gig in state.Gigs.Skip(Math.Max(0, state.Gigs.Count - 3))) keys.AddRange(gig.SongKeys);
            if (keys.Count == 0) keys.AddRange(state.Repertoire.Keys);
            if (keys.Count == 0) return 0;

            double sum = 0;
            foreach (var key in keys)
            {
                var profile = state.Repertoire.TryGetValue(key, out var entry)
                    ? world.Songs.Profile(entry.Song)
                    : world.Songs.Profile(key);
                sum += Math.Max(0, Fit.Of(profile, scene));
            }

            return sum / keys.Count;
        }

        /// <summary>Scales the counts evenly down to exactly <paramref name="target"/> people (largest remainder).</summary>
        /// <summary>12-29: how much faster each group gets tickets to a show that sells out (fans, then casual fans and their friends, then locals).</summary>
        public static readonly double[] Keenness = { 10, 2, 1 };

        /// <summary>
        /// 12-29: shares out <paramref name="room"/> places between groups wanting <paramref name="want"/> each, in proportion
        /// to want x keenness, no group getting more than it wants (what one can't use goes to the others). Everyone gets in
        /// when they fit.
        /// </summary>
        public static int[] Admit(int[] want, double[] keen, int room)
        {
            int n = want.Length;
            var got = new int[n];
            if (want.Sum() <= room) { Array.Copy(want, got, n); return got; }
            var open = Enumerable.Range(0, n).Where(i => want[i] > 0).ToList();
            double left = Math.Max(0, room);
            var share = new double[n];
            while (open.Count > 0)
            {
                double weight = open.Sum(i => want[i] * keen[i]);
                double k = left / weight;
                var full = open.Where(i => k * keen[i] >= 1).ToList();
                if (full.Count == 0)
                {
                    foreach (var i in open) share[i] = want[i] * keen[i] * k;
                    break;
                }

                foreach (var i in full) { share[i] = want[i]; left -= want[i]; }
                open.RemoveAll(full.Contains);
            }

            // Whole people: round down, then hand the places left over to the largest remainders, in group order on ties.
            for (int i = 0; i < n; i++) got[i] = (int) Math.Floor(share[i]);
            int spare = Math.Max(0, room) - got.Sum();
            foreach (var i in Enumerable.Range(0, n).OrderByDescending(i => share[i] - got[i]).ThenBy(i => i))
            {
                if (spare <= 0) break;
                if (got[i] < want[i]) { got[i]++; spare--; }
            }

            return got;
        }

        private static void ScaleDown(List<CrowdSegment> segs, int target)
        {
            int total = segs.Sum(s => s.Count);
            if (total <= 0) return;
            var quota = segs.Select(s => s.Count * (double) target / total).ToList();
            var floor = quota.Select(q => (int) Math.Floor(q)).ToList();
            int left = target - floor.Sum();
            var order = Enumerable.Range(0, segs.Count).OrderByDescending(i => quota[i] - floor[i]).ThenBy(i => i).ToList();
            for (int k = 0; k < left; k++) floor[order[k % order.Count]]++;
            for (int i = 0; i < segs.Count; i++) segs[i].Count = floor[i];
        }
    }
}
