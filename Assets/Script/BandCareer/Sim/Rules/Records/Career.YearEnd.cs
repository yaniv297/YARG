using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// The end of a year (Yaniv, 2026-12-19): the publications print their best-of lists, and being on one gets the record or
        /// song heard again. Run on the first Monday of the new year; its draws have their own stream.
        /// </summary>
        internal void YearEnd(CareerState s)
        {
            int year = s.Today.AddDays(-7).Calendar.Year;
            if (s.Today.Calendar.Year == year) return;
            var albums = s.Releases.Where(r => r.Kind != ReleaseKind.Single && r.Date.Calendar.Year == year && r.Date <= s.Today && r.Album != null).ToList();
            var songs = s.Recordings.Where(r => r.ReleasedOn.HasValue && r.ReleasedOn.Value.Calendar.Year == year && r.ReleasedOn.Value <= s.Today).ToList();
            var places = new List<(string kind, string title, string pub, int place)>();
            int index = 0;
            foreach (var pub in World.Publications.OrderBy(p => p.Id, StringComparer.Ordinal))
            {
                var rng = Rng.For(s.Seed, "year-end", year, pub.Id);
                var reviews = s.Press.TryGetValue(pub.Id, out var memory) ? memory.Reviews : null;

                // Albums: only the ones it reviewed well enough to remember.
                foreach (var album in albums)
                {
                    var review = reviews?.FirstOrDefault(r => r.ReleaseId == album.Id);
                    if (review == null) continue;
                    double score = review.Verdict + rng.Signed(0.15);
                    if (score < 0.6) continue;
                    int place = Place(score, 0.6, rng);
                    places.Add(("albums", album.Title, pub.Name, place));
                    Boost(s, pub, album.Album, null, place, ++index);
                }

                // Songs: the best loved, in the scenes that read it, and only from a publication that has written about the band
                // (12-29: a band with a few thousand fans was on nearly every list).
                if (reviews == null || reviews.Count == 0) continue;
                var best = songs.OrderByDescending(r => r.Popularity).ThenBy(r => r.Id).FirstOrDefault();
                if (best == null || !s.Repertoire.TryGetValue(best.SongKey, out var entry)) continue;
                double song = best.Popularity / 100.0 + rng.Signed(0.2);
                if (song < 0.5) continue;
                int at = Place(song, 0.5, rng);
                places.Add(("songs", entry.Song.Title, pub.Name, at));
                Boost(s, pub, null, best, at, ++index);
            }

            if (places.Count == 0 && albums.Count + songs.Count == 0) return;
            string title = places.Count == 0 ? "The end of year lists are out" : "You're in the end of year lists";
            string body = places.Count == 0 ? "Everybody has printed their best of the year. The band isn't on any of them, this time."
                : string.Join(" ", ListLines(places)) + " People are going back to have a listen.";
            Post(s, "milestone", title, body, id: -(5000000 + year));
        }

        /// <summary>12-29: one line per record, not one per list: how many lists, and the best placing.</summary>
        private static IEnumerable<string> ListLines(List<(string kind, string title, string pub, int place)> places)
        {
            foreach (var g in places.GroupBy(p => (p.kind, p.title)).OrderBy(g => g.Min(p => p.place)))
            {
                var top = g.OrderBy(p => p.place).ThenBy(p => p.pub, StringComparer.Ordinal).First();
                int n = g.Count();
                yield return n == 1
                    ? g.Key.title + " is number " + top.place + " in " + top.pub + "'s " + g.Key.kind + " of the year."
                    : g.Key.title + " made " + n + " " + g.Key.kind + "-of-the-year lists, highest at number " + top.place + " in " + top.pub + ".";
            }
        }

        /// <summary>1 to 50: the better the score over the bar, the higher up.</summary>
        private static int Place(double score, double bar, Rng rng) =>
            Math.Max(1, Math.Min(50, 1 + (int) ((1 - (score - bar) / (1 - bar)) * 40) + rng.Int(0, 8)));

        private void Boost(CareerState s, PublicationDef pub, AlbumListening album, Recording song, int place, int index)
        {
            double weight = 1.5 - place / 50.0; // number one reaches about three times as many as number fifty
            foreach (var kv in pub.Reach.Where(kv => kv.Value > 0))
            {
                double contacts = kv.Value * Listening.WorldSize(Tuning.Release, kv.Key) * Tuning.Album.Press.ReadShare * weight;
                if (album != null) album.In(kv.Key).Pending += contacts;
                else song.In(kv.Key).Pending += contacts;
            }

            s.Buzz = Math.Min(1, s.Buzz + 0.04 * weight);
        }
    }
}
