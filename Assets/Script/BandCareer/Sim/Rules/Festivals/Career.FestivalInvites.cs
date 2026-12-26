using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Festivals, step two (2026-12-20): festivals ask the band. Any festival can, the big ones too (they take no applications),
    /// once enough people would come to see the band: the stage they offer is the biggest one it could hold, by its fans and how
    /// well they match the festival's crowd. A festival the band played and went down well at asks it back the next year, a stage
    /// higher. An invitation is a road offer: checked on Mondays, open for ten days, booked as it stands on a yes.
    /// </summary>
    public sealed partial class Career
    {
        public const int FestInviteMinGigs = 8, FestInviteCooldownDays = 28, FestInviteLeadMin = 50, FestInviteLeadMax = 160, FestInviteAnswerDays = 10;
        public const double FestInviteChance = 0.06, FestAskBackChance = 0.5, FestBigMinFans = 1000;
        /// <summary>Before its first festival set, a band's weekly invitation chance reaches FestInviteChance at this many fans.</summary>
        public const double FestFirstFans = 3000;
        /// <summary>A set at least this good earns the next stage up; below <see cref="FestAskBackMin"/> they don't ask back.</summary>
        public const double FestMoveUp = 0.45, FestAskBackMin = 0.25;

        /// <summary>
        /// Headlining (Yaniv, 2026-12-20: "the headliner set could be even an hour and a half at most, but this is like a
        /// legendary band, and when you have a big enough discography"): only a band that could fill the main stage on its own,
        /// with <see cref="HeadlineMinSongs"/> songs out, tops a festival's bill. Its set grows with what it has released.
        /// </summary>
        public const int HeadlineMinSongs = 12;
        public const double HeadlineFill = 0.85;

        /// <summary>How many songs the band has put out: singles' sides and the tracks of its EPs and albums, each once.</summary>
        public static int DiscographySongs(CareerState s)
        {
            var ids = new HashSet<int>();
            foreach (var r in s.Releases)
            {
                if (r.Kind == ReleaseKind.Single)
                {
                    ids.Add(r.ASide);
                    if (r.BSide.HasValue) ids.Add(r.BSide.Value);
                }
                else foreach (int t in r.Tracks) ids.Add(t);
            }

            return ids.Count;
        }

        /// <summary>A headline set: an hour, an hour and a quarter with a couple of albums out, an hour and a half at most.</summary>
        public static int HeadlineMinutes(CareerState s)
        {
            int songs = DiscographySongs(s);
            return songs >= 24 ? 90 : songs >= 18 ? 75 : 60;
        }

        /// <summary>Whether a festival would put the band at the top of its main stage's bill.</summary>
        public bool Headliner(CareerState s, FestivalDef f, FestivalStageDef stage) =>
            stage?.Kind == "main" && DiscographySongs(s) >= HeadlineMinSongs && FestivalReach(s, f) >= stage.Capacity;

        /// <summary>What a festival pays its headliner: a share of the field, in round hundreds.</summary>
        public static int HeadlineFee(FestivalStageDef stage) => Math.Max(FestivalFee("main") * 2, (int) Math.Round(stage.Capacity * 0.5 / 500) * 500);

        /// <summary>A festival's stages from the smallest to the biggest: the ladder a band climbs.</summary>
        public static List<FestivalStageDef> Ladder(FestivalDef f) =>
            f.Stages.OrderBy(s => s.Capacity).ThenByDescending(s => FestivalStageDef.Rank(s.Kind)).ThenBy(s => s.Id, StringComparer.Ordinal).ToList();

        /// <summary>
        /// How many festival-goers would come to a stage for the band: its fans, weighed by how well they suit the crowd, and its
        /// gigs. Abroad, only the fans it has won over there count in full, and a share of those back home (touring abroad).
        /// </summary>
        public double FestivalReach(CareerState s, FestivalDef f)
        {
            double fans = FansFor(s, f);
            return fans * (0.5 + FitToFestival(s, f)) * 2 + 10 * Math.Min(GigsFor(s, f), 40);
        }

        /// <summary>
        /// Of the fans at home, the share a festival abroad counts (RoadSim 12-21: 0.3 put every band with a few hundred fans
        /// at home on an American festival in its first year, with nobody there knowing it).
        /// </summary>
        public const double FestHomeFansAbroad = 0.1;

        /// <summary>T171: fans in a festival's country before it first asks a band from abroad.</summary>
        public const double FestAbroadMinThere = 100;

        private double FansThere(CareerState s, FestivalDef f)
        {
            string land = World.LandOf(f.Site);
            return World.AllCities.Where(c => World.Abroad(c) && World.LandOf(c) == land).Sum(c => FansKnownIn(s, c));
        }

        /// <summary>The gigs a festival counts: all of them at home; abroad, only those played in its country (a name made there).</summary>
        private int GigsFor(CareerState s, FestivalDef f)
        {
            var site = f.Site;
            if (site == null || !World.Abroad(site)) return s.Gigs.Count;
            string land = World.LandOf(site);
            return s.Gigs.Count(g => LandOfVenue(g.VenueId) == land);
        }

        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _venueLand = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();

        /// <summary>The land a venue is in when that's abroad, else null. Kept per venue: the venue list is long.</summary>
        private string LandOfVenue(string venueId) => venueId == null ? null : _venueLand.GetOrAdd(venueId, id =>
            World.Where(World.City.Find(id)) is CityDef c && World.Abroad(c) ? World.LandOf(c) : null);

        /// <summary>The band's fans as a festival sees them: all of them at home; abroad, those over there and a share of the rest.</summary>
        private double FansFor(CareerState s, FestivalDef f)
        {
            var site = f.Site;
            if (site == null || !World.Abroad(site)) return AllFans(s);
            string land = World.LandOf(site);
            double there = 0, home = s.Fans.Values.Sum(x => x?.Total ?? 0);
            foreach (var kv in s.FansAway)
            {
                var city = World.AllCities.FirstOrDefault(c => c.Id == kv.Key);
                double n = kv.Value?.Values.Sum() ?? 0;
                if (city == null || !World.Abroad(city) || World.LandOf(city) != land) home += n;
            }

            // T171: those it met there, and the fans its records won there.
            foreach (var city in World.AllCities.Where(c => World.Abroad(c) && World.LandOf(c) == land))
                there += FansKnownIn(s, city);
            return there + FestHomeFansAbroad * home;
        }

        private static double AllFans(CareerState s) => s.Fans.Values.Sum(x => x?.Total ?? 0) + s.FansAway.Values.Sum(d => d?.Values.Sum() ?? 0);

        /// <summary>The band's last set at a festival, or null.</summary>
        public FestivalAppearance LastSetAt(CareerState s, string festivalId) =>
            s.FestivalHistory.Where(h => h.FestivalId == festivalId).OrderByDescending(h => h.Date.Day).FirstOrDefault();

        /// <summary>
        /// The stage a festival would put the band on. After a set there: one up if it went well and the band could half fill
        /// it, the same one if it went fine, none if it fell flat. The first time: the biggest the band could fill when
        /// <paramref name="byReach"/>, else the smallest.
        /// </summary>
        public FestivalStageDef StageFor(CareerState s, FestivalDef f, bool byReach)
        {
            var ladder = Ladder(f);
            if (ladder.Count == 0) return null;
            double reach = FestivalReach(s, f);
            var last = LastSetAt(s, f.Id);
            if (last != null)
            {
                int was = Math.Max(0, ladder.FindIndex(x => x.Id == last.StageId));
                if (last.Reaction < FestAskBackMin) return null;
                bool up = last.Reaction >= FestMoveUp && was + 1 < ladder.Count && reach >= ladder[was + 1].Capacity * 0.5;
                return ladder[up ? was + 1 : was];
            }

            if (!byReach) return ladder[0];
            if (f.DailyAttendance > ApplyMaxAttendance && AllFans(s) < FestBigMinFans) return null;
            return ladder.LastOrDefault(x => x.Capacity <= reach);
        }

        /// <summary>The festival's open invitation, or null.</summary>
        public RoadOffer FestivalOffer(CareerState s, string festivalId) =>
            OpenRoadOffers(s).FirstOrDefault(o => o.Kind == RoadOfferKinds.Festival && o.FestivalId == festivalId);

        /// <summary>Minutes on a festival stage: longer the higher up the bill.</summary>
        public static int FestivalMinutes(string kind)
        {
            switch (kind)
            {
                case "main": return 60;
                case "second": return 45;
                case "specialist":
                case "tent": return 40;
                default: return FestivalSetMinutes;
            }
        }

        private sealed class FestPick
        {
            public FestivalDef Festival;
            public FestivalEdition Edition;
            public FestivalStageDef Stage;
            public List<GameDate> Free;
            public bool Back;
            public double Weight;
        }

        private void TryFestivalInvite(CareerState s, ref Rng rng)
        {
            if (s.Gigs.Count < FestInviteMinGigs || Recently(s, RoadOfferKinds.Festival, FestInviteCooldownDays)) return;
            var picks = new List<FestPick>();
            foreach (var f in World.Festivals.OrderBy(x => x.Id, StringComparer.Ordinal))
            {
                var e = NextEdition(s, f.Id);
                if (e == null) continue;
                int until = e.First.DaysSince(s.Today);
                if (until < FestInviteLeadMin || until > FestInviteLeadMax) continue;
                if (ApplicationFor(s, f.Id, e.Year) != null) continue;
                if (s.RoadOffers.Any(o => o.Kind == RoadOfferKinds.Festival && o.FestivalId == f.Id && o.Dates.Count > 0 && o.Dates[0].Date.Calendar.Year == e.Year)) continue;
                if (s.Bookings.Any(b => b.Festival == f.Id && b.Status != BookingStatus.Cancelled && b.Date.Calendar.Year == e.Year)) continue;
                // T171: a festival abroad asks a band people there know (met on the road or won by its records), not just one big at home.
                if (LastSetAt(s, f.Id) == null && f.Site != null && World.Abroad(f.Site) && FansThere(s, f) < FestAbroadMinThere) continue;
                var stage = StageFor(s, f, true);
                if (stage?.Venue == null) continue;
                var free = e.Dates.Where(d => BandFree(s, d, d)).ToList();
                if (free.Count == 0) continue;
                bool back = LastSetAt(s, f.Id) != null;
                picks.Add(new FestPick { Festival = f, Edition = e, Stage = stage, Free = free, Back = back, Weight = back ? 3 : 0.2 + FitToFestival(s, f) });
            }

            if (picks.Count == 0) return;
            if (picks.Any(p => p.Back)) picks = picks.Where(p => p.Back).ToList();
            // Yaniv 12-27: early on a festival is a break, later it's standard. Before the band's first festival set the chance
            // grows with its fans up to FestFirstFans and no further; after, it rises with fans as before.
            double chance = picks[0].Back ? FestAskBackChance
                : s.FestivalHistory.Count == 0 ? FestInviteChance * Math.Min(1, AllFans(s) / FestFirstFans)
                : Math.Min(0.2, FestInviteChance * (1 + AllFans(s) / 1000));
            if (!rng.Chance(chance)) return;

            double roll = rng.NextDouble() * picks.Sum(p => p.Weight);
            var pick = picks[picks.Count - 1];
            foreach (var p in picks)
            {
                roll -= p.Weight;
                if (roll < 0)
                {
                    pick = p;
                    break;
                }
            }

            var date = pick.Free[rng.Int(0, pick.Free.Count)];
            var venue = pick.Stage.Venue;
            bool headline = Headliner(s, pick.Festival, pick.Stage);
            var offer = new RoadOffer
            {
                Id = s.TakeId(), Kind = RoadOfferKinds.Festival, FestivalId = pick.Festival.Id, Offered = s.Today, Closes = s.Today.AddDays(FestInviteAnswerDays),
                Status = OfferStatus.Open,
                Dates = { new RoadOfferDate { Date = date, VenueId = venue.Id, Fee = headline ? HeadlineFee(pick.Stage) : FestivalFee(pick.Stage.Kind), Travel = World.TravelCost(venue, s.Today) + World.PapersCost(venue, date), Headline = headline } },
            };
            s.RoadOffers.Add(offer);

            var last = LastSetAt(s, pick.Festival.Id);
            bool higher = last != null && last.StageId != pick.Stage.Id;
            var said = pick.Back
                ? Said(s, offer, World.RoadLines?.FestivalBack, "{festival} want you back",
                    "{festival} liked what you did last time and want you back.",
                    ("{festival}", pick.Festival.Name), ("{stage}", pick.Stage.Name))
                : Said(s, offer, World.RoadLines?.Festival, "A call from {festival}",
                    "The people who book {festival} have been hearing your name, and they've got a slot for you.",
                    ("{festival}", pick.Festival.Name), ("{stage}", pick.Stage.Name));
            string cur = World.City.Currency ?? "";
            var d0 = offer.Dates[0];
            var m = Post(s, "festival", said.title,
                said.line + (pick.Back ? "" : BecauseOfSong(s, offer)) + (headline ? " They want you at the top of the bill." : higher ? " This year it's a bigger stage." : "") + " The " + pick.Stage.Name + " on " + Long(date) + ", "
                + SetWords(headline ? HeadlineMinutes(s) : FestivalMinutes(pick.Stage.Kind)) + ", "
                + cur + d0.Fee.ToString("N0", CultureInfo.InvariantCulture) + " for the set. Getting there is on you. Answer by " + Long(offer.Closes) + ".");
            m.RoadOfferId = offer.Id;
        }

        private static string SetWords(int m) => m == 60 ? "an hour" : m == 30 ? "half an hour" : m == 45 ? "three quarters of an hour" : m == 40 ? "forty minutes" : m == 75 ? "an hour and a quarter" : m == 90 ? "an hour and a half" : m + " minutes";

        /// <summary>A yes to a festival's invitation: the set is booked, and kept as an application that came the other way.</summary>
        private void AcceptFestivalOffer(CareerState next, RoadOffer offer, Booking b)
        {
            b.Festival = offer.FestivalId;
            b.Headline = offer.Dates[0].Headline;
            next.FestivalApplications.Add(new FestivalApplication
            {
                Id = next.TakeId(), FestivalId = offer.FestivalId, Year = b.Date.Calendar.Year, AppliedOn = next.Today, AnswerOn = next.Today,
                Status = ApplicationStatus.Accepted, BookingId = b.Id, Invited = true,
            });
        }
    }
}
