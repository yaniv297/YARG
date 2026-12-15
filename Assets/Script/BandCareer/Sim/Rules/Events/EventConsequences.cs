using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// The named consequences events.json may use (specs/S4-events.md "Consequences"). T54 only fixes the names, so the loader can
    /// refuse an unknown one; T56 gives each its tested operation (always through an existing mechanic, never removing anything)
    /// and checks its arguments.
    /// </summary>
    public static class EventConsequences
    {
        private static readonly HashSet<string> Known = new HashSet<string>
        {
            // words
            "post", "digest", "history",
            // offers
            "offer", "specialGig", "releaseIdea",
            // exposure, through existing paths only
            "deliverSpark", "holdSpark", "dropSpark",
            // money
            "cost", "fee",
            // setbacks
            "turnout", "cancelNoFault", "moveStudioSession", "firstWeekReach", "delayReview",
            // people and threads
            "meet", "warmth", "careerStep", "startThread", "advanceThread", "completeThread",
            // the world
            "closeVenue", "closePublication", "endShow",
        };

        public static IReadOnlyCollection<string> Names => Known;

        public static bool Has(string name) => Known.Contains(name);
    }
}
