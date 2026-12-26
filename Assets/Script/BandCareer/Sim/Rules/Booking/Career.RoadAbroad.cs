using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Support slots in America (2026-12-21): how a British band first gets there. An American act in the band's scene asks it
    /// to open a run of five to eight dates over there. The band flies out and pays for a van and rooms, plays on the act's gear,
    /// and needs visas in time; the act pays a small fee a night. It still costs money, but less than a tour of its own, and the
    /// crowds are full rooms that win it fans over there. Its own random stream, so nothing else in the week shifts.
    /// </summary>
    public sealed partial class Career
    {
        public const string SupportAbroadLand = "US";
        public const int SupportAbroadMinGigs = 25, SupportAbroadMinFans = 1500, SupportAbroadCooldownDays = 270;
        public const double SupportAbroadChance = 0.03;
        /// <summary>T171: fans over there (FansKnownIn) before an act there asks the band to open for it.</summary>
        public const double SupportAbroadMinThere = 150;

        /// <summary>Whether a road offer's dates are a flight away.</summary>
        public bool OfferAbroad(RoadOffer o) => o.Dates.Count > 0 && World.AirLand(World.Where(Venue(o.Dates[0].VenueId)));

        private void TrySupportAbroad(CareerState s)
        {
            if (s.Gigs.Count < SupportAbroadMinGigs || s.MusicWorld?.Artists == null || (World.City.Country ?? "GB") == SupportAbroadLand) return;
            if (s.RoadOffers.Any(o => o.Kind == RoadOfferKinds.Support && (o.IsOpen || OfferAbroad(o) && o.Offered.Day > s.Today.Day - SupportAbroadCooldownDays))) return;
            double fans = s.Fans.Values.Sum(f => f?.Total ?? 0) + s.FansAway.Values.Sum(d => d?.Values.Sum() ?? 0);
            if (fans < SupportAbroadMinFans) return;
            // T171: an act over there takes a band people over there have heard of: met on the road or won by its records.
            double there = World.City.Elsewhere.Where(c => c.Country == SupportAbroadLand).Sum(c => FansKnownIn(s, c));
            if (there < SupportAbroadMinThere) return;
            var rng = Rng.For(s.Seed, "road-abroad", s.Today.Day);
            if (!rng.Chance(Math.Min(0.12, SupportAbroadChance * (1 + (fans - SupportAbroadMinFans) / 5000)))) return;

            string scene = World.Scenes.OrderByDescending(x => s.Fans.TryGetValue(x.Id, out var f) ? f?.Total ?? 0 : 0).ThenBy(x => x.Id, StringComparer.Ordinal).First().Id;
            string land = SupportAbroadLand.ToLowerInvariant();
            var acts = s.MusicWorld.Artists.Where(kv => kv.Value.Active && !kv.Value.SplitUp && kv.Value.Heat >= 0.25 && kv.Value.Heat <= 0.9 && ActFitsOffer(fans, kv.Value.Heat))
                .Select(kv => (key: kv.Key, heat: kv.Value.Heat, def: World.RealArtist(kv.Key)))
                .Where(x => x.def != null && (x.def.Scene == scene || x.def.Affinity(scene) >= 2)
                            && x.def.KnownIn.Any(k => k == land || k == "worldwide"))
                .OrderBy(x => x.key, StringComparer.Ordinal).ToList();
            if (acts.Count == 0) return;
            var act = acts[rng.Int(0, acts.Count)];

            // Its tour: five to eight dates over there, in rooms the act fills, the nearest city next.
            double target = Math.Min(5000, 800 + act.heat * 3500);
            var pool = World.City.Elsewhere.Where(c => c.Country == SupportAbroadLand && c.Venues.Any(v => v.Capacity >= target * 0.5))
                .OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
            int n = Math.Min(pool.Count, rng.Int(5, 9));
            if (n < 3) return;
            var route = new List<CityDef> { pool[rng.Int(0, pool.Count)] };
            while (route.Count < n)
            {
                var from = route[route.Count - 1];
                route.Add(pool.Where(c => !route.Contains(c)).OrderBy(c => World.RoadKm(from, c)).ThenBy(c => c.Id, StringComparer.Ordinal).First());
            }

            // Far enough ahead for the visas to come through after the band says yes.
            var guess = s.Today.AddDays(60);
            int lead = World.Papers(route[0].Venues[0], guess)?.LeadDays ?? 0;
            var start = s.Today.AddDays(Math.Max(35, lead + SupportAnswerDays + 7) + rng.Int(0, 22));
            var dates = Schedule(start, route);
            var first = dates[0].date;
            var last = dates[dates.Count - 1].date;
            if (!BandFree(s, first, last)) return;

            var offer = new RoadOffer
            {
                Id = s.TakeId(), Kind = RoadOfferKinds.Support, ArtistKey = act.key, Offered = s.Today, Closes = s.Today.AddDays(SupportAnswerDays), Status = OfferStatus.Open,
            };
            BorderRule papers = null;
            foreach (var (city, date, travel) in dates)
            {
                var venue = city.Venues.Where(v => v.Capacity >= 500).OrderBy(v => Math.Abs(v.Capacity - target)).ThenBy(v => v.Id, StringComparer.Ordinal).First();
                // Their gear: no hired kit and amps. The visas are paid with the first date.
                int cost = (int) Math.Round(Math.Max(0, travel - World.Backline(city, date.Calendar.Year)) / 5) * 5;
                if (offer.Dates.Count == 0)
                {
                    papers = World.Papers(venue, date);
                    cost += World.PapersCost(papers);
                }

                offer.Dates.Add(new RoadOfferDate { Date = date, VenueId = venue.Id, Travel = cost, Fee = SupportFee(venue) });
            }

            s.RoadOffers.Add(offer);
            int fee = offer.Dates.Sum(d => d.Fee), total = offer.Dates.Sum(d => d.Travel);
            string cur = World.City.Currency ?? "";
            string firstCity = World.CityOf(Venue(offer.Dates[0].VenueId)).Name, lastCity = World.CityOf(Venue(offer.Dates[offer.Dates.Count - 1].VenueId)).Name;
            string country = World.CountryName(SupportAbroadLand);
            var said = Said(s, offer, World.RoadLines?.SupportAbroad, "{act} want you in {country}",
                "{act} are touring {country} and want a band from over here to open for them.", ("{act}", act.def.Name), ("{country}", country), ("{city}", firstCity));
            var m = Post(s, "road", said.title,
                said.line + BecauseOfSong(s, offer) + " " + Spelled(offer.Dates.Count) + " dates, from " + firstCity + " on " + Long(first) + " to " + lastCity + " on " + Long(last)
                + ". Half an hour a night in front of their crowd, on their gear. They pay " + cur + fee.ToString("N0", CultureInfo.InvariantCulture)
                + " in all, and the flights, a van and rooms come to about " + cur + total.ToString("N0", CultureInfo.InvariantCulture)
                + (papers != null && papers.WorkPermit ? ", visas included. The visas take " + papers.LeadDays.ToString(CultureInfo.InvariantCulture) + " days to come through" : "")
                + ". Answer by " + Long(offer.Closes) + ".");
            m.RoadOfferId = offer.Id;
        }
    }
}
