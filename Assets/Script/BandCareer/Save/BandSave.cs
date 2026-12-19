using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json;

namespace BandCareer.Save
{
    /// <summary>What processing a gig did.</summary>
    public sealed class GigResolution
    {
        public long GigId;
        /// <summary><see cref="GigStatus"/>: resolved, discarded (no song was ever started) or void (the Sim refused it).</summary>
        public string Status;
        public bool CutShort;
        /// <summary>The Sim's result when resolved, for the gig report.</summary>
        public GigResult Result;
        public string Error;
    }

    /// <summary>
    /// One band's save file (S1-rules §2 "Saving"). Holds the current <see cref="CareerState"/> and appends history.
    /// Every write is one transaction: a command's new state together with its history rows, and a gig's
    /// "processed" mark together with the state it produced, so a crash can never apply half a command or a gig twice.
    /// Not thread-safe; the game uses it from the main thread.
    /// </summary>
    public sealed class BandSave : IDisposable
    {
        private readonly ISaveDb _db;
        private readonly Func<DateTime> _clock;
        private bool _inTransaction;

        /// <summary>The file, when it came from a <see cref="BandLibrary"/>.</summary>
        public string Path { get; }

        /// <summary>The last committed state. Commands read it; never change it in place.</summary>
        public CareerState State { get; private set; }

        /// <summary>Goes up by one with every committed command.</summary>
        public long Revision { get; private set; }

        /// <summary>What the last <see cref="Recover"/> did (empty if nothing needed it).</summary>
        public List<GigResolution> Recovered { get; private set; } = new List<GigResolution>();

        private BandSave(ISaveDb db, Func<DateTime> clock, string path)
        {
            _db = db;
            _clock = clock ?? (() => DateTime.UtcNow);
            Path = path;
        }

        // ---- opening ----

        /// <summary>Writes a new band into an empty save file.</summary>
        public static BandSave Create(ISaveDb db, CareerState initial, Func<DateTime> clock = null, string path = null)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (initial == null) throw new ArgumentNullException(nameof(initial));
            var save = new BandSave(db, clock, path);
            SaveSchema.Upgrade(db);
            if (db.Scalar<long>("SELECT COUNT(*) FROM State") > 0) throw new InvalidOperationException("this save already has a band");

            string now = save.Now();
            save.InTransaction(() =>
            {
                db.Execute(
                    "INSERT INTO State (Id, Version, Json, BandName, Today, Funds, Revision, Command, CreatedAt, SavedAt) VALUES (1, ?, ?, ?, ?, ?, 1, ?, ?, ?)",
                    initial.Version, StateJson.Write(initial), initial.BandName ?? "", initial.Today.Day, initial.Funds, "create band", now, now);
                save.AppendMessages(null, initial, "create band", now);
            });
            save.State = initial;
            save.Revision = 1;
            return save;
        }

        /// <summary>
        /// Opens a band: upgrades the tables and the state JSON as needed. Call <see cref="Recover"/> next
        /// (the <see cref="BandLibrary"/> does) to process a gig a crash left behind.
        /// </summary>
        public static BandSave Open(ISaveDb db, Func<DateTime> clock = null, string path = null, StateMigrations migrations = null)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            var save = new BandSave(db, clock, path);
            SaveSchema.Upgrade(db);
            var row = db.Query<StateRow>("SELECT * FROM State WHERE Id = 1").FirstOrDefault();
            if (row == null) throw new InvalidDataException("this save has no band in it");
            // An older state is migrated in memory; the file keeps the old JSON until the next command saves.
            save.State = StateJson.Read(row.Json, migrations ?? StateMigrations.Current);
            save.Revision = row.Revision;
            return save;
        }

        // ---- commands ----

        /// <summary>
        /// Saves a command's new state, and the inbox messages it posted, in one transaction. The in-memory
        /// <see cref="State"/> only changes once that transaction has committed.
        /// </summary>
        public void Commit(string command, CareerState next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            string now = Now();
            InTransaction(() => WriteState(command, next, now));
            Accept(next);
        }

        /// <summary>Runs a Sim command on the current state and saves its result: <c>save.Run("continue", s =&gt; career.Continue(s))</c>.</summary>
        public Outcome<T> Run<T>(string command, Func<CareerState, Outcome<T>> sim)
        {
            var outcome = sim(State);
            Commit(command, outcome.State);
            return outcome;
        }

        // ---- the gig: start, attempts, processing ----

        /// <summary>
        /// Save point 1: the player starts today's gig with this set. Writes the Gig and its slots; the state
        /// doesn't change until the gig is processed.
        /// </summary>
        public long StartGig(GigPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (plan.Slots == null || plan.Slots.Count == 0) throw new ArgumentException("a gig needs at least one slot", nameof(plan));
            var booking = State.Bookings.FirstOrDefault(b => b.Id == plan.BookingId);
            if (booking == null || booking.Status != BookingStatus.Booked || booking.Date != State.Today)
                throw new InvalidOperationException("booking " + plan.BookingId + " isn't a gig booked for today");
            var open = OpenGig();
            if (open != null) throw new InvalidOperationException("gig " + open.Id + " hasn't been processed yet");

            long gigId = 0;
            string now = Now();
            InTransaction(() =>
            {
                _db.Execute("INSERT INTO Gig (BookingId, VenueId, Day, Status, Processed, StartedAt) VALUES (?, ?, ?, ?, 0, ?)",
                    booking.Id, booking.VenueId ?? "", booking.Date.Day, GigStatus.Open, now);
                gigId = LastId();
                for (int i = 0; i < plan.Slots.Count; i++)
                {
                    var slot = plan.Slots[i];
                    _db.Execute("INSERT INTO GigSlot (GigId, Position, SongKey, Mode) VALUES (?, ?, ?, ?)",
                        gigId, i + 1, slot.SongKey, slot.Mode.ToString());
                }
            });
            return gigId;
        }

        /// <summary>An encore: one more song on the end of the open gig's set.</summary>
        public void AddSlot(long gigId, SlotPlan slot)
        {
            var gig = Gig(gigId);
            if (gig == null || gig.Processed) throw new InvalidOperationException("gig " + gigId + " isn't open");
            _db.Execute("INSERT INTO GigSlot (GigId, Position, SongKey, Mode) VALUES (?, ?, ?, ?)",
                gigId, Slots(gigId).Count + 1, slot.SongKey, slot.Mode.ToString());
        }

        /// <summary>Takes back an encore that was chosen and never played, so the set isn't counted as cut short.</summary>
        public void RemoveSlot(long gigId, string songKey)
        {
            var gig = Gig(gigId);
            if (gig == null || gig.Processed) return;
            _db.Execute("DELETE FROM GigSlot WHERE GigId = ? AND SongKey = ?", gigId, songKey);
        }

        /// <summary>
        /// Save point 2: one of the gig's PLAY songs has loaded. Any attempt still open (a restart or a skip) is
        /// closed as abandoned first. Returns null when the song isn't a PLAY slot of this open gig.
        /// </summary>
        public long? StartAttempt(long gigId, string songKey, double speed)
        {
            var gig = Gig(gigId);
            if (gig == null || gig.Processed) return null;
            var slot = Slots(gigId).FirstOrDefault(s => s.SongKey == songKey && s.Mode == SlotMode.Play.ToString());
            if (slot == null) return null;

            long id = 0;
            string now = Now();
            InTransaction(() =>
            {
                AbandonOpenAttempts(gigId, now);
                _db.Execute("INSERT INTO Attempt (GigId, Position, SongKey, Status, RealFail, Speed, StartedAt) VALUES (?, ?, ?, ?, 0, ?, ?)",
                    gigId, slot.Position, songKey, AttemptState.Started, speed, now);
                id = LastId();
            });
            return id;
        }

        /// <summary>A real fail, recorded the moment it happens (it stays even if the player then turns on no-fail).</summary>
        public bool MarkFailed(long attemptId) =>
            _db.Execute("UPDATE Attempt SET RealFail = 1 WHERE Id = ? AND Status = ?", attemptId, AttemptState.Started) == 1;

        /// <summary>The player skipped the song from pause.</summary>
        public bool SkipAttempt(long attemptId) =>
            _db.Execute("UPDATE Attempt SET Status = ?, EndedAt = ? WHERE Id = ? AND Status = ?",
                AttemptState.Skipped, Now(), attemptId, AttemptState.Started) == 1;

        /// <summary>
        /// Save point 3: the song reached its end. Records each player's result once: false (and nothing written)
        /// if the attempt is no longer open, so a duplicate end-of-song signal can't count twice.
        /// </summary>
        public bool CompleteAttempt(long attemptId, bool realFail, IEnumerable<AttemptResultRow> results)
        {
            bool recorded = false;
            string now = Now();
            InTransaction(() =>
            {
                int changed = _db.Execute(
                    "UPDATE Attempt SET Status = ?, RealFail = (RealFail OR ?), EndedAt = ? WHERE Id = ? AND Status = ?",
                    AttemptState.Completed, realFail, now, attemptId, AttemptState.Started);
                if (changed != 1) return;
                foreach (var r in results ?? Enumerable.Empty<AttemptResultRow>())
                {
                    _db.Execute(
                        "INSERT INTO AttemptResult (AttemptId, ProfileId, ProfileName, IsBot, Instrument, Difficulty, Percent, FullCombo, Score, GoldStars) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
                        attemptId, r.ProfileId, r.ProfileName, r.IsBot, r.Instrument, r.Difficulty, r.Percent, r.FullCombo, r.Score, r.GoldStars);
                }

                recorded = true;
            });
            return recorded;
        }

        /// <summary>
        /// Save point 4: processes the gig once. Its attempts become the Sim's slot results, PlayGig resolves it, and
        /// the new state, the gig's outcome, its slots' outcomes and its messages are written with the
        /// "processed" mark in one transaction. Returns null if the gig was already processed.
        /// A gig where no song was ever started is discarded (the booking stays, the player can start it again).
        /// A gig the Sim refuses is marked void with the reason, so the band still opens.
        /// </summary>
        public GigResolution ResolveGig(Career career, long gigId, bool nightFinished = false)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            var gig = Gig(gigId) ?? throw new ArgumentException("no gig " + gigId, nameof(gigId));
            if (gig.Processed) return null;

            var slots = Slots(gigId);
            var attempts = Attempts(gigId);
            var results = _db.Query<AttemptResultRow>(
                "SELECT r.* FROM AttemptResult r JOIN Attempt a ON a.Id = r.AttemptId WHERE a.GigId = ?", gigId);
            var reading = GigAttempts.Read(slots, attempts, results);
            var resolution = new GigResolution { GigId = gigId, CutShort = reading.CutShort };
            string now = Now();

            // A set that was simulated from start to finish has no played songs, and still happened.
            bool allSimulated = nightFinished && slots.Count > 0 && slots.All(x => x.Mode == SlotMode.Sim.ToString());
            if (!reading.AnyAttempt && !allSimulated)
            {
                resolution.Status = GigStatus.Discarded;
                return Close(gig, resolution, now, null, null) ? resolution : null;
            }

            var plan = new GigPlan { BookingId = (int) gig.BookingId };
            plan.Slots.AddRange(slots.OrderBy(s => s.Position).Select(s => new SlotPlan
            {
                SongKey = s.SongKey,
                Mode = s.Mode == SlotMode.Sim.ToString() ? SlotMode.Sim : SlotMode.Play,
            }));

            Outcome<GigResult> outcome;
            try
            {
                outcome = career.PlayGig(State, plan, reading.Manual, reading.CutShort);
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is KeyNotFoundException)
            {
                resolution.Status = GigStatus.Void;
                resolution.Error = e.Message;
                return Close(gig, resolution, now, null, null) ? resolution : null;
            }

            resolution.Status = GigStatus.Resolved;
            resolution.Result = outcome.Value;
            return Close(gig, resolution, now, outcome.State, outcome.Value) ? resolution : null;
        }

        /// <summary>
        /// Run when a band opens: every gig that was started but never processed (a crash, a kill, a quit the game
        /// didn't get to finish) is processed now, once. Its unfinished attempts become abandoned.
        /// </summary>
        public List<GigResolution> Recover(Career career)
        {
            var done = new List<GigResolution>();
            foreach (var gig in _db.Query<GigRow>("SELECT * FROM Gig WHERE Processed = 0 ORDER BY Id"))
            {
                var r = ResolveGig(career, gig.Id);
                if (r != null) done.Add(r);
            }

            Recovered = done;
            return done;
        }

        // ---- reading history ----

        /// <summary>The gig that was started and not processed yet, or null.</summary>
        public GigRow OpenGig() => _db.Query<GigRow>("SELECT * FROM Gig WHERE Processed = 0 ORDER BY Id LIMIT 1").FirstOrDefault();

        public GigRow Gig(long gigId) => _db.Query<GigRow>("SELECT * FROM Gig WHERE Id = ?", gigId).FirstOrDefault();

        public List<GigRow> Gigs() => _db.Query<GigRow>("SELECT * FROM Gig ORDER BY Id");

        public List<GigSlotRow> Slots(long gigId) => _db.Query<GigSlotRow>("SELECT * FROM GigSlot WHERE GigId = ? ORDER BY Position", gigId);

        public List<AttemptRow> Attempts(long gigId) => _db.Query<AttemptRow>("SELECT * FROM Attempt WHERE GigId = ? ORDER BY Id", gigId);

        public List<AttemptResultRow> Results(long attemptId) => _db.Query<AttemptResultRow>("SELECT * FROM AttemptResult WHERE AttemptId = ? ORDER BY Id", attemptId);

        public List<MessageRow> Messages() => _db.Query<MessageRow>("SELECT * FROM Message ORDER BY Id");

        /// <summary>A processed gig's full result (for its report), or null.</summary>
        public GigResult LoadGigResult(long gigId)
        {
            var json = Gig(gigId)?.ResultJson;
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return JsonConvert.DeserializeObject<GigResult>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public void Dispose() => _db.Dispose();

        // ---- internals ----

        /// <summary>Marks the gig processed and, when it resolved, saves what it produced: all or nothing.</summary>
        private bool Close(GigRow gig, GigResolution resolution, string now, CareerState next, GigResult result)
        {
            bool claimed = false;
            InTransaction(() =>
            {
                // The claim comes first: if another path already processed this gig, nothing else is written.
                claimed = _db.Execute(
                    "UPDATE Gig SET Processed = 1, Status = ?, CutShort = ?, ProcessedAt = ?, Error = ? WHERE Id = ? AND Processed = 0",
                    resolution.Status, resolution.CutShort, now, resolution.Error, gig.Id) == 1;
                if (!claimed) return;

                AbandonOpenAttempts(gig.Id, now);
                if (next == null) return;

                _db.Execute("UPDATE Gig SET GigRecordId = ?, ResultJson = ? WHERE Id = ?", (long?) result.Record?.Id, ResultJson(result), gig.Id);
                foreach (var slot in result.Slots)
                {
                    _db.Execute(
                        "UPDATE GigSlot SET Outcome = ?, Percent = ?, FullCombo = ?, MasteryGained = ?, Debuted = ?, Reaction = ? WHERE GigId = ? AND Position = ?",
                        slot.Performance?.Outcome.ToString(), slot.Performance?.Percent, slot.Performance?.FullCombo,
                        slot.MasteryGained, slot.Debuted, slot.Reaction?.Reaction, gig.Id, slot.Position);
                }

                WriteState("gig " + gig.Id, next, now);
            });

            if (claimed && next != null) Accept(next);
            return claimed;
        }

        /// <summary>The State row and the new messages. Must run inside a transaction.</summary>
        private void WriteState(string command, CareerState next, string now)
        {
            int changed = _db.Execute(
                "UPDATE State SET Version = ?, Json = ?, BandName = ?, Today = ?, Funds = ?, Revision = Revision + 1, Command = ?, SavedAt = ? WHERE Id = 1 AND Revision = ?",
                next.Version, StateJson.Write(next), next.BandName ?? "", next.Today.Day, next.Funds, command, now, Revision);
            if (changed != 1) throw new InvalidOperationException("the save changed underneath this session (revision " + Revision + ")");
            AppendMessages(State, next, command, now);
        }

        private void AppendMessages(CareerState before, CareerState next, string command, string now)
        {
            var known = new HashSet<int>((before?.Inbox ?? new List<Message>()).Where(m => m != null).Select(m => m.Id));
            foreach (var m in next.Inbox ?? new List<Message>())
            {
                if (m == null || known.Contains(m.Id)) continue;
                _db.Execute(
                    "INSERT INTO Message (MessageId, Day, Kind, Title, Body, GigRecordId, Command, SavedAt) VALUES (?, ?, ?, ?, ?, ?, ?, ?)",
                    m.Id, m.Date.Day, m.Kind, m.Title, m.Body, (long?) m.GigId, command, now);
            }
        }

        private void Accept(CareerState next)
        {
            State = next;
            Revision++;
        }

        private void AbandonOpenAttempts(long gigId, string now) =>
            _db.Execute("UPDATE Attempt SET Status = ?, EndedAt = ? WHERE GigId = ? AND Status = ?",
                AttemptState.Abandoned, now, gigId, AttemptState.Started);

        private long LastId() => _db.Scalar<long>("SELECT last_insert_rowid()");

        private string Now() => _clock().ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);

        private static string ResultJson(GigResult result)
        {
            try
            {
                return JsonConvert.SerializeObject(result, Formatting.None);
            }
            catch (JsonException)
            {
                return null; // the report then comes from the state's GigRecord alone
            }
        }

        private void InTransaction(Action body)
        {
            if (_inTransaction) throw new InvalidOperationException("a save transaction is already running");
            _inTransaction = true;
            try
            {
                _db.BeginTransaction();
                try
                {
                    body();
                    _db.Commit();
                }
                catch
                {
                    try
                    {
                        _db.Rollback();
                    }
                    catch
                    {
                        // The connection is gone (it's what failed); SQLite rolls back on the next open.
                    }

                    throw;
                }
            }
            finally
            {
                _inTransaction = false;
            }
        }
    }
}
