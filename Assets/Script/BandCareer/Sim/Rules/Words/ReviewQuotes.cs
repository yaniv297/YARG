using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// What a reviewer actually wrote (review_quotes.json): set ("gig", "song", "video"), then verdict ("rave" .. "pan").
    /// Words only, chosen on their own random stream, so nothing else in a career depends on them.
    /// </summary>
    public static class ReviewQuotes
    {
        /// <summary>A quote in curly marks with its blanks filled, or null where there are no quotes.</summary>
        public static string Pick(World world, CareerState s, ulong seed, string set, string verdict, string venue, string song)
        {
            if (world.Quotes == null || !world.Quotes.TryGetValue(set, out var sets) || !sets.TryGetValue(verdict, out var all)) return null;
            // Only lines whose blanks can all be filled.
            var lines = all.Where(l => (venue != null || !l.Contains("{venue}")) && (song != null || !l.Contains("{song}"))).ToList();
            if (lines.Count == 0) return null;
            string line = lines[Rng.For(seed, "quote", set).Int(0, lines.Count)];
            return "“" + line.Replace("{band}", s.BandName).Replace("{venue}", venue).Replace("{song}", song) + "”";
        }

        public static string OfGig(double reaction) => reaction >= 0.55 ? "rave" : reaction >= 0.3 ? "warm" : reaction >= 0.1 ? "mixed" : reaction >= -0.1 ? "cool" : "pan";

        /// <summary>From a song's popularity, 0 to 100. Somebody who chose to write about it is never scathing.</summary>
        public static string OfSong(double popularity) => popularity >= 60 ? "rave" : popularity >= 35 ? "warm" : "mixed";

        /// <summary>The blogger's write-ups say what the blogger wrote, instead of that they wrote something.</summary>
        internal static void ForEvent(World world, CareerState s, Career c, EventRecord ev, EventEffects fx)
        {
            bool gig = fx.Archetype.Id == "blogger-at-the-gig";
            if (!gig && fx.Archetype.Id != "blogger-mentions-release") return;
            var person = s.Cast.FirstOrDefault(p => p.Id == ev.Circumstances.PersonId);
            string by = person?.Name ?? "A local blog";
            if (gig)
            {
                var night = s.Gigs.LastOrDefault();
                if (night == null) return;
                var best = night.SongKeys.FirstOrDefault();
                string quote = Pick(world, s, ev.Circumstances.LuckSeed, "gig", OfGig(night.Reaction), world.City.Venue(night.VenueId)?.Name,
                    best != null && s.Repertoire.TryGetValue(best, out var e) ? e.Song.Title : null);
                if (quote != null) ev.Line = by + " writes about the gig: " + quote;
                return;
            }

            var rec = fx.First(SubjectKind.Recording);
            var recording = rec != null && int.TryParse(rec.Id, out var id) ? s.Recordings.FirstOrDefault(r => r.Id == id) : null;
            if (recording == null || !s.Repertoire.TryGetValue(recording.SongKey, out var entry)) return;
            string words = Pick(world, s, ev.Circumstances.LuckSeed, "song", OfSong(c.Popularity(s, recording.SongKey)), null, entry.Song.Title);
            if (words != null) ev.Line = by + " writes about " + entry.Song.Title + ": " + words;
        }
    }
}
