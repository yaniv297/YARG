# T15 Saving

**Status:** doing (Mac part done 2026-12-15; Windows verify left) · **Where:** Mac (code), Windows (verify) · **Depends on:** T11, T14 · **Rules:** S1-rules §2

One SQLite file per band: state JSON + history tables, one transaction per command, band list, stale-gig recovery.

**Done when:**
- [ ] Kill YARG mid-gig: reopening loses nothing really played and processes the gig once (Mac: tested on real SQLite files; Windows: needs the T21 wiring)
- [ ] Several bands listed and opened independently (Mac: tested; Windows: needs the T17 screen)

## Done on the Mac

`Assets/Script/BandCareer/Save/` (namespace `BandCareer.Save`), plain C#, no Unity, nothing added to the Sim:
- `ISaveDb`: the SQL connection interface (Execute, Query<T>, Scalar, Begin/Commit/Rollback).
- `SqliteNetSaveDb`: the adapter over **sqlite-net** (`using SQLite;`), the library YARG's `Scores/ScoreDatabase.cs` already uses.
- `SaveSchema`: tables `State`, `Gig`, `GigSlot`, `Attempt`, `AttemptResult`, `Message`, versioned by `PRAGMA user_version`. Raw SQL, no sqlite-net attributes.
- `BandSave`: one band's file.
  - `Commit` / `Run(cmd, sim)`: the new state and the messages it posted go in one transaction. A `Revision` check stops two sessions on one file overwriting each other.
  - Gig flow (the UI_RESPONSE §6 save points): `StartGig(plan)` → `StartAttempt` (closes any open attempt as abandoned) → `MarkFailed` / `SkipAttempt` / `CompleteAttempt` (only once) → `ResolveGig(career, gigId)`.
  - `ResolveGig` marks the gig processed in the same transaction as its state, slot outcomes, `ResultJson` (the full GigResult for the report) and messages. A second call does nothing.
  - `Recover(career)`: on open, each unprocessed gig is processed once, and its unfinished attempts become abandoned.
- `GigAttempts`: attempts → `RawSlotResult`s. The last attempt counts. Unfinished with a later song started = skipped. Unfinished with nothing after = the quit/crash point (not reached → cut short). A slot with no attempt but a later one started = skipped, so the later songs still count. Bots never count.
- `BandLibrary`: `List()` (name, latest in-game date, funds, last save, status Ready / GigToRecover / TooNew / Damaged), `Create` (writes `<slug>-<id>.band.db.creating`, then renames it, so no other file is touched), `Open(path, career)` (opens, then recovers).
- `StateJson` + `StateMigrations`: per-version JSON steps on a JObject, plus a null-collection normalize.
  - No steps exist yet: the S2 fields were plain additions to v1, and a pre-S2 v1 save loads with them defaulted.
  - A save from a newer build is listed but never opened or changed.

Decisions made here:
- A gig where no song was ever started is **discarded**, not resolved: the booking stays and the player can start it again.
- A gig the Sim refuses on recovery is marked **void** with the error, so the band still opens.

Game side: `Assets/Script/BandCareer/CareerSaves.cs` gives the folder (`<data>/bandcareer/bands/`) and a `BandLibrary` over `SqliteNetSaveDb`.

Tests: `cd band-career/tests/BandCareer.Save.Tests && ~/.dotnet/dotnet test`. There are 33, on real SQLite files.
- The Save sources are compiled as netstandard2.1 / C# 9 by `band-career/tests/Save/BandCareer.Save.csproj`, against NuGet `sqlite-net-pcl` 1.6.292 (YARG's version; 33/33 pass).
- The tests use a newer native `SQLitePCLRaw.lib.e_sqlite3`, because 1.8's has no osx-arm64 build.
- They cover: a rich-state round trip; all-or-nothing commits, by throwing or by killing the connection mid-write; a gig is never processed twice; a kill mid-gig is resolved once on reopen; restart, skip, fail, slow and bots; discard and void; the band list, independence and newer/damaged files; and migrations.

## Left for Windows

1. **Compile**:
   - `SqliteNetSaveDb` against YARG's own copy of sqlite-net. It uses Execute, Query<T>, ExecuteScalar<T>, BeginTransaction, Commit, Rollback and DatabasePath. Check which version YARG ships.
   - `CareerSaves` (`PathHelper.PersistentDataPath`).
   - The Save folder compiles into Assembly-CSharp. It has no asmdef and needs Newtonsoft + BandCareer.Sim.
2. **Name clash**: the spike's `CareerDb.cs` has `GigRow` / `AttemptRow` / `AttemptResultRow` in `BandCareer.Game`.
   - Retire `CareerDb` when T21 moves `CareerSession` to `BandSave`.
   - Until then, don't import `BandCareer.Save` in a file that uses those spike rows.
3. **Wire it in** (T17/T21):
   - `CareerSession` keeps the open `BandSave`.
   - The gig starts with `StartGig`.
   - The monitor calls `StartAttempt` / `MarkFailed` / `CompleteAttempt` with an `AttemptResultRow` per player, bots included with `IsBot`. It calls `SkipAttempt` if the pause-menu skip can be detected; otherwise skips are inferred.
   - Back in the menu, `ResolveGig`.
   - Opening a band goes through `CareerSaves.Library.Open(path, career)`, and `save.Recovered` feeds the report.
4. **Verify**:
   - Kill YARG mid-song, reopen: the gig is processed once, and the played songs keep mastery/debut.
   - Two bands listed and opened independently.
   - `File.Move` of the `.creating` file works on Windows. sqlite-net must have fully closed the handle.
