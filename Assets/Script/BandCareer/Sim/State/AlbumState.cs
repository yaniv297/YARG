using System.Collections.Generic;

namespace BandCareer.Sim
{
    public enum ProjectStatus
    {
        InDevelopment,
        Finalised,
        Released,
    }

    /// <summary>
    /// An EP or album in the making (specs/S3-albums.md "Album projects"). It only points at recordings: a single that
    /// goes on the album is the same recording with the same history. Editable until finalised; the recordings made for it
    /// that don't end up on the tracklist stay in the save for good.
    /// </summary>
    public sealed class AlbumProject
    {
        public int Id;
        public string Title;
        /// <summary>EP or Album, the player's choice (a guideline checked on count and duration together).</summary>
        public ReleaseKind Format;
        public GameDate StartedOn;
        /// <summary>The recordings made (or re-taken) for it, in the order they were made.</summary>
        public List<int> Recordings = new List<int>();
        /// <summary>The running order: recording ids, its own and any the player added (released singles included).</summary>
        public List<int> Tracks = new List<int>();
        /// <summary>Singles released from it before the album, release ids.</summary>
        public List<int> AdvanceSingles = new List<int>();
        /// <summary>An image reference (a file the player chose, or a track's album art). The Sim never reads it.</summary>
        public string Artwork;
        /// <summary>InDevelopment or Finalised; Released is derived from the release date (<see cref="StatusOn"/>).</summary>
        public ProjectStatus Status;
        /// <summary>The last studio day booked for it.</summary>
        public GameDate? LastSessionOn;
        public GameDate? ReleaseDate;
        public int? ReleaseId;

        public ProjectStatus StatusOn(GameDate today) =>
            Status == ProjectStatus.Finalised && ReleaseDate.HasValue && ReleaseDate.Value <= today ? ProjectStatus.Released : Status;

        internal AlbumProject Copy() => new AlbumProject
        {
            Id = Id, Title = Title, Format = Format, StartedOn = StartedOn, Recordings = StateCopy.List(Recordings, x => x),
            Tracks = StateCopy.List(Tracks, x => x), AdvanceSingles = StateCopy.List(AdvanceSingles, x => x), Artwork = Artwork,
            Status = Status, LastSessionOn = LastSessionOn, ReleaseDate = ReleaseDate, ReleaseId = ReleaseId,
        };
    }

    /// <summary>
    /// The album's own listeners, on its release (S3). Per scene and sparse like <see cref="RecordingAudience"/>. Filled by
    /// the weekly album model (T42); a single's release has none.
    /// </summary>
    public sealed class AlbumListening
    {
        public Dictionary<string, AlbumAudience> Scenes = new Dictionary<string, AlbumAudience>();
        /// <summary>Whole-record plays plus sampler sessions, one entry per Monday since release.</summary>
        public List<int> WeeklyListens = new List<int>();
        public long TotalListens;
        public int PeakListens;
        public int PeakWeek;
        public int FansWon;

        internal AlbumListening Copy() => new AlbumListening
        {
            Scenes = StateCopy.Dict(Scenes, a => a?.Copy()), WeeklyListens = StateCopy.List(WeeklyListens, x => x),
            TotalListens = TotalListens, PeakListens = PeakListens, PeakWeek = PeakWeek, FansWon = FansWon,
        };
    }

    /// <summary>One scene's people and one album. People, not listens.</summary>
    public sealed class AlbumAudience
    {
        /// <summary>People who tried it from the top and stopped early.</summary>
        public double Samplers;
        /// <summary>Whole-record listeners who still come back to it.</summary>
        public double Committed;
        /// <summary>A lasting devoted core; drifts very slowly.</summary>
        public double Core;
        /// <summary>Contacts waiting for next Monday.</summary>
        public double Pending;
        public int LastListens;

        internal AlbumAudience Copy() => new AlbumAudience
        {
            Samplers = Samplers, Committed = Committed, Core = Core, Pending = Pending, LastListens = LastListens,
        };
    }
}
