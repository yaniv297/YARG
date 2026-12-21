using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>A command's result: the new state plus what happened.</summary>
    public sealed class Outcome<T>
    {
        public CareerState State;
        public T Value;

        public Outcome(CareerState state, T value)
        {
            State = state;
            Value = value;
        }
    }

    // ---- Crowd (Attendance builds it, Reception and Resolution read it) ----

    public enum CrowdGroup
    {
        Friends,
        Devoted,
        Casual,
        Local,
        /// <summary>FANS-devotion T88: established fans, between casual and devoted. Appended so saved values keep their meaning.</summary>
        Established,
        /// <summary>T136: friends that fans brought along after an earlier gig. New to the band.</summary>
        Brought,
        /// <summary>T136: people who came because others were talking about the band. New to the band, not this venue's regulars.</summary>
        Curious,
    }

    /// <summary>A part of the admitted crowd: one scene × one group. Friends have no scene.</summary>
    public sealed class CrowdSegment
    {
        public string SceneId;
        public CrowdGroup Group;
        public int Count;

        public bool IsFan => Group == CrowdGroup.Devoted || Group == CrowdGroup.Established || Group == CrowdGroup.Casual;
        /// <summary>Not a fan and not a mate: venue regulars, friends of fans, curious newcomers.</summary>
        public bool IsStranger => SceneId != null && !IsFan && Group != CrowdGroup.Friends;
    }

    public sealed class Crowd
    {
        public string VenueId;
        public int Capacity;
        /// <summary>People who wanted to come (after noise, before capacity).</summary>
        public int Demand;
        /// <summary>The admitted segments. Reactions and conversions only ever use these.</summary>
        public List<CrowdSegment> Segments = new List<CrowdSegment>();
        public Breakdown Breakdown;

        /// <summary>
        /// T170: on a forecast away from home, the likely range of the crowd (about one night in ten below Low, one in ten above
        /// High): people who only know the records are the uncertain part; fans there and the city's live standing are not.
        /// Equal to the attendance where nothing is uncertain.
        /// </summary>
        public int Low, High;

        public int Attendance => Segments.Sum(s => s.Count);
        public int TurnedAway => System.Math.Max(0, Demand - Attendance);
        public bool SoldOut => Demand > Capacity && Attendance >= Capacity;

        public int Count(CrowdGroup group, string sceneId = null) =>
            Segments.Where(s => s.Group == group && (sceneId == null || s.SceneId == sceneId)).Sum(s => s.Count);
    }

    // ---- Slots (the game reports raw results, PerformanceRules classifies them) ----

    public enum SlotMode
    {
        Play,
        Sim,
    }

    public sealed class SlotPlan
    {
        public string SongKey;
        public SlotMode Mode;
    }

    public sealed class GigPlan
    {
        public int BookingId;
        public List<SlotPlan> Slots = new List<SlotPlan>();
    }

    /// <summary>What YARG reported for one PLAY slot (the last attempt if it was restarted).</summary>
    public sealed class RawSlotResult
    {
        public string SongKey;
        /// <summary>False when the gig was quit before this song started.</summary>
        public bool Started = true;
        public bool ReachedEnd = true;
        public bool Skipped;
        /// <summary>A real fail happened (the player then continued with no-fail from the fail screen).</summary>
        public bool RealFail;
        /// <summary>1.0 = normal speed.</summary>
        public double Speed = 1.0;
        /// <summary>At least one human (not a bot) played it.</summary>
        public bool AnyHuman = true;
        /// <summary>The best human result, 0..1.</summary>
        public double BestHumanPercent;
        public bool BestHumanFullCombo;
        /// <summary>The best human result had YARG's gold stars.</summary>
        public bool BestHumanGoldStars;
    }

    public enum SlotOutcome
    {
        Performed,
        Rough,
        Slowed,
        Skipped,
        NotReached,
        Simulated,
    }

    /// <summary>A song as the crowd heard it: a classified manual slot, or a simulated one.</summary>
    public sealed class SongPerformance
    {
        public string SongKey;
        public SlotOutcome Outcome;
        /// <summary>0..1 (for Simulated, the figure drawn from ability).</summary>
        public double Percent;
        public bool FullCombo;
        public bool GoldStars;
    }

    public sealed class SegmentReaction
    {
        public CrowdSegment Segment;
        /// <summary>Reaction without familiarity (what attachment learns from).</summary>
        public double Base;
        public double Familiar;
        /// <summary>Clamped −1..+1.</summary>
        public double Total;
    }

    public sealed class SongReaction
    {
        public string SongKey;
        public SlotOutcome Outcome;
        /// <summary>Weight in the gig reaction: the song's length, or skipMinutes for a skip.</summary>
        public double Minutes;
        /// <summary>Headcount-weighted mean of the segments, −1..+1.</summary>
        public double Reaction;
        public List<SegmentReaction> Segments = new List<SegmentReaction>();
        public Breakdown Breakdown;
    }
}
