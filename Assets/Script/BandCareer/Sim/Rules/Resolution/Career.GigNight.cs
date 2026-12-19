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
                    Tonight = slot.Mode == SlotMode.Sim ? HowItWillGoDown(state, plan.BookingId, slot.SongKey, i == plan.Slots.Count - 1) : null,
                });
            }

            return songs;
        }

        /// <summary>
        /// How the crowd at today's gig will take a simulated song, worked out exactly as PlayGig does (Reception.Simulate
        /// is seeded by the state, the song and the day, so it's the same take). Null when it can't be told: no gig at a
        /// venue today, or the song can't be simulated.
        /// </summary>
        public SongTonight HowItWillGoDown(CareerState state, int bookingId, string songKey, bool closer = false)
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
            var reaction = Reception.React(World, state, crowd, perf, SongMinutes(entry), closer);
            return new SongTonight
            {
                SongKey = songKey,
                FansKnow = OnTheNewRecord(state, booking, songKey) && reaction.Reaction >= 0 || FansKnow(state, songKey, reaction.Reaction),
                Outcome = perf.Outcome,
                Reaction = reaction.Reaction,
                Band = Words.ReactionBandOf(Tuning.Words, reaction.Reaction),
                Words = Words.SongCrowd(state, state.NextId, perf, reaction.Reaction, World),
            };
        }
    }

    /// <summary>
    /// The gig night screen's vibe meter, nought to one: the crowd's running mood, the same one the gig's momentum follows
    /// (SetOrder.MoodAfter), shown from Start. It rises readily and falls slowly, and the opener sets the tone, so a dud
    /// after two strong songs hurts less than a dud opener.
    /// </summary>
    public static class GigVibe
    {
        /// <summary>Where the meter sits before the first song (the mood's start, reception.setOrder.moodStart).</summary>
        public const double Start = 0.4;

        /// <summary>A reaction typical of each band, for when only the band is known.</summary>
        public static double Typical(ReactionBand band)
        {
            switch (band)
            {
                case ReactionBand.Storm: return 0.6;
                case ReactionBand.Warm: return 0.4;
                case ReactionBand.Fine: return 0.2;
                case ReactionBand.Flat: return 0;
                case ReactionBand.Poor: return -0.2;
                default: return -0.45;
            }
        }

        /// <summary>
        /// The vibe after one more song with this reaction, by the gig's own mood rule. <paramref name="heardBefore"/> counts
        /// the songs already told (0 = the opener). A null reaction (a song nobody could tell) leaves the vibe where it was.
        /// </summary>
        public static double After(SetOrderTuning t, double vibe, int heardBefore, double? reaction, bool fansKnow = false)
        {
            if (reaction == null) return vibe;
            double mood = SetOrder.MoodAfter(t, vibe - Start + t.MoodStart, reaction.Value, heardBefore == 0);
            double after = Math.Max(0, Math.Min(1, Start + mood - t.MoodStart));
            return fansKnow ? Math.Max(vibe, after) : after;
        }

        /// <summary>
        /// The vibe after one more song when only its band is known (a typical reaction for the band, default tuning).
        /// <paramref name="before"/> holds the bands of the songs already heard, in order.
        /// </summary>
        public static double After(double vibe, IReadOnlyList<ReactionBand?> before, ReactionBand? band) =>
            After(new SetOrderTuning(), vibe, before?.Count(b => b != null) ?? 0, band == null ? (double?) null : Typical(band.Value));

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
