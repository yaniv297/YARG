using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BandCareer.Sim
{
    /// <summary>
    /// "Never the original artist" (specs/S4-events.md): no event links a real artist to a song they originally recorded that is
    /// in the player's catalogue. Judged by the song's metadata artist, normalised like song keys, against the artist's key, name
    /// and aliases. An engine check: <see cref="EventSubjects"/> drops every such pairing whatever the archetype says.
    /// </summary>
    public static class OriginalArtist
    {
        // Collaboration separators in a credited artist ("Queen & David Bowie", "Santana feat. Rob Thomas").
        private static readonly Regex Separators = new Regex(@"\s*(?:&|\+|,|/|;|\bfeat\.?|\bft\.?|\bfeaturing\b|\band\b|\bwith\b|\bvs\.?|\bx\b)\s*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// The names a credited artist answers to: the whole credit and each collaborator, normalised, each also without a
        /// leading "the". Errs on the safe side: a song credited to "Queen &amp; David Bowie" counts as Bowie's.
        /// </summary>
        public static HashSet<string> NamesIn(string credit)
        {
            var names = new HashSet<string>();
            if (string.IsNullOrWhiteSpace(credit)) return names;
            foreach (var part in new[] { credit }.Concat(Separators.Split(credit)))
                Add(names, SongKey.Normalize(part));
            return names;
        }

        private static void Add(HashSet<string> names, string n)
        {
            if (string.IsNullOrEmpty(n)) return;
            names.Add(n);
            if (n.StartsWith("the ", StringComparison.Ordinal) && n.Length > 4) names.Add(n.Substring(4));
        }

        /// <summary>Every normalised name the real artist goes by: key, name, aliases, each also without a leading "the".</summary>
        public static HashSet<string> NamesOf(RealArtistDef artist)
        {
            var names = new HashSet<string>();
            Add(names, SongKey.Normalize(artist.Key));
            Add(names, SongKey.Normalize(artist.Name));
            foreach (var alias in artist.Aliases ?? new List<string>()) Add(names, SongKey.Normalize(alias));
            return names;
        }

        /// <summary>The artist originally recorded a song credited to <paramref name="songArtist"/>.</summary>
        public static bool Is(RealArtistDef artist, string songArtist)
        {
            if (artist == null) return false;
            var credit = NamesIn(songArtist);
            return credit.Count > 0 && NamesOf(artist).Overlaps(credit);
        }

        /// <summary>The song keys behind a song, recording or record subject (a record: all its tracks); empty for other kinds.</summary>
        public static IEnumerable<string> SongKeysOf(EventContext ctx, EventSubject s)
        {
            if (s == null) return Enumerable.Empty<string>();
            if (s.Is(SubjectKind.Song)) return new[] { s.Id };
            if (s.Is(SubjectKind.Recording))
                return int.TryParse(s.Id, out var rid) && ctx.Recording(rid) is Recording r ? new[] { r.SongKey } : Enumerable.Empty<string>();
            if (s.Is(SubjectKind.Album) && int.TryParse(s.Id, out var relId) && ctx.Release(relId) is Release rel)
                return ctx.RecordingsOf(rel).Select(r => r.SongKey).Distinct();
            return Enumerable.Empty<string>();
        }

        /// <summary>
        /// The two subjects can't be in one event: one is a real artist and the other a song, recording or record that artist
        /// originally recorded (any track of a record).
        /// </summary>
        public static bool Clash(EventContext ctx, EventSubject a, EventSubject b)
        {
            if (a == null || b == null) return false;
            if (b.Is(SubjectKind.Artist)) (a, b) = (b, a);
            if (!a.Is(SubjectKind.Artist)) return false;
            var artist = ctx.World.RealArtist(a.Id);
            if (artist == null) return false;
            return SongKeysOf(ctx, b).Any(k => Is(artist, ctx.Song(k)?.Artist));
        }
    }
}
