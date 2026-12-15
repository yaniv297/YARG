# Pre-compile check of the Unity-side Band Career code (2026-12-15)

Read-only review on the Mac, without Unity, against YARG at `f138f9e` plus the working tree, YARG.Core at `0ddc666` (the submodule commit), and `Assets/packages.config` / `Packages/manifest.json` / `ProjectSettings` read from git (sparse checkout).

**Scope:** `Assets/Script/BandCareer/*.cs`, the Unity-facing part of `Save/` (`CareerSaves.cs`, `SqliteNetSaveDb.cs`), the spike's lines in `GameManager.cs`, `GameModesMenu.cs` and `SongContainer.cs`, and whether `Sim/` builds under Unity's limits.

**Result:** no compile errors found. 3 behaviour problems fixed, 7 notes left for the laptop or the Sim owners. Mac tests after the fixes: Sim 272/272, Save 33/33.

## Fixed

| # | Where | Problem | Fix | Confidence |
|---|---|---|---|---|
| F1 | `CareerSession.cs:82-87` (`StartGig`) | `GlobalVariables.State.IsPractice` is set only by `MusicLibraryMenu.cs:339` (and the pause toggle). Nothing clears it when you leave the library. Open Practice, back out to Game Modes, press Yellow, and the gig starts as practice. `OnGameplayLoaded` then skips it, `GameManager.EndSong` returns before `SongFinished`, and every song reports "not played". A leftover `CurrentReplay` would do the same through `IsReplay`. | Reset `IsPractice`, `CurrentReplay` and `PlayingWithReplay` before `SetPlaybackSong`, the same three lines `MusicLibraryMenu` runs for Quickplay. | High |
| F2 | `CareerSpikeMenu.cs:82-106` (`PickSong`) | `LibrarySearchDialog` calls the select action only when you pick a song. Cancel just clears the dialog, so after a Cancel the spike menu never came back. | Start `ReopenWhenClear` once the search dialog opens, so the menu returns however it closes. Also null-guard `DialogManager.Instance`. | High |
| F3 | `RatedSongsPlaylist.cs:68` | Used `Application.streamingAssetsPath`. YARG's own code reads `PathHelper.StreamingAssetsPath`, which is cached at startup and safe on any thread (Genrelizer, SongSources, VenueAutoGenerationPreset). This wasn't an error, because the call runs on the main thread (see Threading). | Switched to `PathHelper.StreamingAssetsPath`. Dropped `using UnityEngine`; added `using YARG.Helpers`. | High (that it's harmless) |

## Checked and fine

**APIs.** Each was checked against source for name, signature, accessibility, namespace and return type:

- `GameplayBehaviour`:
  - `GameManager` property;
  - `DisableUntilSongStarts`, `GameplayAwake`, `GameplayDestroy`, `OnSongStarted`;
  - `GameManager.SongStarted` fires on subscribe if the song has already started.
- `GameManager`: `EngineManager`, `Players` (`IReadOnlyList<BasePlayer>`), the new static `SongFinished`.
- `EngineManager.OnSongFailed` (delegate `SongFailed()`, YARG.Core).
- `BasePlayer`: `IsBot`, `IsActive`, `Player.IsReplay`, `Player.Profile`, `BaseStats.Percent` (float), `IsFc`, `Score`.
- `YargProfile`: `Id`, `Name`, `CurrentInstrument`, `CurrentDifficulty`.
- `Setlist`: `Reset`, `Playlist.AddSong`, `TryStart(out)`, `IsPlaying`.
- `MenuManager`: `NeedsPlayers`, `Instance.PushMenu(Menu.DifficultySelect)`.
- `ToastManager`: `ToastWarning` and `ToastError` with a string.
- `GlobalVariables.State`: a static field, so the mutating `SetPlaybackSong` changes it in place. Also `SceneIndex.Gameplay` and `SceneIndex.Menu`.
- `PersistentState`: `IsReplay`, `IsPractice`, `CurrentSong`, `SongSpeed`.
- `DialogManager`:
  - `IsDialogShowing`, `ShowList`, `ShowMessage`, `ShowLibrarySearchDialog(string, Action<SongEntry>)`, `ClearDialog`;
  - `ListDialog.AddListButton(string, UnityAction, bool closeOnClick)`.
- `PathHelper.PersistentDataPath` and `PathHelper.StreamingAssetsPath`.
- `PlaylistContainer`: `Playlists`, `CreatePlaylist`, `SavePlaylist`. `Playlist`: `Name`, `Author`, `SongHashes` (public fields).
- `SongContainer.SongsByHash`.
- `SongEntry`: `Hash`, `Artist.Original`, `Name.Original`, `YargGuid`. `RBCONEntry.RBSongId`.
- `YargLogger.LogInfo(string)` and `LogException(Exception, string)`.
- `NavigationScheme.Entry(MenuAction, string, Action)`. The zero-argument lambda picks the `Action` overload, not `Action<NavigationContext>`.
- UniTask 2.5.3: `DelayFrame`, `WaitUntil`, `UniTaskVoid.Forget`.
- sqlite-net 1.6.292: every call is covered by the Mac Save tests or by YARG's `ScoreDatabase`.

**Usings and name lookup.** A script indexed every type declared in YARG `Assets/Script` and YARG.Core, plus the main Unity, UniTask, SQLite and Newtonsoft types. It then checked every capitalised identifier in the BandCareer and Save files against their `using`s. No identifier resolves in two imported namespaces, and none hits a global-namespace type. No file is missing a `using`.

**Spike edits to YARG files:**

- `SongContainer.cs:240`: `BandCareer.Game...` resolves to the global `BandCareer` namespace. There's no `YARG.BandCareer` and no type of that name.
- `GameModesMenu.cs:29-30`: already uses `global::`.
- `GameManager.cs:54-57`: the event sits above `[Header("References")]`, so the header still applies to `_trackViewManager`.

**C# version.** Unity 6000.3 compiles C# 9. The BandCareer files use C# 8/9 features only: `??=`, `is not int x` (its definite assignment holds in both `||` uses), and target-typed `new()`. No file-scoped namespaces, records, `init`, list patterns or raw strings.

**Nullable and warnings.** No `csc.rsp` is tracked, `additionalCompilerArguments` is empty, and Assembly-CSharp has no nullable context (`EnableNullability.props` applies only to YARG.Core). Warnings stay warnings.

**Threading.** `RunRefresh` is called only from the main thread: `LoadingScreen` (after a `RunOnThreadPool` await, which returns to the main thread by default), `SongManagerHeader` and `MusicLibraryMenu`. The scan runs on the pool, but `RunRefresh` itself only polls it with `await UniTask.NextFrame()`, whose continuation runs on the PlayerLoop, which is the main thread. So `RatedSongsPlaylist.Refresh`, `PlaylistContainer` and `Application.*` are all used on the main thread. YARG's next lines (`SongSources.LoadSprites`, `MusicLibraryMenu.SetReload`) assume the same. `PlaylistContainer.Initialize` runs in `GlobalVariables.Awake`, before the loading screen's scan.

**Scene hooks.** YARG loads scenes additively (`GlobalVariables.LoadSceneAdditive`). `sceneLoaded` fires after the gameplay scene's `Awake`s, so `GameManager` and its `EngineManager` exist when the monitor is added. The scene becomes active only after the load, which is why `MoveGameObjectToScene` is correct. `LoadScene(Menu)` calls `Setlist.Reset()` before the menu loads, so `Setlist.IsPlaying` is always false in `OnMenuLoaded`. Pause > Quit goes through `ForceQuitSong`, which resets `State` and loads Menu.

**Events.**

- `SongFinished` and `OnSongFailed` are removed in `GameplayDestroy`. That only runs if `GameManager` was found, which is also the only case where they were added.
- `sceneLoaded` and `Application.quitting` are static and use the `-=` then `+=` pattern.
- Enter Play Mode Options are enabled with flags 0, so the domain still reloads.
- Nothing leaks.

**Spike row classes vs Save row classes.** `GigRow`, `AttemptRow` and `AttemptResultRow` exist in both `BandCareer.Game` and `BandCareer.Save`.

- No file imports both namespaces. `CareerSaves.cs` imports `BandCareer.Save` but uses only `BandLibrary` and `SqliteNetSaveDb`.
- They're separate SQLite files, and sqlite-net keys its mappings by `Type`.
- No namespace or type is called `Game`, `Save` or `Sim`. In Unity, `BandCareer.Game` and `BandCareer.Save` share Assembly-CSharp, so such a name would become a namespace there but not on the Mac.

**Sim under Unity:**

- `band-career/tests/Sim/BandCareer.Sim.csproj` builds every `Sim/**/*.cs` as `netstandard2.1` with `LangVersion 9.0`. The Sim tests and the Save project reference that project; nothing builds Sim for `net10.0`. Built clean on 12-15, so Sim uses no BCL API newer than netstandard2.1.
- Unity's .NET Framework profile (`apiCompatibilityLevel: 3`) includes netstandard2.1.
- No `record`/`init` (netstandard2.1 lacks `IsExternalInit`) and no `System.Random`.
- The only third-party package is Newtonsoft. `YARG.Core.asmdef` uses Newtonsoft with the same settings (`references: []`, `overrideReferences: false`), so `BandCareer.Sim.asmdef` should see `com.unity.nuget.newtonsoft-json` 3.2.2 the same way. The Mac uses 13.0.3 and Unity's package is 13.0.2, with no API difference for `JObject`/`ToObject`.
- `noEngineReferences: true` and no Unity usings.

**APIs that exist only in newer runtimes:** none.

## Left (no change made)

| # | Where | Note | Action | Confidence |
|---|---|---|---|---|
| L1 | `GameModesMenu.cs:29` | "Band Career" is passed as a localization key. `Localize.Key` shows it raw and logs `No translation found for key 'Band Career'` whenever the hint text is built. Cosmetic. | Left (YARG file; fixing it means adding a localization key). Already mentioned in LAPTOP-DAY §4. | High |
| L2 | `CareerGameplayMonitor.cs:75` | Stores `profile.CurrentInstrument`. For vocals, YARG's `RecordScores` uses `vocalSession?.ScoreInstrument ?? profile.CurrentInstrument`. Only stored, so it doesn't affect mastery. | Left; copy YARG's line when the monitor moves onto `BandSave` (T21). | High |
| L3 | `CareerDb.cs` / `Save/SaveRows.cs` | Duplicate row class names. Compiles today. At T21, a `BandCareer.Game` file that adds `using BandCareer.Save;` and writes `GigRow` silently gets the spike's class: the enclosing namespace beats a `using`, so there's no ambiguity error to warn you. | Left (by design until T21; LAPTOP-DAY §5.3). Retire `CareerDb` first, or fully qualify. | High |
| L4 | `Sim/BandCareer.Sim.asmdef` | Newtonsoft auto-reference, as above. | Left; the fallback is already in LAPTOP-DAY §3.2. | Medium-high that it just works |
| L5 | `Save/SqliteNetSaveDb.cs` | YARG restores NuGet `sqlite-net` 1.6.292 (P/Invoke to the shipped `sqlite3`). The Mac tests use `sqlite-net-pcl` 1.6.292. Same source and public API, different native provider. The SQL uses nothing recent (no UPSERT, RETURNING, STRICT, JSON or window functions). | Left; the laptop check is LAPTOP-DAY §5.1-5.4. | High |
| L6 | `Sim/Core/Rng.cs:19` (Sim owners) | `Rng.For` hashes `Convert.ToString(part, InvariantCulture)`. .NET Core 3.0+ prints doubles as shortest round-trip, while Mono / .NET Framework prints `R`/G15, so a `double` part would give different streams on the Mac and in the game. All current call sites pass strings, ints and enums, so it's fine today. Separately, `Math.Exp`/`Pow` can differ in the last bit between Mac libm and Windows Mono. If GigSim on the laptop doesn't match the Mac (LAPTOP-DAY §6.2), look there first. | Reported, not edited (Sim is off-limits). Suggest passing only integers/strings to `Rng.For`. | Medium |
| L7 | `LAPTOP-DAY.md` §6.1 | Says "Expect 227 passing". It was 272 at 12-15 evening and is still moving while the Sim agents add tests. | Left for whoever finishes the Sim work. | n/a |

## Test runs (12-15)

- Before the fixes: the first Sim run showed 3 failures, including `TrackSuggestionTests.TheSameTracklistGetsTheSameSuggestions`. A rerun minutes later passed 271/271, so these came from other agents' Sim edits in progress, not from this review.
- After the fixes: `BandCareer.Sim.Tests` 272/272 and `BandCareer.Save.Tests` 33/33. The fixes touch only Assembly-CSharp files, which these tests don't compile.
