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

        /// <summary>True once the player has named it. A record can go without a name until it comes out.</summary>
        public bool HasName() => !string.IsNullOrWhiteSpace(Title);

        /// <summary>The name, or "The new EP" / "The new album" while it has none (lower case for the middle of a sentence).</summary>
        public string DisplayName(bool capital = true) =>
            HasName() ? Title : (capital ? "The new " : "the new ") + (Format == ReleaseKind.EP ? "EP" : "album");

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
        /// <summary>
        /// The album track (recording id) that ended up with more engaged listeners than every single from the album, once
        /// per album; null until it happens.
        /// </summary>
        public int? SurpriseFavourite;
        public GameDate? SurpriseOn;

        public AlbumAudience In(string sceneId)
        {
            if (!Scenes.TryGetValue(sceneId, out var a))
            {
                a = new AlbumAudience();
                Scenes[sceneId] = a;
            }

            return a;
        }

        internal AlbumListening Copy() => new AlbumListening
        {
            Scenes = StateCopy.Dict(Scenes, a => a?.Copy()), WeeklyListens = StateCopy.List(WeeklyListens, x => x),
            TotalListens = TotalListens, PeakListens = PeakListens, PeakWeek = PeakWeek, FansWon = FansWon,
            SurpriseFavourite = SurpriseFavourite, SurpriseOn = SurpriseOn,
        };
    }

    /// <summary>One scene's people and one album. People, not listens.</summary>
    public sealed class AlbumAudience
    {
        /// <summary>The band's fans (anywhere) who have tried it.</summary>
        public double FansHeard;
        /// <summary>Other people who have tried it. FansHeard + PublicHeard never exceed the scene's world size.</summary>
        public double PublicHeard;
        /// <summary>People who tried it from the top and stopped early.</summary>
        public double Samplers;
        /// <summary>Whole-record listeners who still come back to it.</summary>
        public double Committed;
        /// <summary>A lasting devoted core; drifts very slowly.</summary>
        public double Core;
        /// <summary>Everyone who ever committed to it (T44: the share still with it is how much its listeners kept caring).</summary>
        public double CommittedEver;
        /// <summary>Contacts waiting for next Monday.</summary>
        public double Pending;
        public int LastListens;
        /// <summary>This week's new whole-record listeners and new samplers (the album page and the breakdown).</summary>
        public double LastNewCommitted;
        public double LastNewSamplers;

        internal AlbumAudience Copy() => new AlbumAudience
        {
            FansHeard = FansHeard, PublicHeard = PublicHeard, Samplers = Samplers, Committed = Committed, Core = Core, CommittedEver = CommittedEver, Pending = Pending,
            LastListens = LastListens, LastNewCommitted = LastNewCommitted, LastNewSamplers = LastNewSamplers,
        };
    }

    /// <summary>
    /// How an EP or album is seen (specs/S3-albums.md "Album standing"): the original critical reception and, later, its
    /// retrospective standing and the reassessment checkpoints already run. Null on a release until there's something to say.
    /// Hidden numbers, words only.
    /// </summary>
    public sealed class AlbumStanding
    {
        /// <summary>The original reception: reach-weighted mean verdict of its reviews (0..1); null with no reviews.</summary>
        public double? Reception;
        /// <summary>Its standing now, after reassessment (0..1); null until the first checkpoint (T44).</summary>
        public double? Retrospective;
        /// <summary>Reassessment checkpoints already run, in years after release (3, 5, 10).</summary>
        public List<int> Checkpoints = new List<int>();
        /// <summary>Everyone who had committed to it at the last look (a year after release, then each checkpoint): rediscovery is who came after.</summary>
        public double? Baseline;
        /// <summary>What each checkpoint found (the designer breakdown and the album story). Internal; an article only when Story is set.</summary>
        public List<Reassessment> Reassessments = new List<Reassessment>();

        internal AlbumStanding Copy() => new AlbumStanding
        {
            Reception = Reception, Retrospective = Retrospective, Checkpoints = StateCopy.List(Checkpoints, x => x), Baseline = Baseline,
            Reassessments = StateCopy.List(Reassessments, x => x?.Copy()),
        };
    }

    /// <summary>Why a reassessment was worth an article.</summary>
    public enum ReassessmentStory
    {
        None,
        /// <summary>Its standing rose clearly from where it was.</summary>
        Rose,
        /// <summary>Its standing fell clearly.</summary>
        Fell,
        /// <summary>It has become the band's defining work.</summary>
        Defining,
    }

    /// <summary>One reassessment checkpoint and its inputs (specs/S3-albums.md "Retrospective reassessment"). Shares, never sales.</summary>
    public sealed class Reassessment
    {
        /// <summary>Years after release (3, 5 or 10).</summary>
        public int Years;
        public GameDate Date;
        /// <summary>Its standing before (retrospective, else reception) and after, 0..1.</summary>
        public double? Before;
        public double After;
        /// <summary>Share of the people who ever committed to it still with it (committed + core), 0..1.</summary>
        public double Caring;
        /// <summary>Share of its tracks' listeners in their lasting core, 0..1.</summary>
        public double Attachment;
        /// <summary>Share of its committed listeners who arrived since the last look, 0..1.</summary>
        public double Rediscovery;
        /// <summary>The press judging it again now, without the buzz of the time: interest-weighted mean verdict, 0..1.</summary>
        public double Reconsideration;
        /// <summary>How it relates to what came after, 0..1: a record later work grew from, or the peak nothing matched.</summary>
        public double Development;
        public ReassessmentStory Story;
        /// <summary>The publication that would write the article (null without a story).</summary>
        public string PublicationId;

        internal Reassessment Copy() => new Reassessment
        {
            Years = Years, Date = Date, Before = Before, After = After, Caring = Caring, Attachment = Attachment, Rediscovery = Rediscovery,
            Reconsideration = Reconsideration, Development = Development, Story = Story, PublicationId = PublicationId,
        };
    }
}
