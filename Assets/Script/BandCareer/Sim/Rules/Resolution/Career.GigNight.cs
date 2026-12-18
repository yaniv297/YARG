using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One song of tonight's set as the gig night screen goes through it.</summary>
    public sealed class GigNightSong
    {
        public int Position;
        public string SongKey;
        public string Title;
        public SlotMode Mode;
        /// <summary>How the crowd took it. Known from the start for a simulated song; for a played one, once it's been played. Null when it can't be told.</summary>
        public SongTonight Tonight;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// Tonight's set for the gig night screen, with what every simulated song will come to: the same simulated take and
        /// the same reaction PlayGig works out for it (both from the state before the gig). Pure: it changes nothing, and
        /// the gig's result is whatever PlayGig makes of the set later.
        /// </summary>
        public List<GigNightSong> GigNight(CareerState state, GigPlan plan)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            var songs = new List<GigNightSong>();
            for (int i = 0; i < plan.Slots.Count; i++)
            {
                var slot = plan.Slots[i];
                state.Repertoire.TryGetValue(slot.SongKey, out var entry);
                songs.Add(new GigNightSong
                {
                    Position = i + 1,
                    SongKey = slot.SongKey,
                    Title = entry?.Song.Title ?? slot.SongKey,
                    Mode = slot.Mode,
                    Tonight = slot.Mode == SlotMode.Sim ? HowItWillGoDown(state, plan.BookingId, slot.SongKey) : null,
                });
            }

            return songs;
        }

        /// <summary>
        /// How the crowd at today's gig will take a simulated song, worked out exactly as PlayGig does (Reception.Simulate
        /// is seeded by the state, the song and the day, so it's the same take). Null when it can't be told: no gig at a
        /// venue today, or the song can't be simulated.
        /// </summary>
        public SongTonight HowItWillGoDown(CareerState state, int bookingId, string songKey)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (songKey == null || !state.Repertoire.TryGetValue(songKey, out var entry)) return null;
            if (!RepertoireRules.IsEligible(entry, Tuning)) return null;
            var booking = state.Bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null || booking.Status != BookingStatus.Booked || booking.Date != state.Today || booking.VenueId == null) return null;
            var venue = World.City.Venues.FirstOrDefault(v => v.Id == booking.VenueId);
            if (venue == null) return null;

            var perf = Reception.Simulate(World, state, entry);
            var crowd = Attendance.Compute(World, state, venue, state.Today, false);
            var reaction = Reception.React(World, state, crowd, perf, SongMinutes(entry));
            return new SongTonight
            {
                SongKey = songKey,
                Outcome = perf.Outcome,
                Band = Words.ReactionBandOf(Tuning.Words, reaction.Reaction),
                Words = Words.SongCrowd(state, state.NextId, perf, reaction.Reaction, World),
            };
        }
    }

    /// <summary>
    /// The gig night screen's vibe meter: a running feel of the night from each song's reaction band, between nought and
    /// one. Purely for show: the gig's result never reads it. It carries over from song to song, so a dud after two strong
    /// songs hurts less than a dud opener.
    /// </summary>
    public static class GigVibe
    {
        /// <summary>Where the meter sits before the first song.</summary>
        public const double Start = 0.4;

        /// <summary>The level a song of this band pulls the vibe towards.</summary>
        public static double Pull(ReactionBand band)
        {
            switch (band)
            {
                case ReactionBand.Storm: return 1.0;
                case ReactionBand.Warm: return 0.8;
                case ReactionBand.Fine: return 0.58;
                case ReactionBand.Flat: return 0.38;
                case ReactionBand.Poor: return 0.2;
                default: return 0.05;
            }
        }

        /// <summary>
        /// The vibe after one more song. <paramref name="before"/> holds the bands of the songs already heard, in order;
        /// a null band (a song nobody could tell) leaves the vibe where it was.
        /// </summary>
        public static double After(double vibe, IReadOnlyList<ReactionBand?> before, ReactionBand? band)
        {
            if (band == null) return vibe;
            double pull = Pull(band.Value);
            int heard = before?.Count(b => b != null) ?? 0;
            // The opener sets the tone; later songs move it less.
            double weight = heard == 0 ? 0.7 : 0.45;
            if (pull < vibe)
            {
                // Momentum: a crowd that's been won over forgives a dip.
                int streak = 0;
                for (int i = (before?.Count ?? 0) - 1; i >= 0 && before[i] is ReactionBand b && b <= ReactionBand.Warm; i--) streak++;
                if (streak >= 2) weight *= 0.3;
                else if (streak == 1) weight *= 0.6;
            }

            return Math.Max(0, Math.Min(1, vibe + (pull - vibe) * weight));
        }

        /// <summary>The vibe through the night: the level after each song in turn.</summary>
        public static List<double> Through(IReadOnlyList<ReactionBand?> bands)
        {
            var levels = new List<double>();
            var heard = new List<ReactionBand?>();
            double vibe = Start;
            foreach (var band in bands)
            {
                vibe = After(vibe, heard, band);
                heard.Add(band);
                levels.Add(vibe);
            }

            return levels;
        }

        /// <summary>The word beside the meter.</summary>
        public static string Words(double vibe)
        {
            var levels = GigNightWordTemplates.VibeLevels;
            int at = (int) Math.Floor(Math.Max(0, Math.Min(0.999, vibe)) * levels.Length);
            return levels[at];
        }
    }
}
