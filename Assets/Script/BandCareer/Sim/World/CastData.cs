using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// cast.json (specs/S4-events.md "The cast"): the roles a save's recurring made-up people can have, their career ladders and
    /// personality ranges, and the name parts their made-up names come from. People are created by T59.
    /// </summary>
    public sealed class CastData
    {
        public static readonly CastData Empty = new CastData();

        public List<CastRoleDef> Roles = new List<CastRoleDef>();
        public CastNames Names = new CastNames();
        /// <summary>
        /// The local scene (Band Career world part 1): named people who are there from the start in one city, a few local bands,
        /// promoters, a radio presenter and a blogger. Made-up names only. They join a save's cast the first time the event engine
        /// runs in that city (<see cref="EventCast.EnsureLocals"/>), so events can keep coming back to the same faces.
        /// </summary>
        public List<CastLocalDef> Locals = new List<CastLocalDef>();

        /// <summary>The local people of a city (by its id).</summary>
        public IEnumerable<CastLocalDef> LocalsIn(string cityId) => Locals.Where(l => l.City == cityId);

        public CastRoleDef Role(string id) => Roles.FirstOrDefault(r => r.Id == id) ?? throw new KeyNotFoundException("cast role " + id);
        public bool HasRole(string id) => Roles.Any(r => r.Id == id);
    }

    public sealed class CastRoleDef
    {
        public string Id;
        /// <summary>The role in words ("presenter").</summary>
        public string Name;
        /// <summary>What the person is tied to: publication, station, venue, place, or null.</summary>
        public string Linked;
        /// <summary>A fellow band: it has a scene and a size of its own (the S8 hook).</summary>
        public bool Band;
        /// <summary>Career steps, smallest first (local show, regional show, national show).</summary>
        public List<CastStepDef> Ladder = new List<CastStepDef>();
        /// <summary>Trait -> [min, max] for a new person of this role, each 0-1. Traits: <see cref="CastTraits.All"/>.</summary>
        public Dictionary<string, double[]> Personality = new Dictionary<string, double[]>();
    }

    /// <summary>One of a city's local scene people (cast.json "locals").</summary>
    public sealed class CastLocalDef
    {
        /// <summary>Stable id within cast.json; the save's person keeps it (<see cref="CastMember.Key"/>).</summary>
        public string Key;
        public string City;
        public string Role;
        public string Name;
        /// <summary>A band's scene, or the scene a presenter or blogger mostly covers.</summary>
        public string Scene;
        /// <summary>A band's size (venue tier it plays). 0 for people.</summary>
        public int Size;
        /// <summary>Their home venue (a band's usual haunt, a promoter's night), or null.</summary>
        public string Venue;
        /// <summary>Where on their role's ladder they start.</summary>
        public int Step;
        /// <summary>A line about them, for the people pages later (T76). Not shown yet.</summary>
        public string About;
        /// <summary>Their personality traits, 0-1 (curiosity, risk, influence, loyalty, workingStyle). Missing traits: the middle of the role's range.</summary>
        public Dictionary<string, double> Personality = new Dictionary<string, double>();
    }

    public sealed class CastStepDef
    {
        public string Id;
        public string Name;
        /// <summary>Influence at this step, 0-1 (rises with steps).</summary>
        public double Influence;
    }

    public static class CastTraits
    {
        /// <summary>Musical curiosity (conservative to adventurous), risk tolerance, influence (local to industry figure), loyalty, working style (commercial to artist-minded).</summary>
        public static readonly string[] All = { "curiosity", "risk", "influence", "loyalty", "workingStyle" };

        public static readonly string[] Links = { "publication", "station", "venue", "place" };
    }

    /// <summary>Parts for made-up names: people (first and last) and fictional bands ("The" + word + word).</summary>
    public sealed class CastNames
    {
        public List<string> First = new List<string>();
        public List<string> Last = new List<string>();
        public List<string> BandWords = new List<string>();
        public List<string> BandNouns = new List<string>();
    }

    /// <summary>
    /// A real musician from real_artists.json, written by band-career/artist-rating/import_artists.py (field for field). Positive
    /// and neutral events only; their preferences are game fiction. A world without the file has none, and archetypes about real
    /// artists simply aren't eligible.
    /// </summary>
    public sealed class RealArtistDef
    {
        /// <summary>The name normalised like a song key's artist part.</summary>
        public string Key;
        public string Name;
        /// <summary>Other names the library uses for the artist, normalised (Wings for Paul McCartney). "Never the original artist" reads them.</summary>
        public List<string> Aliases = new List<string>();
        /// <summary>Primary scene id.</summary>
        public string Scene;
        /// <summary>The draft list's tier (legendary ... smaller_independent): for checking the spread only.</summary>
        public string Tier;
        /// <summary>Scene id -> 0-3.</summary>
        public Dictionary<string, int> Affinities = new Dictionary<string, int>();
        /// <summary>Up to three branch names from scenes.json.</summary>
        public List<string> Branches = new List<string>();
        /// <summary>0 experimental .. 10 conventional.</summary>
        public int SoundLeaning;
        /// <summary>Real commercial stature 1-5 (cult .. legend): only the starting tendency for a save's career states.</summary>
        public int Stature;
        /// <summary>Artistic reputation 0-3: standing among critics and musicians, apart from sales and from any one scene.</summary>
        public int Acclaim;
        /// <summary>Scene id -> 0-3. Trust, separate from stature (reach).</summary>
        public Dictionary<string, int> Credibility = new Dictionary<string, int>();
        /// <summary>Scenes outside their own where a link is believable.</summary>
        public List<string> CrossScene = new List<string>();
        /// <summary>0-3: how readily they reach outside their own music (a game tendency drawn from their real record).</summary>
        public int Openness;
        /// <summary>Where they are especially well known: two-letter country codes, or "worldwide".</summary>
        public List<string> KnownIn = new List<string>();
        /// <summary>What their shows feel like (party, heritage, heavy...), matched against festivals' tags.</summary>
        public List<string> Vibes = new List<string>();
        /// <summary>
        /// Optional artist-specific limit on roles (recommend, headline, cite, curate, cover, support). Empty = any
        /// role: since 2026-12-16 roles aren't rated, and how likely an artist is to take each event comes from their
        /// other numbers (T80).
        /// </summary>
        public List<string> Events = new List<string>();
        public RealArtistEra Era = new RealArtistEra();
        /// <summary>high, medium or low.</summary>
        public string Confidence;
        public string Notes;
        /// <summary>The reply file it came from.</summary>
        public string Source;
        /// <summary>Fields set by overrides.csv.</summary>
        public List<string> Overridden = new List<string>();

        public int Affinity(string sceneId) => sceneId != null && Affinities.TryGetValue(sceneId, out var v) ? v : 0;
        public int CredibilityIn(string sceneId) => sceneId != null && Credibility.TryGetValue(sceneId, out var v) ? v : 0;
        public bool KnownInCountry(string country) => KnownIn.Contains("worldwide") || (country != null && KnownIn.Contains(country.ToLowerInvariant()));
        public bool Takes(string role) => role == null || Events.Count == 0 || Events.Contains(role);
    }

    /// <summary>A real song a real artist can put out in a save.</summary>
    public sealed class WorldSongDef
    {
        public string ArtistKey, Title;
        public int? Year;
    }

    /// <summary>The years the artist was really active. All-time fantasy doesn't read it; later world options will.</summary>
    public sealed class RealArtistEra
    {
        public int? ActiveFrom;
        public int? ActiveTo;
        public bool StillActive;
        public List<RealArtistBreak> Breaks = new List<RealArtistBreak>();
        public List<int> Reunions = new List<int>();
    }

    public sealed class RealArtistBreak
    {
        public int Split;
        public int Return;
    }
}
