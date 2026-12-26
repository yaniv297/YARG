using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed class RoadAnswer
    {
        public bool Accepted;
        public string Problem;
        public Tour Tour;
    }

    /// <summary>
    /// The road, step three (2026-12-20): offers come to the band. A promoter in a city where the band has fans asks it to
    /// headline a night there, and pays for the van. A bigger act in the band's own scene asks it to open on its tour: four to
    /// seven dates, half an hour a night, a small fee, a full house of people who have never heard of the band. Checked on
    /// Mondays; each waits about a week for an answer.
    /// </summary>
    public sealed partial class Career
    {
        public const int InviteMinGigs = 6, InviteCooldownDays = 42, InviteLeadMin = 21, InviteLeadMax = 45, InviteAnswerDays = 7;
        public const double InviteChance = 0.06, InviteMinFans = 25, InviteFill = 0.6;
        public const int SupportMinGigs = 10, SupportMinFans = 300, SupportCooldownDays = 120, SupportAnswerDays = 10, SupportTourMinutes = 30;
        public const double SupportChance = 0.05, HeadlinerFill = 0.9;

        /// <summary>The road offers waiting for an answer, soonest to close first.</summary>
        public List<RoadOffer> OpenRoadOffers(CareerState state) =>
            state.RoadOffers.Where(o => o.IsOpen && o.Closes >= state.Today).OrderBy(o => o.Closes.Day).ThenBy(o => o.Id).ToList();

        /// <summary>The act on a support offer or date, by name.</summary>
        public string ActName(string artistKey) => World.RealArtist(artistKey)?.Name ?? artistKey;

        /// <summary>Mondays: offers that weren't answered lapse, and the road may call.</summary>
        public void RoadWeek(CareerState next)
        {
            foreach (var o in next.RoadOffers.Where(o => o.IsOpen && o.Closes < next.Today)) o.Status = OfferStatus.Expired;
            var rng = Rng.For(next.Seed, "road", next.Today.Day);
            FadeLiveStanding(next);
            FestivalWeek(next);
            TryInvite(next, ref rng);
            TrySupport(next, ref rng);
            TrySupportAbroad(next);
            AnswerActAsks(next);
            TryFestivalInvite(next, ref rng);
        }

        private double FansThere(CareerState s, CityDef c) => FansKnownIn(s, c);

        /// <summary>
        /// T176 "offers say they came because of it": the band's hottest released song when it is clearly hot (heat at least
        /// release.heatCatchingOn) is marked on the offer, and a line naming it is returned (empty otherwise).
        /// </summary>
        private string BecauseOfSong(CareerState s, RoadOffer offer)
        {
            var hot = s.Recordings.Where(r => r.IsOut(s.Today)).Select(r => (r, h: Heat.Total(r)))
                .Where(x => x.h >= Tuning.Release.HeatCatchingOn).OrderByDescending(x => x.h).ThenBy(x => x.r.Id).FirstOrDefault();
            if (hot.r == null) return "";
            offer.BecauseOf = hot.r.Id;
            string song = s.Repertoire.TryGetValue(hot.r.SongKey, out var e) ? e.Song.Title : hot.r.SongKey;
            var rng = Rng.For(s.Seed, "because-of", offer.Id);
            var pool = ReleaseWordTemplates.BecauseOf;
            return " " + pool[rng.Int(0, pool.Length)].Replace("{song}", song);
        }

        private bool Recently(CareerState s, string kind, int days) =>
            s.RoadOffers.Any(o => o.Kind == kind && (o.IsOpen || o.Offered.Day > s.Today.Day - days));

        private void TryInvite(CareerState s, ref Rng rng)
        {
            if (s.Gigs.Count < InviteMinGigs || Recently(s, RoadOfferKinds.Invite, InviteCooldownDays)) return;
            var played = new HashSet<string>(s.Gigs.Where(g => g.VenueId != null).Select(g => World.CityOf(World.City.Find(g.VenueId))?.Id).Where(id => id != null));
            var pulls = World.City.Elsewhere.Where(c => !World.AirLand(c)).Select(c => (city: c, pull: FansThere(s, c) + (played.Contains(c.Id) ? InviteMinFans : 0) + LiveStanding(s, c.Id) * 4 * InviteMinFans))
                .Where(x => x.pull >= InviteMinFans).OrderBy(x => x.city.Id, StringComparer.Ordinal).ToList();
            if (pulls.Count == 0) return;
            double total = pulls.Sum(x => x.pull);
            if (!rng.Chance(Math.Min(0.25, InviteChance * (1 + total / 200)))) return;

            double roll = rng.NextDouble() * total;
            var city = pulls.Last().city;
            foreach (var x in pulls)
            {
                roll -= x.pull;
                if (roll < 0)
                {
                    city = x.city;
                    break;
                }
            }

            int day = s.Today.Day + rng.Int(InviteLeadMin, InviteLeadMax + 1);
            foreach (var venue in city.Venues.OrderByDescending(v => v.Capacity).ThenBy(v => v.Id, StringComparer.Ordinal))
            {
                if (!DateFree(s, venue.Id, Tuning.Tiers.BusyNightChance[venue.Tier - 1], day)) continue;
                var date = new GameDate(day);
                if (Attendance.Compute(World, s, venue, date, true).Attendance < InviteFill * venue.Capacity) continue;
                var offer = new RoadOffer
                {
                    Id = s.TakeId(), Kind = RoadOfferKinds.Invite, Offered = s.Today, Closes = s.Today.AddDays(InviteAnswerDays), Status = OfferStatus.Open,
                    Dates = { new RoadOfferDate { Date = date, VenueId = venue.Id } },
                };
                s.RoadOffers.Add(offer);
                var said = Said(s, offer, World.RoadLines?.Invite, "An invitation from {city}",
                    "A promoter in {city} has been hearing your name. They want you to headline {venue}.", ("{city}", city.Name), ("{venue}", venue.Name));
                var m = Post(s, "road", said.title, said.line + BecauseOfSong(s, offer) + " It's on " + Long(date) + ", and they'll pay for the van. Answer by " + Long(offer.Closes) + ".");
                m.RoadOfferId = offer.Id;
                return;
            }
        }

        private void TrySupport(CareerState s, ref Rng rng)
        {
            if (s.Gigs.Count < SupportMinGigs || Recently(s, RoadOfferKinds.Support, SupportCooldownDays)) return;
            double fans = s.Fans.Values.Sum(f => f?.Total ?? 0) + s.FansAway.Values.Sum(d => d?.Values.Sum() ?? 0);
            if (fans < SupportMinFans || s.MusicWorld?.Artists == null) return;
            if (!rng.Chance(Math.Min(0.2, SupportChance * (1 + fans / 2000)))) return;

            string scene = World.Scenes.OrderByDescending(x => s.Fans.TryGetValue(x.Id, out var f) ? f?.Total ?? 0 : 0).ThenBy(x => x.Id, StringComparer.Ordinal).First().Id;
            var acts = s.MusicWorld.Artists.Where(kv => kv.Value.Active && !kv.Value.SplitUp && kv.Value.Heat >= 0.15 && kv.Value.Heat <= 0.8 && ActFitsOffer(fans, kv.Value.Heat))
                .Select(kv => (key: kv.Key, heat: kv.Value.Heat, def: World.RealArtist(kv.Key)))
                .Where(x => x.def != null && (x.def.Scene == scene || x.def.Affinity(scene) >= 2))
                .OrderBy(x => x.key, StringComparer.Ordinal).ToList();
            if (acts.Count == 0) return;
            var act = acts[rng.Int(0, acts.Count)];
            OfferSupport(s, act.key, act.heat, act.def, ref rng, null);
        }

        /// <summary>
        /// An act's tour with the band opening: four to seven dates in the band's own country, and the message asking. Null when
        /// there's no tour to be had (the band is busy then). answered: the act is saying yes to the band's own ask.
        /// </summary>
        private RoadOffer OfferSupport(CareerState s, string key, double heat, RealArtistDef def, ref Rng rng, string answered)
        {
            var act = (key: key, heat: heat, def: def);

            // Its tour: four to seven dates in the band's own country, in rooms the act fills, the nearest city next.
            double target = Math.Min(5000, 400 + act.heat * 3000);
            var home = World.City;
            var pool = home.Elsewhere.Where(c => (c.Country ?? "GB") == (home.Country ?? "GB") && c.Venues.Any(v => v.Capacity >= target * 0.5))
                .OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
            int n = Math.Min(pool.Count, rng.Int(4, 8));
            if (n < 2) return null;
            var route = new List<CityDef> { pool[rng.Int(0, pool.Count)] };
            while (route.Count < n)
            {
                var from = route[route.Count - 1];
                route.Add(pool.Where(c => !route.Contains(c)).OrderBy(c => World.RoadKm(from, c)).ThenBy(c => c.Id, StringComparer.Ordinal).First());
            }

            var start = s.Today.AddDays(rng.Int(28, 43));
            var dates = Schedule(start, route);
            var first = dates[0].date;
            var last = dates[dates.Count - 1].date;
            if (!BandFree(s, first, last)) return null;

            var offer = new RoadOffer
            {
                Id = s.TakeId(), Kind = RoadOfferKinds.Support, ArtistKey = act.key, Offered = s.Today, Closes = s.Today.AddDays(SupportAnswerDays), Status = OfferStatus.Open,
            };
            foreach (var (city, date, travel) in dates)
            {
                var venue = city.Venues.Where(v => v.Capacity >= 300).OrderBy(v => Math.Abs(v.Capacity - target)).ThenBy(v => v.Id, StringComparer.Ordinal).First();
                offer.Dates.Add(new RoadOfferDate { Date = date, VenueId = venue.Id, Travel = travel, Fee = SupportFee(venue) });
            }

            s.RoadOffers.Add(offer);
            int fee = offer.Dates.Sum(d => d.Fee), cost = offer.Dates.Sum(d => d.Travel);
            string cur = World.City.Currency ?? "";
            string firstCity = World.CityOf(World.City.Find(offer.Dates[0].VenueId)).Name;
            var said = answered != null ? (title: act.def.Name + " said yes", line: answered)
                : Said(s, offer, World.RoadLines?.Support, "{act} want you on tour", "{act} are touring from {city} and need a band to open for them.",
                    ("{act}", act.def.Name), ("{city}", firstCity));
            var m = Post(s, "road", said.title,
                said.line + (answered != null ? "" : BecauseOfSong(s, offer)) + " " + Spelled(offer.Dates.Count) + " dates, from " + World.CityOf(World.City.Find(offer.Dates[0].VenueId)).Name
                + " on " + Long(first) + " to " + World.CityOf(World.City.Find(offer.Dates[offer.Dates.Count - 1].VenueId)).Name + " on " + Long(last)
                + ". Half an hour a night in front of their crowd. They pay " + cur + fee.ToString("N0", CultureInfo.InvariantCulture) + " in all, and the van and beds come to about "
                + cur + cost.ToString("N0", CultureInfo.InvariantCulture) + ". Answer by " + Long(offer.Closes) + ".");
            m.RoadOfferId = offer.Id;
            return offer;
        }

        /// <summary>What an act pays its opening band a night.</summary>
        public static int SupportFee(VenueDef v) => (int) Math.Round((40 + 0.12 * v.Capacity) / 5) * 5;

        /// <summary>Tour dates for cities in order: four nights in a row at most, a day off after a long drive, the travel leg by leg.</summary>
        private List<(CityDef city, GameDate date, int travel)> Schedule(GameDate start, IList<CityDef> cities)
        {
            var result = new List<(CityDef, GameDate, int)>();
            CityDef prev = null;
            var prevDate = start;
            int run = 0;
            for (int i = 0; i < cities.Count; i++)
            {
                var city = cities[i];
                var date = start;
                if (i > 0)
                {
                    bool rest = run >= TourRun || World.RoadKm(prev, city) > World.LongDriveKm;
                    if (rest) run = 0;
                    date = prevDate.AddDays(rest ? 2 : 1);
                }

                run++;
                bool last = i == cities.Count - 1;
                int nights = (i == 0 ? 0 : date.DaysSince(prevDate)) + (last ? 1 : 0);
                result.Add((city, date, World.TourLeg(prev, city, nights, last, date)));
                prev = city;
                prevDate = date;
            }

            return result;
        }

        /// <summary>No gig, no studio and no tour from the first day to the last.</summary>
        private bool BandFree(CareerState s, GameDate first, GameDate last)
        {
            for (var d = first; d <= last; d = d.AddDays(1))
                if (s.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date == d) || InStudio(s, d) || OnTour(s, d)) return false;
            return true;
        }

        /// <summary>Says yes to a road offer: its dates are booked as they stand, if the band is still free.</summary>
        public Outcome<RoadAnswer> AcceptRoadOffer(CareerState state, int offerId)
        {
            var next = state.Clone();
            var offer = next.RoadOffers.FirstOrDefault(o => o.Id == offerId) ?? throw new ArgumentException("no road offer " + offerId, nameof(offerId));
            var answer = new RoadAnswer();
            if (!offer.IsOpen || offer.Closes < next.Today)
            {
                answer.Problem = "That offer has gone.";
                return new Outcome<RoadAnswer>(state.Clone(), answer);
            }

            var first = offer.Dates[0].Date;
            var last = offer.Dates[offer.Dates.Count - 1].Date;
            if (!BandFree(next, first, last))
            {
                answer.Problem = "You've got something on in those dates now.";
                return new Outcome<RoadAnswer>(state.Clone(), answer);
            }

            Tour tour = null;
            if (offer.Kind == RoadOfferKinds.Support)
            {
                tour = new Tour
                {
                    Id = next.TakeId(), First = first, Last = last, BookedOn = next.Today, Name = "Supporting " + ActName(offer.ArtistKey),
                    Expected = offer.Dates.Sum(d => d.Fee - d.Travel),
                };
                next.Tours.Add(tour);
                offer.TourId = tour.Id;
            }

            foreach (var d in offer.Dates)
            {
                var venue = Venue(d.VenueId);
                VenueDeal deal;
                if (offer.Kind == RoadOfferKinds.Support || offer.Kind == RoadOfferKinds.Festival) deal = new VenueDeal { Kind = DealKinds.Flat, Fee = d.Fee, Costs = d.Travel };
                else
                {
                    deal = Deals.Offered(World, next, venue);
                    deal.Costs = 0; // the promoter pays for the van
                }

                var b = new Booking
                {
                    Id = next.TakeId(), VenueId = venue.Id, Date = d.Date, BookedOn = next.Today, Status = BookingStatus.Booked, Deal = deal,
                    TourId = tour?.Id, Supporting = offer.Kind == RoadOfferKinds.Support ? offer.ArtistKey : null,
                };
                next.Bookings.Add(b);
                if (offer.Kind == RoadOfferKinds.Festival) AcceptFestivalOffer(next, offer, b);
                tour?.BookingIds.Add(b.Id);
                int reserve = Math.Min(deal.Costs, Math.Max(0, Money.Available(next)));
                if (reserve > 0) Money.Reserve(next, LedgerKinds.GigCosts, reserve, booking: b.Id);
            }

            offer.Status = OfferStatus.Accepted;
            answer.Accepted = true;
            answer.Tour = tour;
            return new Outcome<RoadAnswer>(next, answer);
        }

        public Outcome<RoadAnswer> DeclineRoadOffer(CareerState state, int offerId)
        {
            var next = state.Clone();
            var offer = next.RoadOffers.FirstOrDefault(o => o.Id == offerId) ?? throw new ArgumentException("no road offer " + offerId, nameof(offerId));
            if (offer.IsOpen) offer.Status = OfferStatus.Declined;
            return new Outcome<RoadAnswer>(next, new RoadAnswer());
        }

        /// <summary>A subject and an opening line for an offer, from the data when there is some. Its own stream: nothing else shifts.</summary>
        private static (string title, string line) Said(CareerState s, RoadOffer offer, RoadOfferLines.Kind words, string title, string line,
            params (string key, string value)[] fill)
        {
            var rng = Rng.For(s.Seed, "road-words", offer.Id);
            if (words?.Titles?.Count > 0) title = words.Titles[rng.Int(0, words.Titles.Count)];
            if (words?.Lines?.Count > 0) line = words.Lines[rng.Int(0, words.Lines.Count)];
            foreach (var (key, value) in fill)
            {
                title = title.Replace(key, value);
                line = line.Replace(key, value);
            }

            return (title, line);
        }

        private static string Long(GameDate d) => d.Calendar.ToString("dddd d MMMM", CultureInfo.InvariantCulture);

        private static string Spelled(int n)
        {
            string[] w = { "No", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten" };
            return n < w.Length ? w[n] : n.ToString(CultureInfo.InvariantCulture);
        }
    }
}
