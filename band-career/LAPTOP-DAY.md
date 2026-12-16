# Laptop day: from a fresh Windows laptop to the first career screens

Ticket T14 (then the Windows half of T15). Written 2026-12-15 on the Mac, which has no Unity, so nothing below has been run on Windows yet. Paths are Windows paths unless they start with `band-career/` or `Assets/` (repo-relative).

## 0. Where things stand (2026-12-16)

- **The rules of the game are built and tested. The screens aren't:** there is no career screen yet, only the spike's plain dialogs, and no Band Career code has ever been compiled in Unity. Today's goal is a working build and the 12 spike checks, not a playable career. The screens (section 7) make it playable.
- Use branch `band-career-spike`. Touring is being built on the Mac on `band-career-road`; leave `Sim/` rules to the Mac and work on the Unity side here, so the two don't collide. Fix a compile error in `Sim/` or `Save/` if you must, as its own small commit, and say so.
- The repo is a public personal fork. Commit as `yaniv297 <yanivb297@gmail.com>` (set it with `git config --local`). Push only when Yaniv asks, to `band-career-spike` on his fork only. No issues, no PRs.

### First message for Claude Code on the laptop

Paste this into Claude Code on the laptop:

> This is my hobby project, Band Career, a career mode in my own YARG fork. I have a fresh Windows laptop. Clone https://github.com/yaniv297/YARG.git, branch band-career-spike, to C:\dev\YARG (section 2 of the runbook says how), then read band-career/LAPTOP-DAY.md, band-career/SPIRIT.md and band-career/SPIKE.md. Take me through LAPTOP-DAY.md from section 1. Do everything you can yourself and tell me in short plain words what I have to click. You do all the Unity work on this computer; the Mac does the game's rules, so don't change those. First goal: the game builds and the 12 spike checks pass. After that, build the career screens in the order of section 7, starting with T16, and show me each one in the game before the next. Commit locally, push only when I ask.

## 1. Install

1. **Git for Windows** (it ships Git LFS). Then:
   ```
   git lfs install
   git config --global core.longpaths true
   ```
   Unity's package manager pulls several packages from git URLs (UniVRM, Minis, openvat, SimpleFileBrowser, CsprojModifier...), so `git` must be on PATH **before** Unity Hub starts.
2. **Unity Hub**, signed in with a free Personal licence.
3. **Unity 6000.3.5f2** (revision `3fa8bc678cb0`, from `ProjectSettings/ProjectVersion.txt`). Easiest: add the project in Hub (step 2.3) and let Hub offer that exact version. Modules:
   - Windows Build Support (Mono) comes with the Windows editor. Nothing else is needed: Standalone uses Mono, not IL2CPP.
   - Microsoft Visual Studio Community 2022: tick it only if you want VS (the repo's `.vsconfig` asks for the "Game development with Unity" workload). Untick it if you use Rider; both IDE packages are in the manifest.
   - Skip Android/iOS/WebGL/docs.
4. **.NET 10 SDK** (the SDK, not the runtime). The Band Career tests and GigSim target `net10.0`; the Mac uses SDK 10.0.405. YARG's README also asks for a .NET SDK for the submodule. Optional: the .NET 8 runtime as well, if you ever run `YARG.Core.UnitTests`.
5. **Blender** (latest), as YARG's README asks. Only one `.blend` is under `Assets/` (`Assets/Art/Meshes/Obsolete/Notes.blend`), so without it you'd get just one import error, but install it and keep the console clean.
6. **Not needed:** CMake or a C++ compiler. `Assets/Plugins/YargAudio/Windows/x86_64/yarg_audio.dll` is committed. Leave **YARG > Audio > Auto Rebuild Native Audio** off (it's off by default); switching it on makes play mode and builds try to compile `Native/YargAudio` with CMake 3.25+.
7. Optional, speeds up the import: add the clone folder and `%LOCALAPPDATA%\Unity` to Windows Defender exclusions.

## 2. Clone and first open

1. Clone to a short path (Unity's `Library` paths get long):
   ```
   set GIT_LFS_SKIP_SMUDGE=1
   git clone -b band-career-spike --recursive https://github.com/yaniv297/YARG.git C:\dev\YARG
   set GIT_LFS_SKIP_SMUDGE=
   cd C:\dev\YARG
   git config --local lfs.url https://github.com/YARC-Official/YARG.git/info/lfs
   git lfs pull
   git submodule update --init --recursive
   git config --local include.path ../.gitconfig
   ```
   (Command Prompt syntax; in PowerShell use `$env:GIT_LFS_SKIP_SMUDGE=1` and `Remove-Item Env:GIT_LFS_SKIP_SMUDGE`.) The art comes from the original YARG, so it doesn't use up the fork's storage. The last line applies the repo's own `.gitconfig` (LF in, native out, blame-ignore file).
2. Check the clone:
   - `git submodule status` shows `0ddc66675b13b7abe514ab0e8c966407390d971f YARG.Core`. There's one submodule: `YARG.Core` at the repo root, from `https://github.com/YARC-Official/YARG.Core` (its `.gitmodules` name says `Assets/Plugins/YARG.Core`, ignore that). YARG.Core has no submodules of its own.
   - `YARG.Core\YARG.Core\package.json` exists. `Packages/manifest.json` loads it as `"in.yarg.core": "file:../YARG.Core/YARG.Core"`, so without the submodule the whole project fails to resolve.
   - `git lfs ls-files` lists files and a `.png` opens as an image, not a 130-byte pointer. LFS covers `*.png *.exr *.jpg *.fbx *.ttf`.
3. Unity Hub > Add > Add project from disk > `C:\dev\YARG`. Open it with 6000.3.5f2.
4. **Safe Mode prompt: click Ignore.** Never enter Safe Mode; the scripts that restore dependencies won't run there.
5. Wait for the first import. The project is about 5,500 tracked files, URP 17.3 with around 200 shaders and shader graphs, plus NuGet restore and the git packages downloading. Plan on 30 to 90 minutes. I couldn't time it from the Mac; note the real number.
6. When the editor is up: **NuGet > Restore Packages** (it should run on its own, run it anyway). `Assets/packages.config` restores ManagedBass, DryWetMidi, sqlite-net 1.6.292, UniRx, ZString, FuzzySharp and a few more into `Assets/Packages/`.
7. Open the Console and clear it. Errors left after a restore and a script reload are real.

### Known first-open errors and fixes

| Symptom | Fix |
|---|---|
| Package Manager: "git not found" / can't resolve `https://github.com/...` packages | Install Git, make sure `git --version` works in a new terminal, restart Hub and the editor. |
| `in.yarg.core` can't be found, or hundreds of `YARG.Core` missing-namespace errors | Submodule missing: `git submodule update --init --recursive`, then reopen. |
| Pink materials, missing fonts, `.png` "could not be loaded" | LFS pointers: `git lfs pull` (or `git lfs fetch` + `git lfs checkout`), then reimport the folder. |
| Missing `ManagedBass` / `SQLite` / `Melanchall` / `UniRx` types | NuGet > Restore Packages, then Assets > Reimport All only if it still fails. |
| Paths over 260 characters, files that won't write under `Library/` | `core.longpaths true` (step 1.1) and a short clone path; enable Windows long paths if needed. |
| One `.blend` import error | Install Blender (step 1.5). |
| "Couldn't rebuild the native audio library" | You switched on Auto Rebuild Native Audio. Switch it off; the committed dll is used. |
| Errors in `Assets/Script/BandCareer/*` or in `GameModesMenu.cs` / `GameManager.cs` | Possible. The Band Career code was written blind and has **never been compiled**. See 3.2. |

**Likely first-open errors from the Band Career code** (12-15 read-through against YARG's source, `reports/precompile-check-2026-12-15.md`). No compile errors were found; every YARG/YARG.Core API, `using` and C# 9 feature checked out. What's left to watch:
- `BandCareer.Sim.asmdef` not seeing Newtonsoft (`The type or namespace name 'Newtonsoft' could not be found` in `Sim/`). Unlikely: YARG.Core's asmdef uses Newtonsoft with the same settings. Fix in 3.2.
- `SQLite` types missing in `CareerDb.cs` / `Save/` only if NuGet restore hasn't run yet (row 4 above).
- A Console *warning* (not an error) `No translation found for key 'Band Career'` from the Game Modes Yellow hint: cosmetic, expected.

## 3. Build and run in the editor

1. Press Play from any open scene. `Assets/Editor/StartScene.cs` always starts play mode from `PersistentScene` (build index 0), which loads the menu.
2. **Band Career compile errors.** Fix them on the laptop (small, mechanical fixes) and keep a list. The likely spots:
   - `CareerSpikeMenu.cs`: `DialogManager.ShowList` / `AddListButton(..., closeOnClick:)` / `ShowLibrarySearchDialog` signatures.
   - `CareerSession.cs` / `CareerGameplayMonitor.cs`: `Setlist`, `SceneIndex`, `MenuManager.NeedsPlayers`, engine/stats member names.
   - `Assets/Script/BandCareer/Sim/BandCareer.Sim.asmdef` not seeing Newtonsoft (it has `overrideReferences: false`, so it should pick up `com.unity.nuget.newtonsoft-json` 3.2.2). If it doesn't: set `overrideReferences` true and add `Newtonsoft.Json.dll` to `precompiledReferences`.
   - `Assets/Script/BandCareer/Save/*` and `CareerSaves.cs` against YARG's sqlite-net (see section 6).
3. **Data folder.** In the editor (and in a Dev build) YARG uses `%USERPROFILE%\AppData\LocalLow\YARC\YARG\dev\`, separate from a YARC Launcher install (`...\release\`). In it:
   - `settings.json`, profiles, the song cache;
   - `logs\` (YARG's own logs);
   - `bandcareer\spike.db` (the spike's save) and later `bandcareer\bands\*.band.db` (T15).
4. **Song library.** Settings > **Songs** tab > **Song Folders**: add a folder, then scan. For the spike, point it at a small folder (10 to 20 songs) copied from the PC library, not all ~6,000. Include:
   - one short song you can full-combo on Easy (row 12);
   - one loose-folder song (`song.ini` + `notes.mid` or `notes.chart`), not a CON, so you can edit its chart for row 10.
   The full library comes with T17, when starting songs are picked.
5. **A player.** Create a profile and connect it (keyboard is fine: menu keys are 1 = Green, 2/Esc = Red, **3 = Yellow**, Enter, Space = Start). Without one, "Start gig" refuses with "Add a player first."
6. **Dev build**, needed for row 9 (you can't kill the editor's play mode the way a crash does): **File > Make Dev Build**. It adds `YARG_DEV_BUILD`, so the build uses the same `...\dev\` data folder and the same `spike.db`. Note the build time.

## 4. The spike checks (SPIKE.md, T14)

Open the spike: main menu > Game Modes > **Yellow (3)**. The button hint may show the raw text "Band Career" or a missing-key marker (it's passed as a localization key); that's cosmetic. The menu has: Add a song (n/3), Remove: ..., Start gig, Mastery so far, Last gig report.

For each row note: **pass / fail**, what the gig report said word for word, and any Console error. A failed row means the integration approach needs rethinking, so stop and send it back before building on it.

1. **Open.** Game Modes > 3. Expect the "Band Career (spike)" list dialog.
2. **A full gig.** Add a song three times through the library search, Start gig, play all three.
   - Expect: band setup/difficulty once for the whole set, the songs back to back with YARG's score screen between them, then back in the menu a "Gig report" dialog with 3 lines: `Artist - Title: 97.3% FC, +N mastery (x/100)`.
   - Then open "Mastery so far": the 3 songs, points and "(1 performances)".
3. **A real fail.** Settings: No Fail **Off**. Start a 1-song gig, fail on purpose. Expect the report line "failed, +0".
4. **Fail, then No Fail.** Same, but on the fail screen choose "Enable No Fail" and finish the song. Expect still "failed, +0".
5. **Skip.** A 2-song gig: Pause > Skip on song 1. Expect song 1 "abandoned, +0", song 2 plays and counts.
6. **Restart.** Pause > Restart halfway through a song, then finish it. Expect one counted result for that song; the restarted try doesn't add mastery. ("Mastery so far" shows the performance count going up by one, not two.)
7. **Quit mid-gig.** A 3-song gig: finish song 1, quit to the menu during song 2. Expect the report: song 1 counted, song 2 "abandoned", song 3 "not played".
8. **Slowed down.** In band setup set Song Speed to 90%, finish the song. Expect "(slowed down, no mastery)", +0.
9. **Crash.** In the Dev build: start a gig, and in the middle of a song kill `YARG.exe` in Task Manager (End task, not Alt+F4). Reopen, Game Modes > 3 > **Last gig report**. Expect that gig, closed out once, with that song "abandoned". Open the spike menu a second time: no second report for the same gig.
10. **Edited chart.** Use the loose-folder song after it has some mastery. Change one note in its chart (REAPER or Moonscraper), save, Settings > Songs > rescan, play it again in a gig. Expect "Mastery so far" to show one row for it, with the old total carried on (not a new row from 0).
11. **Two players.** Two profiles on two devices (keyboard + a controller), play a song where one plays clearly better. Expect the better human's % and FC in the report. Then add a bot profile alongside a human: the bot never counts. Bots only: "no human players".
12. **Full combo.** A song with no mastery yet, FC it (Easy is fine). Expect "+100" and "MASTERED".

Also note: the import time, the Dev build time, and whether anything in YARG's normal flow broke (Quickplay still works, the score screen still shows, YARG's own Career entry on Game Modes still opens).

## 5. Save layer checks (T15, Windows half)

The save layer (`Assets/Script/BandCareer/Save/`, `CareerSaves.cs`) was built and tested on the Mac against NuGet `sqlite-net-pcl` 1.6.292, the same version YARG ships (all 33 tests pass on it, checked 12-15). In the game it compiles into Assembly-CSharp (no asmdef) against YARG's own sqlite-net.

Now, on laptop day:

1. **Which sqlite-net YARG ships.** `Assets/packages.config` says `sqlite-net` **1.6.292** (restored by NuGetForUnity); the native library is `Assets/Plugins/Sqlite3/Windows/x86_64/sqlite3.dll`. In the IDE, go to the definition of `SQLiteConnection` in `Assets/Script/BandCareer/Save/SqliteNetSaveDb.cs` and note the file or assembly it opens.
2. **It compiles.** No Console errors in `Save/*.cs` or `CareerSaves.cs`. `SqliteNetSaveDb` uses `new SQLiteConnection(path)`, `Execute`, `Query<T>`, `ExecuteScalar<T>`, `BeginTransaction`, `Commit`, `Rollback`, `DatabasePath`; all must resolve on 1.6.292. `CareerSaves` needs `YARG.Helpers.PathHelper.PersistentDataPath`, Newtonsoft and `BandCareer.Sim`.
3. **Name clash, by design for now.** The spike's `CareerDb.cs` has `GigRow`, `AttemptRow`, `AttemptResultRow` in `BandCareer.Game`; the save layer has its own in `BandCareer.Save`. Don't import `BandCareer.Save` into a file that uses the spike rows. `CareerDb` is retired in T21, when `CareerSession` moves onto `BandSave`.
4. **The Save tests on Windows:**
   ```
   cd C:\dev\YARG
   dotnet test band-career/tests/BandCareer.Save.Tests
   ```
   Expect 40 passing (Mac, 2026-12-16). They run on real SQLite files, so this also checks Windows file locking.

Later, once it's wired in (T17 / T21), and not before:

5. Kill YARG mid-song in a band's gig, reopen the band: the gig is processed once and the songs really played keep their mastery/debut.
6. Two bands list on Your bands and open separately; playing with one doesn't change the other's file.
7. Creating a band works: the `<slug>-<id>.band.db.creating` file is renamed to `.band.db` (Windows refuses the rename if sqlite-net still holds the handle), and no `.creating` or `-journal` file is left in `...\dev\bandcareer\bands\`.

### 5b. Rated-songs playlist (T51)

Needs nothing but a song scan. After YARG starts, the log should say `Band Career: rated-songs playlist has N songs`, with N close to the number of rated songs you own. In song select, switch to the Playlists view: "Band Career: rated songs" should be there, and its songs should play in Quickplay and Karaoke. Restart once and check there's still only one copy. Full list in `tickets/T51-rated-songs-playlist.md`.

## 6. Sim tests and GigSim on the laptop

From `C:\dev\YARG`:

1. `dotnet test band-career/tests/BandCareer.Sim.Tests`. Expect the same count as the last Mac run (586 on 2026-12-16; it grows as tickets land; the last commit message or BOARD says the current number). The project copies `Assets/StreamingAssets/BandCareer/**/*.json` in as live data, so this also proves the data files came through the clone.
2. GigSim, Release build:
   ```
   dotnet run --project band-career/tools/GigSim -c Release -- scenarios --seeds 5 > gigsim-scenarios.txt
   dotnet run --project band-career/tools/GigSim -c Release -- gig --venue windmill --top indie:8 --seed 7 --summary
   ```
   GigSim is deterministic, so the laptop must match the Mac exactly. On the Mac (2026-12-16):
   - `scenarios --seeds 5`: 9 PASS and `3 flag(s).`, the flags being [3] Quitting after the first song, [5] Booking above your level early, [7] Tiny venues forever.
   - the `gig` line: `attendance 64/150  reaction 0.177  fee 60  costs 40  buzz 0.02  fans 8`.
   Any difference means a platform issue (culture, float or file order). Send back `gigsim-scenarios.txt` either way so it can be diffed in full.
3. If a test fails only on number formatting, note the laptop's Windows region/format setting.

## 7. After the spike passes: the order

From BOARD.md, the Windows screen tickets, in this order:

1. **T16** Screen kit (History-clone list screen, MenuManager hook). Do the section 5 compile checks first, same session.
2. **T17** Your bands + Create band. Closes T15's two-bands and `.creating` rename checks.
3. **T18** Home + Continue + inbox preview.
4. **T19** Repertoire.
5. **T20** Live: venues and booking.
6. **T21** Setlist builder + playing the gig. Moves `CareerSession` onto `BandSave` and retires `CareerDb`; closes T15's kill-mid-song check.
7. **T22** Gig report.

Then T23 Inbox, T24 Designer view, and T25 (first playtest). T36 (Records screens) and T37 (venue looks) come after. Then **T79**: an agent builds the career venue in Unity batch mode (research/yarg-venues-2026-12-16.md); Yaniv doesn't hand-build venues.

## 8. What to send back

1. The 12 spike rows: pass/fail each, plus the report text for rows 2 to 12 (copy or screenshot).
2. Screenshots: the spike menu, one gig report, "Mastery so far" after row 12.
3. Every compile error you hit and the fix you made (a `git diff` of the laptop changes, or a commit once the repo question is settled).
4. Logs, if anything misbehaved: `%LOCALAPPDATA%\Unity\Editor\Editor.log` and the newest file in `%USERPROFILE%\AppData\LocalLow\YARC\YARG\dev\logs\`.
5. `%USERPROFILE%\AppData\LocalLow\YARC\YARG\dev\bandcareer\spike.db` after the run.
6. Section 5: where `SQLiteConnection` resolved, whether `Save/` compiled, and the Save test summary line.
7. Section 6: the Sim test summary line and `gigsim-scenarios.txt`.
8. Times: first import, a later reopen, the Dev build.
