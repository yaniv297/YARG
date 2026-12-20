using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One change in how many are watching, and why, in words.</summary>
    public sealed class CrowdChange
    {
        public int Delta;
        public string Why;
    }

    /// <summary>
    /// How many people are watching a festival set, song by song (Yaniv, 2026-12-20: "literally how many people are watching,
    /// and it changes... because you play well, you don't play well, they like the set, but also because of other sets in the
    /// festival... Most people will stay the set unless it's not good"). The band's own fans stay. The festival-goers who
    /// wandered in mostly stay too; a song that falls flat loses some of them, a song that goes down well pulls more in from
    /// the field. Once in a set another stage starts a real act and some leave for it, and in a longer set another stage's act
    /// finishes and some of its crowd wanders over. The gig night shows it as the songs go; the gig counts the same steps.
    /// Pure: the same save, booking and reactions give the same crowd every time.
    /// </summary>
    public sealed class FestivalCrowdFlow
    {
        /// <summary>Below this a song loses festival-goers; above <see cref="Pulls"/> it pulls more in. Between, they stay.</summary>
        public const double Loses = 0.25, Pulls = 0.4;

        private sealed class OtherSet
        {
            public bool Starts;
            public string Act;
            public string Stage;
            public double Power;
        }

        public readonly int Capacity;
        public readonly double Fans;
        public double Curious { get; private set; }
        public readonly double CuriousAtStart;
        /// <summary>Watching when the band came on, then after each song.</summary>
        public readonly List<int> Counts = new List<int>();
        public readonly List<CrowdChange> Changes = new List<CrowdChange>();
        private readonly List<double> _curious = new List<double>();
        private readonly List<(int after, OtherSet set)> _others = new List<(int, OtherSet)>();
        private int _songs;

        public int Watching => (int) Math.Round(Fans + Curious);
        public int Peak => Counts.Max();

        internal FestivalCrowdFlow(int capacity, double fans, double curious)
        {
            Capacity = capacity;
            Fans = fans;
            Curious = CuriousAtStart = curious;
            Counts.Add(Watching);
            _curious.Add(curious);
        }

        internal void Other(int afterSong, bool starts, string act, string stage, double power) =>
            _others.Add((afterSong, new OtherSet { Starts = starts, Act = act, Stage = stage, Power = power }));

        /// <summary>A song is over and went down <paramref name="reaction"/> (0..1): who left, who came, and why.</summary>
        public List<CrowdChange> Step(double reaction)
        {
            var now = new List<CrowdChange>();
            double space = Math.Max(0, Capacity - Fans - Curious);

            if (reaction < Loses)
            {
                double lost = Curious * (Loses - reaction) / Loses * 0.18;
                Move(now, -lost, reaction < Loses / 2 ? "People are drifting off to the other stages." : "A few people have wandered off.");
            }
            else if (reaction >= Pulls)
            {
                double came = space * (reaction - Pulls) * 0.35;
                Move(now, came, reaction >= 0.6 ? "Word's going round the field, and people keep coming." : "A few more have wandered over from the bar.");
            }

            foreach (var o in _others.Where(x => x.after == _songs).Select(x => x.set).ToList())
            {
                if (o.Starts)
                {
                    // A real act starting elsewhere: some of the passers-by go, fewer the better it's going here.
                    double pull = (0.08 + 0.3 * o.Power) * Math.Max(0.2, 1.2 - reaction);
                    Move(now, -Curious * Math.Min(0.6, pull), "Some of them went off to catch " + o.Act + " on the " + o.Stage + ".");
                }
                else
                {
                    double came = Math.Max(0, Capacity - Fans - Curious) * 0.12 * (0.4 + reaction);
                    Move(now, came, o.Act + " have finished on the " + o.Stage + ", and some of their crowd wandered over.");
                }
            }

            _songs++;
            Counts.Add(Watching);
            _curious.Add(Curious);
            Changes.AddRange(now);
            return now;
        }

        private void Move(List<CrowdChange> changes, double by, string why)
        {
            double before = Curious;
            Curious = Math.Max(0, Math.Min(Capacity - Fans, Curious + by));
            int delta = (int) Math.Round(Curious) - (int) Math.Round(before);
            if (delta != 0) changes.Add(new CrowdChange { Delta = delta, Why = why });
        }

        /// <summary>The crowd as the gig counts it: the band's fans, and the festival-goers who watched, on average, through the set.</summary>
        public Crowd Watched(Crowd came)
        {
            double average = _curious.Average();
            double factor = CuriousAtStart <= 0 ? 0 : average / CuriousAtStart;
            var c = new Crowd { VenueId = came.VenueId, Capacity = came.Capacity, Breakdown = came.Breakdown };
            foreach (var s in came.Segments)
                c.Segments.Add(new CrowdSegment { SceneId = s.SceneId, Group = s.Group, Count = s.Group == CrowdGroup.Curious ? (int) Math.Round(s.Count * factor) : s.Count });
            c.Demand = c.Attendance;
            return c;
        }
    }

    public sealed partial class Career
    {
        /// <summary>
        /// The crowd at a festival set as the band comes on, with the other stages' acts that will start or finish during a set
        /// of <paramref name="songs"/> songs. Null for any other gig.
        /// </summary>
        public FestivalCrowdFlow CrowdFlowFor(CareerState before, Booking booking, Crowd crowd, int songs)
        {
            if (booking?.Festival == null || crowd == null) return null;
            var f = World.Festival(booking.Festival);
            if (f == null) return null;
            double curious = crowd.Count(CrowdGroup.Curious);
            var flow = new FestivalCrowdFlow(crowd.Capacity, crowd.Attendance - curious, curious);

            var day = Poster(before, f.Id, booking.Date.Calendar.Year).Days.FirstOrDefault(d => d.Date == booking.Date);
            if (day == null || songs < 3) return flow;
            var rng = Rng.For(before.Seed, "festival-crowd", booking.Id);
            var others = new List<(string act, string stage, double power, int line)>();
            foreach (var ps in day.Stages)
            {
                if (booking.VenueId == "fest-" + f.Id + "-" + ps.StageId) continue;
                var stage = f.Stage(ps.StageId);
                for (int i = 0; i < ps.Keys.Count; i++)
                {
                    string key = ps.Keys[i];
                    if (key == null || !(before.MusicWorld?.Artists?.TryGetValue(key, out var wa) ?? false)) continue;
                    double stageSize = stage == null ? 0.5 : Math.Min(1, stage.Capacity / (double) Math.Max(1, crowd.Capacity) / 4);
                    others.Add((ps.Acts[i], stage?.Name ?? "other stage", Math.Min(1, wa.Heat * 0.7 + stageSize * 0.3), i));
                }
            }

            if (others.Count == 0) return flow;
            others = others.OrderByDescending(o => o.power).ThenBy(o => o.act, StringComparer.Ordinal).ToList();

            // Nobody clashes with a headliner; anyone else has one act start against them, one of the bigger names on that day.
            if (!booking.Headline)
            {
                var start = others[rng.Int(0, Math.Min(3, others.Count))];
                flow.Other(rng.Int(1, songs - 1), true, start.act, start.stage, start.power);
            }

            if (songs >= 6)
            {
                var done = others[rng.Int(0, others.Count)];
                int at = rng.Int(1, songs - 1);
                flow.Other(at, false, done.act, done.stage, done.power);
            }

            return flow;
        }
    }
}
