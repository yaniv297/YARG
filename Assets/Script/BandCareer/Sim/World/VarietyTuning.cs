namespace BandCareer.Sim
{
    /// <summary>
    /// Artist variety where the game picks songs for the player (DECISIONS "Yaniv's V2 songs rated (2026-12-15)"; T53). The
    /// player can still pick anything. Album track suggestions keep album.maxTracksPerArtist. Mirrored in tuning.json "variety".
    /// </summary>
    public sealed class VarietyTuning
    {
        /// <summary>A new band's starting songs: at most this many per original artist (0 = no cap).</summary>
        public int StartingPerArtist = 1;
        /// <summary>Songs picked for the band to learn (CareerSim's adoptions too): at most this many per artist in one list (0 = no cap).</summary>
        public int SuggestionsPerArtist = 2;
    }
}
