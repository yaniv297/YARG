using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// The band's identities (specs/S3-albums.md "Identities and eras"). The current direction is derived from what the band
    /// makes now and never stored; the public identity and the eras are kept here. Kept by the identity rules (IdentityWeek, T45).
    /// </summary>
    public sealed class BandIdentity
    {
        /// <summary>attribute id -> 0..10: what most people know the band for. Empty until a release has reached people.</summary>
        public Dictionary<string, double> Public = new Dictionary<string, double>();
        /// <summary>The band's history, oldest first. Recognised in hindsight after sustained change.</summary>
        public List<Era> Eras = new List<Era>();
        /// <summary>
        /// Releases away from the current era's sound, waiting to see whether the change holds (release ids, in order). They
        /// start a new era once there's enough of them; a return to the era's sound makes them temporary departures.
        /// </summary>
        public List<int> Pending = new List<int>();

        internal BandIdentity Copy() => new BandIdentity
        {
            Public = StateCopy.Dict(Public, x => x), Eras = StateCopy.List(Eras, e => e?.Copy()), Pending = StateCopy.List(Pending, x => x),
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
        /// <summary>One-offs inside it (an acoustic EP, a Christmas single): temporary departures that never defined it.</summary>
        public List<int> Departures = new List<int>();
        public string Name;
        /// <summary>The player renamed it; an automatic name never replaces theirs.</summary>
        public bool Renamed;
        /// <summary>The Monday the change was recognised (in hindsight, after its start); null for the band's first era.</summary>
        public GameDate? RecognisedOn;

        internal Era Copy() => new Era
        {
            Id = Id, Start = Start, End = End, Releases = StateCopy.List(Releases, x => x), Departures = StateCopy.List(Departures, x => x),
            Name = Name, Renamed = Renamed, RecognisedOn = RecognisedOn,
        };
    }
}
