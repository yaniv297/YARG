using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Standing among fans (specs/S2-records-screens.md 6.2). Separate from popularity and from a breakthrough.</summary>
    public enum SongStanding
    {
        None,
        WellLiked,
        /// <summary>A fan favourite that is still new (first heard fewer than standing.emergingDays ago).</summary>
        EmergingFavourite,
        FanFavourite,
        /// <summary>A fan favourite first heard at least standing.classicDays ago.</summary>
        BelovedClassic,
        /// <summary>One scene's fans love it, another's dislike it.</summary>
        Divisive,
    }

    public sealed partial class Career
    {
        /// <summary>
        /// How a song stands with the people who know it, against the band's own following whatever its size: 300 people who
        /// love a small punk band's song make it a fan favourite, while the same 300 are a small part of a big band's
        /// following. People who love it: London fans who know it live × their attachment, plus the record's lasting core and
        /// its engaged listeners × how attached they are. Never popularity (current reach) and never a breakthrough.
        /// </summary>
        public SongStanding Standing(CareerState state, string songKey)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var t = Tuning.Standing;
            double love = LovedBy(state, songKey);
            double following = Math.Max(t.MinFollowing, state.Fans.Values.Sum(f => (double) f.Everywhere));
            double share = love / following;
            bool enough = love >= t.MinPeople;

            if (enough && share >= t.FavouriteShare)
            {
                var first = FirstHeard(state, songKey);
                int age = first.HasValue ? state.Today.DaysSince(first.Value) : 0;
                if (age < t.EmergingDays) return SongStanding.EmergingFavourite;
                return age >= t.ClassicDays ? SongStanding.BelovedClassic : SongStanding.FanFavourite;
            }

            if (state.Reputation.TryGetValue(songKey, out var rep))
            {
                var known = rep.Scenes.Values.Where(m => m.Known >= t.DivisiveMinKnown).ToList();
                if (known.Count >= 2 && known.Max(m => m.Attachment) >= t.DivisiveLoved && known.Min(m => m.Attachment) <= t.DivisiveDisliked)
                    return SongStanding.Divisive;
            }

            return enough && share >= t.WellLikedShare ? SongStanding.WellLiked : SongStanding.None;
        }

        /// <summary>People who love the song: live (known × attachment) plus the record's core and attached engaged listeners.</summary>
        private double LovedBy(CareerState state, string songKey)
        {
            double love = Listening.LiveCare(state, songKey);
            var rec = Reception.ReleasedRecording(state, songKey);
            if (rec == null) return love;
            foreach (var kv in rec.Scenes)
            {
                double att = Listening.Attach(Tuning.Release, Listening.Appeal(World, state, rec, kv.Key));
                love += kv.Value.Core + kv.Value.Engaged * att;
            }

            return love;
        }

        /// <summary>When people first heard it: its live debut or its release, whichever came first.</summary>
        private static GameDate? FirstHeard(CareerState state, string songKey)
        {
            GameDate? first = state.Repertoire.TryGetValue(songKey, out var e) ? e.DebutOn : null;
            var rec = Reception.ReleasedRecording(state, songKey);
            if (rec?.ReleasedOn != null && (!first.HasValue || rec.ReleasedOn.Value < first.Value)) first = rec.ReleasedOn;
            return first;
        }
    }
}
