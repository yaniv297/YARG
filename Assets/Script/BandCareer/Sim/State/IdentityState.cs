using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// The band's identities (specs/S3-albums.md "Identities and eras"). The current direction is derived from what the band
    /// makes now and never stored; the public identity and the eras are kept here. Filled by the identity rules (T45).
    /// </summary>
    public sealed class BandIdentity
    {
        /// <summary>attribute id -> 0..10: what most people know the band for. Empty until a release has reached people.</summary>
        public Dictionary<string, double> Public = new Dictionary<string, double>();
        /// <summary>The band's history, oldest first. Recognised in hindsight after sustained change.</summary>
        public List<Era> Eras = new List<Era>();

        internal BandIdentity Copy() => new BandIdentity
        {
            Public = StateCopy.Dict(Public, x => x), Eras = StateCopy.List(Eras, e => e?.Copy()),
        };
    }

    /// <summary>A stretch of the body of work with a consistent sound across all 22 attributes.</summary>
    public sealed class Era
    {
        public int Id;
        public GameDate Start;
        /// <summary>Null while it is the current era.</summary>
        public GameDate? End;
        /// <summary>The releases that define it, release ids in order.</summary>
        public List<int> Releases = new List<int>();
        public string Name;
        /// <summary>The player renamed it; an automatic name never replaces theirs.</summary>
        public bool Renamed;

        internal Era Copy() => new Era
        {
            Id = Id, Start = Start, End = End, Releases = StateCopy.List(Releases, x => x), Name = Name, Renamed = Renamed,
        };
    }
}
