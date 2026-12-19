using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    // ---- S4 random events: the data in events.json (specs/S4-events.md "Data files"). Loaded and checked by EventsLoader. ----

    public enum EventSource
    {
        /// <summary>Reports what really happened (a spark fired, a station picked a song up).</summary>
        Simulation,
        /// <summary>An opportunity the band's situation makes possible.</summary>
        Conditional,
        /// <summary>Colour without stats.</summary>
        World,
    }

    public enum EventFormat
    {
        News,
        Opportunity,
        Decision,
    }

    /// <summary>Frequency band: how often this kind of event comes.</summary>
    public enum EventBand
    {
        Detail,
        Meaningful,
        Major,
        Extraordinary,
    }

    public enum EventTone
    {
        Positive,
        Neutral,
        Negative,
    }

    /// <summary>A broad opening (a mood, a setting) or one that names an existing song, recording or album of the band.</summary>
    public enum EventSpecificity
    {
        Broad,
        Specific,
    }

    /// <summary>What a subject selector picks.</summary>
    public enum SubjectKind
    {
        Song,
        Recording,
        Album,
        Venue,
        Place,
        Person,
        Artist,
        Scene,
        Publication,
        Media,
    }

    /// <summary>The fixed words of the events data. Ids, not prose.</summary>
    public static class EventVocabulary
    {
        /// <summary>The eight mix categories (DECISIONS "Random events, round 2").</summary>
        public static readonly string[] Categories = { "live", "media", "fans", "recording", "industry", "setbacks", "strange", "legacy" };

        /// <summary>The twelve content areas (round 1). An archetype can be in several.</summary>
        public static readonly string[] Areas =
        {
            "live", "industry", "media", "fans", "recording", "artistic", "reputation", "geography", "relationships", "setbacks", "strange", "legacy",
        };

        /// <summary>Spark sizes, smallest first (events.sparkMagnitudes).</summary>
        public static readonly string[] SparkSizes = { "small", "medium", "large", "huge" };

        public static readonly string[] MediaKinds = { "tv", "film", "game", "radio" };

        /// <summary>Real-artist event roles (band-career/artist-rating/make_batches.py ROLES).</summary>
        public static readonly string[] ArtistRoles = { "recommend", "headline", "cite", "curate", "cover", "support" };

        /// <summary>Briefs an offer can carry (S4 "Special gigs"). Moods in attributes or a song-set preference; never objectives.</summary>
        public static readonly string[] Briefs = { "intimate", "atmosphere", "rawness", "experimental", "newAlbum", "deepCuts", "oneEra", "oldSongs" };

        /// <summary>Release ideas an offer can open (the player still acts through the normal S2/S3 commands).</summary>
        public static readonly string[] ReleaseIdeas = { "promoteBSide", "releaseUnused", "recordLiveFavourite", "strippedBackEp", "shorterEdit" };

        /// <summary>What a setlist request can ask for.</summary>
        public static readonly string[] Requests = { "song", "album", "firstSetlist" };

        public static string Id(SubjectKind kind) => kind.ToString().ToLowerInvariant();

        public static int SizeIndex(string size) => Array.IndexOf(SparkSizes, size);
    }

    /// <summary>Everything in events.json. Empty when a world has no events.</summary>
    public sealed class EventsData
    {
        public static readonly EventsData Empty = new EventsData();

        public List<FamilyDef> Families = new List<FamilyDef>();
        /// <summary>TV series, films, games and radio, real and made-up.</summary>
        public List<MediaDef> Media = new List<MediaDef>();
        public List<EventArchetype> Archetypes = new List<EventArchetype>();

        public EventArchetype Archetype(string id) =>
            Archetypes.FirstOrDefault(a => a.Id == id) ?? throw new KeyNotFoundException("event archetype " + id);

        public MediaDef MediaItem(string id) => Media.FirstOrDefault(m => m.Id == id) ?? throw new KeyNotFoundException("media " + id);
    }

    /// <summary>A multi-stage kind of thread (the radio champion, the overlooked song...). T60 gives families their steps.</summary>
    public sealed class FamilyDef
    {
        public string Id;
        public string Name;
    }

    /// <summary>
    /// A TV series, film, game, radio station or show. Real ones are named the way people talk about them and only appear in
    /// positive or neutral events; made-up ones carry the complications.
    /// </summary>
    public sealed class MediaDef
    {
        public string Id;
        public string Name;
        /// <summary>tv, film, game or radio.</summary>
        public string Kind;
        public bool Real;
        /// <summary>Scenes it suits; empty = any.</summary>
        public List<string> Scenes = new List<string>();
        /// <summary>Spark sizes it suits (small, medium, large, huge); empty = any.</summary>
        public List<string> Sizes = new List<string>();
    }

    /// <summary>A kind of thing that can happen. A different person or song is the same archetype.</summary>
    public sealed class EventArchetype
    {
        public string Id;
        public string Name;
        /// <summary>
        /// Written but not live yet: the engine never fires it (it waits on a later ticket, e.g. T65's special gig crowds). Loaded and
        /// checked like any other, so its data stays valid.
        /// </summary>
        public bool Draft;
        /// <summary>One of the eight mix categories.</summary>
        public string Category;
        /// <summary>Any of the twelve content areas.</summary>
        public List<string> Areas = new List<string>();
        public EventSource Source;
        public EventFormat Format;
        /// <summary>An artistic dilemma: a decision with no right answer.</summary>
        public bool Dilemma;
        public EventBand Band;
        /// <summary>0-3: emotional and story weight, not stats.</summary>
        public int Importance;
        public EventTone Tone;
        /// <summary>When it's possible. Never null (an archetype without conditions has <see cref="ConditionNode.Always"/>).</summary>
        public ConditionNode Conditions = ConditionNode.Always;
        /// <summary>Conditions that only multiply the weight. They never make the archetype eligible.</summary>
        public List<BoosterDef> Boosters = new List<BoosterDef>();
        public double Weight = 1;
        /// <summary>Who or what it's about, picked in order (a later selector can refer to an earlier slot).</summary>
        public List<SubjectSpec> Subjects = new List<SubjectSpec>();
        /// <summary>Per save, per archetype, any subject.</summary>
        public int CooldownDays;
        public bool OneTime;
        public bool Rare;
        /// <summary>For opportunities.</summary>
        public OfferSpec Offer;
        /// <summary>For decisions (two or more).</summary>
        public List<OptionSpec> Options = new List<OptionSpec>();
        public List<ConsequenceSpec> Consequences = new List<ConsequenceSpec>();
        /// <summary>The situations it can take, each with its own extra conditions and words. At least one.</summary>
        public List<VariantDef> Variants = new List<VariantDef>();
        /// <summary>The family id, or null.</summary>
        public string Family;
        public List<FollowUpDef> FollowUps = new List<FollowUpDef>();
        public EventSpecificity Specificity;
        /// <summary>For the designer: where it comes from (the content list's number, L1, M5...).</summary>
        public string Note;

        public bool HasSubject(SubjectKind kind) => Subjects.Any(x => x.Kind == kind);
    }

    /// <summary>A condition that multiplies the weight by Factor (at least 1) when true.</summary>
    public sealed class BoosterDef
    {
        public ConditionNode When;
        public double Factor = 1;
    }

    /// <summary>One subject: the slot it fills (its name in words and follow-ups), the selector and its arguments.</summary>
    public sealed class SubjectSpec
    {
        public string Slot;
        public string Selector;
        public SubjectKind Kind;
        public JObject Args = new JObject();
        internal SelectorFn Pick;
    }

    /// <summary>
    /// What an opportunity offers. Kind needs a window in events.windows. The rest names slots (the venue, the place, the headliner,
    /// the person) and the optional request and brief; T64 (offers) and T65 (special gigs) build on it.
    /// </summary>
    public sealed class OfferSpec
    {
        public string Kind;
        /// <summary>
        /// "gig": "normal" in events.json: accepting books an ordinary gig at the venue on the offer's date (the band's usual billing,
        /// set length, deal and crowd, shared-bill crowd included), not a special gig. Local scene offers (world part 1) use it.
        /// </summary>
        public bool Normal;
        /// <summary>Slot names.</summary>
        public string Venue;
        public string Place;
        public string Headliner;
        public string Person;
        /// <summary>A setlist request (optional for the player).</summary>
        public RequestSpec Request;
        /// <summary>A brief id from <see cref="EventVocabulary.Briefs"/>, or null.</summary>
        public string Brief;
        /// <summary>A release idea from <see cref="EventVocabulary.ReleaseIdeas"/> (no gig), or null.</summary>
        public string Idea;
    }

    public sealed class RequestSpec
    {
        /// <summary>song, album or firstSetlist.</summary>
        public string Kind;
        /// <summary>The slot holding the song, recording or album (null for firstSetlist).</summary>
        public string Slot;
    }

    public sealed class OptionSpec
    {
        public string Id;
        public string Label;
        public List<ConsequenceSpec> Consequences = new List<ConsequenceSpec>();
    }

    /// <summary>A named consequence and its arguments, compiled at load (EventConsequences).</summary>
    public sealed class ConsequenceSpec
    {
        public string Op;
        public JObject Args = new JObject();
        internal ConsequenceFn Run;
    }

    /// <summary>One situation an archetype can take.</summary>
    public sealed class VariantDef
    {
        public string Id;
        public ConditionNode Conditions = ConditionNode.Always;
        /// <summary>Its words, with {slot} placeholders filled from the career's facts (T66).</summary>
        public List<string> Lines = new List<string>();
        /// <summary>Follow-ups of this situation, on top of the archetype's.</summary>
        public List<FollowUpDef> FollowUps = new List<FollowUpDef>();
    }

    /// <summary>An archetype this one makes possible, after a delay, continuing the same thread or not.</summary>
    public sealed class FollowUpDef
    {
        public string Archetype;
        public int MinDays;
        public int MaxDays;
        public bool SameThread = true;
    }
}
