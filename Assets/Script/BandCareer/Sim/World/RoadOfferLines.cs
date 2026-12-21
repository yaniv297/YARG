using System.Collections.Generic;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    /// <summary>The words for road offers (road_offers.json): subject lines and opening lines for each kind.</summary>
    public sealed class RoadOfferLines
    {
        public sealed class Kind
        {
            public List<string> Titles = new List<string>();
            public List<string> Lines = new List<string>();
        }

        public Kind Invite = new Kind();
        public Kind Support = new Kind();
        /// <summary>An act asks the band to open its tour of America.</summary>
        public Kind SupportAbroad = new Kind();
        /// <summary>A festival asks for the first time.</summary>
        public Kind Festival = new Kind();
        /// <summary>A festival the band played asks it back, a stage higher.</summary>
        public Kind FestivalBack = new Kind();

        public static RoadOfferLines Parse(string json) =>
            string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<RoadOfferLines>(json);
    }
}
