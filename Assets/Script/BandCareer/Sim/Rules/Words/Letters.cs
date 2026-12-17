using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Mail from the world around the band: somebody who was at a gig, the pub, a mate, other bands (Yaniv, 2026-12-17: "We
    /// should maybe get more stuff in the inbox, like from the world around us"). At most one a week, words only: nothing
    /// here changes fans, money or anything else. Other bands are made up.
    /// </summary>
    internal static class Letters
    {
        public const string Kind = "letter";
        private const int QuietDays = 21;
        /// <summary>Letters count down from here: event messages already count down from zero.</summary>
        private const int FirstId = -1000000;

        private static readonly string[] Bands =
        {
            "The Damp Squibs", "Night Bus Home", "Margate Riviera", "Plastic Geoffrey", "The Wrong Trousers", "Cold Chips", "Saint Pancreas",
            "The Other Dave", "Velvet Underpass", "Kebab Moon", "The Soft Furnishings", "Big Yellow Skip",
        };

        /// <summary>The made-up bands sharing a bill at a venue on a date, the main one last. Always the same ones for the same night.</summary>
        internal static List<string> Bill(ulong seed, string venueId, GameDate date, int count)
        {
            var rng = Rng.For(seed, "bill", venueId, date.Day);
            var left = Bands.ToList();
            var bill = new List<string>();
            for (int i = 0; i < count && left.Count > 0; i++)
            {
                int at = rng.Int(0, left.Count);
                bill.Add(left[at]);
                left.RemoveAt(at);
            }

            return bill;
        }

        private static readonly (string title, string body)[] SawYou =
        {
            ("Somebody who was at {venue}", "I only came in for a pint and ended up staying for your whole set. {song} has been going round my head since."),
            ("About {venue}", "Saw you at {venue}. {song} was the one. I've told everybody at my bus stop."),
            ("Hello from the back of {venue}", "I was the tall one blocking everybody's view. Sorry about that. Not sorry about {song}."),
            ("Who was that band?", "Found your name on the poster outside {venue}. Is {song} out anywhere? I've been singing it wrong all week."),
            ("From a fan, I think", "I don't usually write to bands. {song} at {venue} did something to me. That's all. Carry on."),
            ("My sister made me go", "My sister dragged me to {venue} and now I'm the one who won't shut up about {song}. She's furious."),
        };

        private static readonly (string title, string body)[] Pub =
        {
            ("{venue}", "Nice crowd you brought in. Nobody broke anything and the bar was busy. Both of those are rare."),
            ("Lost property at {venue}", "Somebody left a tambourine behind after your set. If it isn't yours, it's the ghost's."),
            ("From behind the bar at {venue}", "The regulars are still arguing about {song}. That's a compliment round here."),
            ("{venue}, about the other night", "You turned up on time and you didn't move the fire extinguisher. We've had bands do worse."),
        };

        private static readonly (string title, string body)[] Mates =
        {
            ("Are you lot still going?", "Haven't seen a poster for ages. My mum was asking after you. She still has the badge."),
            ("It's gone quiet", "Walked past {venue} and somebody else's name was on the board. Felt strange."),
            ("Just checking", "Are you still a band? No pressure. Only, I've told people at work I know you."),
        };

        private static readonly (string title, string body)[] Family =
        {
            ("A message from your mum", "Your father has played the recording to the neighbours. All of them. They were very polite."),
            ("From your nan", "Very loud, dear, but you all looked so happy. Are you eating?"),
            ("Your cousin", "Can you get me on the list? There isn't a list? Can you make a list and put me on it?"),
        };

        private static readonly (string title, string body)[] Single =
        {
            ("{song} on the jukebox", "Somebody's put {song} on at the launderette. I nodded along to the spin cycle."),
            ("Heard {song}", "A friend sent me {song}. I've played it on the way to work every day since. The bus driver knows it now."),
        };

        private static readonly (string title, string body)[] World =
        {
            ("{band} have split up", "It was about the van. It's always about the van."),
            ("{band} are doing well", "They filled {venue} the other night. The singer thanked their dentist from the stage."),
            ("{band} have a new drummer", "That makes seven. The last one is fine, he just found out about daylight."),
            ("{band} say hello", "We're playing all the same pubs as you. If you see our bass player, tell him we moved the rehearsal."),
            ("New sound system at {venue}", "The old one gave up halfway through {band}'s set. Nobody could tell which half."),
            ("{band} are on at {venue}", "Four bands, one amp and a raffle. Second prize is a go on the amp."),
            ("{band} lost their singer", "Not for good. He went for chips in Deptford and his phone died."),
            ("The word from {venue}", "{band} played a nine minute song about a canal. People clapped, mostly because it was over."),
        };

        internal static void Week(Career career, CareerState next)
        {
            var world = career.World;
            if (!world.Tuning.Letters.Enabled) return;
            int week = next.Today.Day / 7;
            var rng = Rng.For(next.Seed, "letters", week);
            if (!rng.Chance(world.Tuning.Letters.ChancePerWeek)) return;

            var last = next.Gigs.OrderBy(g => g.Date).ThenBy(g => g.Id).LastOrDefault();
            int since = last == null ? int.MaxValue : next.Today.DaysSince(last.Date);
            var single = next.Releases.Where(r => r.Date <= next.Today && next.Today.DaysSince(r.Date) <= 28).OrderByDescending(r => r.Date).FirstOrDefault();
            string venue = last != null && last.VenueId != null ? world.City.Venue(last.VenueId)?.Name : null;
            string song = last == null ? null : Best(next, last);

            var pools = new List<((string title, string body)[] pool, string venue, string song)>();
            if (since <= 10 && venue != null && song != null)
            {
                pools.Add((SawYou, venue, song));
                pools.Add((SawYou, venue, song));
                pools.Add((Pub, venue, song));
            }

            if (next.Gigs.Count <= 6 && last != null && since <= 14) pools.Add((Family, venue, song));
            if (single != null && next.Recordings.FirstOrDefault(r => r.Id == single.ASide) is Recording rec && next.Repertoire.TryGetValue(rec.SongKey, out var entry))
                pools.Add((Single, venue, entry.Song.Title));
            if (last != null && since >= QuietDays && venue != null && !next.Bookings.Any(b => b.Status == BookingStatus.Booked)) pools.Add((Mates, venue, song));
            var venues = world.City.Venues.Where(v => v.Capacity <= 400).OrderBy(v => v.Id, StringComparer.Ordinal).ToList();
            if (venues.Count > 0) pools.Add((World, venues[rng.Int(0, venues.Count)].Name, song));
            if (pools.Count == 0) return;

            string band = Bands[rng.Int(0, Bands.Length)];
            var chosen = pools[rng.Int(0, pools.Count)];
            string Put(string s) => s.Replace("{venue}", chosen.venue ?? "the pub").Replace("{song}", chosen.song ?? "that one").Replace("{band}", band);
            // Not a letter the band has already had. Filled in, two about different places still count as different.
            var fresh = chosen.pool.Where(l => next.Inbox.All(m => m == null || m.Kind != Kind || m.Body != Put(l.body))).ToList();
            if (fresh.Count == 0) return;
            var letter = fresh[rng.Int(0, fresh.Count)];
            // Numbers of their own, so letters never move the ids everything else is drawn from.
            career.Post(next, Kind, Put(letter.title), Put(letter.body), id: FirstId - week);
        }

        private static string Best(CareerState s, GigRecord gig) => gig.SongKeys
            .Where(k => s.Repertoire.ContainsKey(k) && s.Reputation.ContainsKey(k)).OrderByDescending(k => s.Reputation[k].LastReaction)
            .ThenBy(k => k, StringComparer.Ordinal).Select(k => s.Repertoire[k].Song.Title).FirstOrDefault();
    }
}
