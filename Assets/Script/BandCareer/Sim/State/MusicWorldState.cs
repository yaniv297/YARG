using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// The music world of one save (Yaniv, 2026-12-20): which real artists are about and how hot they are, the real songs
    /// they've put out, and the news. Set up on the first Monday and kept, never rolled again.
    /// </summary>
    public sealed class MusicWorldState
    {
        public Dictionary<string, WorldArtist> Artists = new Dictionary<string, WorldArtist>();
        public List<WorldRelease> Releases = new List<WorldRelease>();
        public List<WorldNews> News = new List<WorldNews>();
        public int NextId = 1;

        public MusicWorldState Copy() => new MusicWorldState
        {
            Artists = StateCopy.Dict(Artists, a => a?.Copy()),
            Releases = StateCopy.List(Releases, r => r?.Copy()),
            News = StateCopy.List(News, n => n?.Copy()),
            NextId = NextId,
        };
    }

    public sealed class WorldArtist
    {
        /// <summary>Making records and playing. False: on a break, or split up.</summary>
        public bool Active;
        public bool SplitUp;
        /// <summary>0 to 1: how much people care about them right now.</summary>
        public double Heat;

        public WorldArtist Copy() => (WorldArtist) MemberwiseClone();
    }

    /// <summary>A real song a real artist has put out in this save. Its weekly listens follow from Peak and its age.</summary>
    public sealed class WorldRelease
    {
        public int Id;
        public string ArtistKey, Title;
        public GameDate Out;
        /// <summary>Its best week's listens, settled the day it comes out.</summary>
        public int Peak;

        public WorldRelease Copy() => (WorldRelease) MemberwiseClone();
    }

    public static class WorldNewsKinds
    {
        public const string Single = "single", Hit = "hit", NumberOne = "numberOne", Break = "break", Comeback = "comeback",
            Split = "split", Scandal = "scandal";
    }

    /// <summary>A line of music news. Only what happened is kept; the screen puts it in words.</summary>
    public sealed class WorldNews
    {
        public int Id;
        public GameDate Day;
        public string Kind, ArtistKey, Title;

        public WorldNews Copy() => (WorldNews) MemberwiseClone();
    }
}
