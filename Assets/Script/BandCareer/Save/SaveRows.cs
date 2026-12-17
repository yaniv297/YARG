namespace BandCareer.Save
{
    // Rows of one band's save file (S1-rules §2 "Saving"). Plain properties only: they're filled by
    // column name from raw SQL, so they never depend on a SQLite library's attributes. Times are real-world
    // UTC as ISO 8601 text; in-game dates are GameDate day numbers.

    /// <summary>The one State row: the career as versioned JSON, plus a few columns the band list reads.</summary>
    public sealed class StateRow
    {
        public long Id { get; set; }
        public long Version { get; set; }
        public string Json { get; set; }
        public string BandName { get; set; }
        public long Today { get; set; }
        public long Funds { get; set; }
        /// <summary>Goes up by one with every committed command.</summary>
        public long Revision { get; set; }
        public string Command { get; set; }
        public string CreatedAt { get; set; }
        public string SavedAt { get; set; }
    }

    public static class GigStatus
    {
        /// <summary>Started; songs may be playing. Not processed yet.</summary>
        public const string Open = "open";
        /// <summary>Processed: the Sim resolved it and the new state was saved with it.</summary>
        public const string Resolved = "resolved";
        /// <summary>Processed without a result: no song was ever started (backed out before the first song).</summary>
        public const string Discarded = "discarded";
        /// <summary>Processed without a result: the Sim refused it (see Error). Kept so the band still opens.</summary>
        public const string Void = "void";
    }

    /// <summary>A gig the player started: its plan (GigSlot rows) and, once processed, its result.</summary>
    public sealed class GigRow
    {
        public long Id { get; set; }
        public long BookingId { get; set; }
        public string VenueId { get; set; }
        public long Day { get; set; }
        public string Status { get; set; }
        /// <summary>Set in the same transaction as the state the gig produced, so a gig is processed once.</summary>
        public bool Processed { get; set; }
        public bool? CutShort { get; set; }
        /// <summary>The state's GigRecord id once resolved.</summary>
        public long? GigRecordId { get; set; }
        public string StartedAt { get; set; }
        public string ProcessedAt { get; set; }
        public string Error { get; set; }
        /// <summary>The Sim's GigResult as JSON, for the gig report after a crash.</summary>
        public string ResultJson { get; set; }
    }

    public sealed class GigSlotRow
    {
        public long Id { get; set; }
        public long GigId { get; set; }
        /// <summary>1-based, in set order, SIM slots included (same as GigSlotResult.Position).</summary>
        public long Position { get; set; }
        public string SongKey { get; set; }
        /// <summary>"Play" or "Sim".</summary>
        public string Mode { get; set; }
        // Filled when the gig is resolved.
        public string Outcome { get; set; }
        public double? Percent { get; set; }
        public bool? FullCombo { get; set; }
        public long? MasteryGained { get; set; }
        public bool? Debuted { get; set; }
        public double? Reaction { get; set; }
    }

    public static class AttemptState
    {
        /// <summary>The song loaded. Still open: a restart, skip, quit or crash leaves it like this.</summary>
        public const string Started = "started";
        /// <summary>The song reached its end; AttemptResult rows hold each player's result.</summary>
        public const string Completed = "completed";
        /// <summary>The player skipped the song from pause.</summary>
        public const string Skipped = "skipped";
        /// <summary>Started but never finished, closed when the next song loaded or the gig was processed.</summary>
        public const string Abandoned = "abandoned";
    }

    /// <summary>One time a gig song was loaded. A restart makes a new attempt; the last one counts.</summary>
    public sealed class AttemptRow
    {
        public long Id { get; set; }
        public long GigId { get; set; }
        public long Position { get; set; }
        public string SongKey { get; set; }
        public string Status { get; set; }
        /// <summary>A real fail happened (it stays set if the player then turned on no-fail).</summary>
        public bool RealFail { get; set; }
        public double Speed { get; set; }
        public string StartedAt { get; set; }
        public string EndedAt { get; set; }
    }

    /// <summary>One player's result for a completed attempt.</summary>
    public sealed class AttemptResultRow
    {
        public long Id { get; set; }
        public long AttemptId { get; set; }
        public string ProfileId { get; set; }
        public string ProfileName { get; set; }
        public bool IsBot { get; set; }
        public long Instrument { get; set; }
        public long Difficulty { get; set; }
        /// <summary>0..1</summary>
        public double Percent { get; set; }
        public bool FullCombo { get; set; }
        public long Score { get; set; }
        public bool GoldStars { get; set; }
    }

    /// <summary>A copy of every inbox message a command posted, as history.</summary>
    public sealed class MessageRow
    {
        public long Id { get; set; }
        /// <summary>The message's id in the state's inbox.</summary>
        public long MessageId { get; set; }
        public long Day { get; set; }
        public string Kind { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public long? GigRecordId { get; set; }
        public string Command { get; set; }
        public string SavedAt { get; set; }
    }
}
