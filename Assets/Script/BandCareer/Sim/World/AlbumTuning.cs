namespace BandCareer.Sim
{
    /// <summary>
    /// S3 numbers: album projects, formats, the album profile and track suggestions (specs/S3-albums.md).
    /// Placeholders, tuned with CareerSim. Mirrored in tuning.json "album". Later S3 tickets add their own fields here.
    /// </summary>
    public sealed class AlbumTuning
    {
        // ---- Formats (guidelines, checked on track count and duration together) ----
        public AlbumFormats Formats = new AlbumFormats();
        /// <summary>Minutes counted for a track whose song length is unknown. Placeholder.</summary>
        public double DefaultTrackMinutes = 4;

        // ---- Album projects and the studio ----
        /// <summary>Studio days per track recorded for a project. A session starts today and runs on consecutive days.</summary>
        public double StudioDaysPerTrack = 1;
        /// <summary>Fixed price per track recorded (a re-take is a track too).</summary>
        public int TrackCost = 200;

        // ---- Track picking ----
        /// <summary>At most this many tracks by one original artist: suggestions never go past it.</summary>
        public int MaxTracksPerArtist = 3;
        /// <summary>
        /// When true the tracklist itself refuses a track past MaxTracksPerArtist. False (Yaniv, 12-15): the cap only shapes
        /// suggestions, and a tracklist past it just gets a note.
        /// </summary>
        public bool EnforceArtistCap = false;
        /// <summary>Suggestions start once the tracklist has this many songs.</summary>
        public int SuggestAfterTracks = 3;
        public int SuggestCount = 10;
        public SuggestTuning Suggest = new SuggestTuning();

        // ---- Album profile ----
        /// <summary>Extra weight on the opener, the singles and the closer in the profile's averages.</summary>
        public double FaceWeight = 1.5;
        public AlbumProfileTuning Profile = new AlbumProfileTuning();
    }

    public sealed class AlbumFormats
    {
        public FormatRange Single = new FormatRange { MinTracks = 1, MaxTracks = 2, MinMinutes = 3, MaxMinutes = 12 };
        public FormatRange Ep = new FormatRange { MinTracks = 3, MaxTracks = 6, MinMinutes = 12, MaxMinutes = 30 };
        public FormatRange Album = new FormatRange { MinTracks = 8, MaxTracks = 14, MinMinutes = 30, MaxMinutes = 65 };
    }

    public sealed class FormatRange
    {
        public int MinTracks;
        public int MaxTracks;
        public double MinMinutes;
        public double MaxMinutes;
    }

    /// <summary>Thresholds that turn the album profile into words (0..10 attribute scale). Placeholders.</summary>
    public sealed class AlbumProfileTuning
    {
        /// <summary>An average at or above this is a trait of the record ("a sad record").</summary>
        public double HighAverage = 6.5;
        /// <summary>An average at or below this is a trait too, for the few attributes whose low end has a sound ("quiet").</summary>
        public double LowAverage = 3.5;
        /// <summary>Spread (length-weighted standard deviation) at or above this counts as varied.</summary>
        public double HighVariation = 2.5;
        /// <summary>Energy spread at or below this, with nothing else varied, is a record that holds one mood.</summary>
        public double LowVariation = 1.0;
        /// <summary>Energy change from the first track to the last (regression slope over the running time) for a build or a wind-down.</summary>
        public double BuildSlope = 4.0;
        /// <summary>Share of the attributes that must be varied for a record to read as eclectic (range as its sound).</summary>
        public double EclecticShare = 0.35;
        /// <summary>For an arc: the peak sits between these points of the running time, and both ends are this far below it.</summary>
        public double ArcFrom = 0.25;
        public double ArcTo = 0.75;
        public double ArcDrop = 3.0;
        /// <summary>Average track length at or below this (with at least ShortSongsMinTracks tracks) reads as short, direct songs.</summary>
        public double ShortTrackMinutes = 3.0;
        public int ShortSongsMinTracks = 6;
        /// <summary>Average track length at or above this reads as long pieces.</summary>
        public double LongTrackMinutes = 7.0;
    }

    /// <summary>How track suggestions measure fit (specs/S3-albums.md "Track picking"). Placeholders.</summary>
    public sealed class SuggestTuning
    {
        /// <summary>Each attribute's allowed distance is max(MinSpread, SpreadAllowance x the album's variation in it).</summary>
        public double MinSpread = 1.5;
        public double SpreadAllowance = 1.0;
        /// <summary>Each attribute's weight is 1 + DistinctWeight x how far the album's average is from the middle (0..1).</summary>
        public double DistinctWeight = 2.0;
        /// <summary>A song fits when its root-mean-square distance (in allowed spreads) is at most this.</summary>
        public double MaxDistance = 1.6;
        /// <summary>The album's best scenes considered, and how much fitting them pulls a song up the list.</summary>
        public int Scenes = 2;
        public double SceneWeight = 0.5;
        /// <summary>A song fitting one of the album's best scenes at least this much can be suggested for that crowd.</summary>
        public double SceneReasonFit = 0.3;
    }
}
