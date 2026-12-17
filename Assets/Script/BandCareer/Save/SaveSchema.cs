namespace BandCareer.Save
{
    /// <summary>
    /// The tables of a band's save file. Table changes are rare (the state itself is JSON, so new career data
    /// never needs one): each entry of <see cref="Steps"/> upgrades the file by one PRAGMA user_version.
    /// </summary>
    public static class SaveSchema
    {
        public static int Version => Steps.Length;

        private static readonly string[][] Steps =
        {
            // 0 -> 1
            new[]
            {
                @"CREATE TABLE State (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    Version INTEGER NOT NULL,
                    Json TEXT NOT NULL,
                    BandName TEXT NOT NULL,
                    Today INTEGER NOT NULL,
                    Funds INTEGER NOT NULL,
                    Revision INTEGER NOT NULL,
                    Command TEXT,
                    CreatedAt TEXT NOT NULL,
                    SavedAt TEXT NOT NULL)",
                @"CREATE TABLE Gig (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    BookingId INTEGER NOT NULL,
                    VenueId TEXT NOT NULL,
                    Day INTEGER NOT NULL,
                    Status TEXT NOT NULL,
                    Processed INTEGER NOT NULL DEFAULT 0,
                    CutShort INTEGER,
                    GigRecordId INTEGER,
                    StartedAt TEXT NOT NULL,
                    ProcessedAt TEXT,
                    Error TEXT,
                    ResultJson TEXT)",
                @"CREATE TABLE GigSlot (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    GigId INTEGER NOT NULL REFERENCES Gig(Id),
                    Position INTEGER NOT NULL,
                    SongKey TEXT NOT NULL,
                    Mode TEXT NOT NULL,
                    Outcome TEXT,
                    Percent REAL,
                    FullCombo INTEGER,
                    MasteryGained INTEGER,
                    Debuted INTEGER,
                    Reaction REAL,
                    UNIQUE (GigId, Position))",
                @"CREATE TABLE Attempt (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    GigId INTEGER NOT NULL REFERENCES Gig(Id),
                    Position INTEGER NOT NULL,
                    SongKey TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    RealFail INTEGER NOT NULL DEFAULT 0,
                    Speed REAL NOT NULL,
                    StartedAt TEXT NOT NULL,
                    EndedAt TEXT)",
                "CREATE INDEX Attempt_Gig ON Attempt (GigId)",
                @"CREATE TABLE AttemptResult (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AttemptId INTEGER NOT NULL REFERENCES Attempt(Id),
                    ProfileId TEXT,
                    ProfileName TEXT,
                    IsBot INTEGER NOT NULL DEFAULT 0,
                    Instrument INTEGER NOT NULL,
                    Difficulty INTEGER NOT NULL,
                    Percent REAL NOT NULL,
                    FullCombo INTEGER NOT NULL,
                    Score INTEGER NOT NULL)",
                "CREATE INDEX AttemptResult_Attempt ON AttemptResult (AttemptId)",
                @"CREATE TABLE Message (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    MessageId INTEGER NOT NULL,
                    Day INTEGER NOT NULL,
                    Kind TEXT,
                    Title TEXT,
                    Body TEXT,
                    GigRecordId INTEGER,
                    Command TEXT,
                    SavedAt TEXT NOT NULL)",
            },
            // 1 -> 2: gold stars master a song
            new[] { "ALTER TABLE AttemptResult ADD COLUMN GoldStars INTEGER NOT NULL DEFAULT 0" },
        };

        /// <summary>The file's schema version (0 = a new, empty file).</summary>
        public static int VersionOf(ISaveDb db) => (int) db.Scalar<long>("PRAGMA user_version");

        /// <summary>
        /// Brings the file's tables up to date, one step per transaction. Throws for a file made by a newer
        /// build, without touching it.
        /// </summary>
        public static void Upgrade(ISaveDb db)
        {
            int at = VersionOf(db);
            if (at > Version) throw new SaveTooNewException("the save's tables are version " + at + ", this build knows up to " + Version);
            for (; at < Version; at++)
            {
                db.BeginTransaction();
                try
                {
                    foreach (var sql in Steps[at]) db.Execute(sql);
                    db.Execute("PRAGMA user_version = " + (at + 1));
                    db.Commit();
                }
                catch
                {
                    db.Rollback();
                    throw;
                }
            }
        }
    }

    /// <summary>The save was written by a newer build of the game. It's left untouched.</summary>
    public sealed class SaveTooNewException : System.Exception
    {
        public SaveTooNewException(string message) : base(message) { }
    }
}
