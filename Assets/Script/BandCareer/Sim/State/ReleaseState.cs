using System.Collections.Generic;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    /// <summary>
    /// A recording of one song from one studio session. Its listening history belongs here, never to a release,
    /// so the same recording can later sit on a single, an album and a compilation (specs/S2-singles.md).
    /// </summary>
    public sealed class Recording
    {
        public int Id;
        public string SongKey;
        public GameDate RecordedOn;
        /// <summary>The take the recording was made from, 0..1.</summary>
        public double TakePercent;
        public bool TakeFullCombo;
        public bool TakeSimulated;
        /// <summary>Appeal points from the take and the studio (small on purpose).</summary>
        public double Quality;
        /// <summary>The first release it came out on, and that release's date.</summary>
        public int? FirstReleaseId;
        public GameDate? ReleasedOn;
        /// <summary>Was it the B-side of its first release.</summary>
        public bool BSide;

        /// <summary>scene id -> who has heard it there. Sparse: no entry = nobody in that scene has.</summary>
        public Dictionary<string, RecordingAudience> Scenes = new Dictionary<string, RecordingAudience>();
        /// <summary>Weekly listens, one entry per Monday since release.</summary>
        public List<int> WeeklyListens = new List<int>();
        public long TotalListens;
        public int FansWon;
        public int Sparks;
        public int PeakListens;
        public int PeakWeek;
        /// <summary>0..100, from the people who currently care about the song.</summary>
        public double Popularity;

        [JsonIgnore] public int LastListens => WeeklyListens.Count == 0 ? 0 : WeeklyListens[WeeklyListens.Count - 1];

        public bool IsOut(GameDate today) => ReleasedOn.HasValue && ReleasedOn.Value <= today;

        public RecordingAudience In(string sceneId)
        {
            if (!Scenes.TryGetValue(sceneId, out var a))
            {
                a = new RecordingAudience();
                Scenes[sceneId] = a;
            }

            return a;
        }

        internal Recording Copy() => new Recording
        {
            Id = Id, SongKey = SongKey, RecordedOn = RecordedOn, TakePercent = TakePercent, TakeFullCombo = TakeFullCombo,
            TakeSimulated = TakeSimulated, Quality = Quality, FirstReleaseId = FirstReleaseId, ReleasedOn = ReleasedOn,
            BSide = BSide, Scenes = StateCopy.Dict(Scenes, a => a?.Copy()), WeeklyListens = StateCopy.List(WeeklyListens, x => x),
            TotalListens = TotalListens, FansWon = FansWon, Sparks = Sparks, PeakListens = PeakListens, PeakWeek = PeakWeek,
            Popularity = Popularity,
        };
    }

    /// <summary>One scene's people and one recording. People, not listens: only new people count as exposure.</summary>
    public sealed class RecordingAudience
    {
        /// <summary>The band's fans (anywhere) who have heard it.</summary>
        public double FansHeard;
        /// <summary>Other people who have heard it.</summary>
        public double PublicAware;
        /// <summary>People who liked it and still come back to it.</summary>
        public double Engaged;
        /// <summary>A lasting core of people who love it; they drift away very slowly.</summary>
        public double Core;
        /// <summary>Contacts waiting for next Monday: word of mouth, live play, sparks.</summary>
        public double Pending;
        public int LastListens;
        public int LastNewListeners;

        internal RecordingAudience Copy() => new RecordingAudience
        {
            FansHeard = FansHeard, PublicAware = PublicAware, Engaged = Engaged, Core = Core, Pending = Pending,
            LastListens = LastListens, LastNewListeners = LastNewListeners,
        };
    }

    public enum ReleaseKind
    {
        Single,
    }

    public sealed class Release
    {
        public int Id;
        public ReleaseKind Kind;
        public string Title;
        public GameDate Date;
        public int ASide;
        public int? BSide;
        public bool Reported;

        internal Release Copy() => new Release { Id = Id, Kind = Kind, Title = Title, Date = Date, ASide = ASide, BSide = BSide, Reported = Reported };
    }

    public enum PromotionKind
    {
        CampaignSmall,
        CampaignBig,
        Video,
        RadioPitch,
    }

    public sealed class Promotion
    {
        public int Id;
        public int RecordingId;
        public PromotionKind Kind;
        /// <summary>The first day it works: the booking day, or the release day if that's later.</summary>
        public GameDate Start;
        public int Cost;

        internal Promotion Copy() => new Promotion { Id = Id, RecordingId = RecordingId, Kind = Kind, Start = Start, Cost = Cost };
    }

    /// <summary>A recording on a scene station's playlist.</summary>
    public sealed class Airplay
    {
        public string SceneId;
        public int RecordingId;
        public GameDate AddedOn;
        public int Weeks;
        public bool Pitched;
        public GameDate? DroppedOn;
        [JsonIgnore] public bool OnAir => !DroppedOn.HasValue;

        internal Airplay Copy() => new Airplay
        {
            SceneId = SceneId, RecordingId = RecordingId, AddedOn = AddedOn, Weeks = Weeks, Pitched = Pitched, DroppedOn = DroppedOn,
        };
    }
}
