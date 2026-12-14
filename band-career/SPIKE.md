# Band Career spike

A throwaway test proving the plumbing: launch a career gig, record every song's result exactly once, come back to the career, keep the data. The UI is YARG's existing list/message dialogs, with no design.

## What it adds

- `Assets/Script/BandCareer/`:
  - `CareerSession` (gig lifecycle + scene hooks)
  - `CareerGameplayMonitor` (in-song fail/result capture)
  - `CareerDb` (own SQLite file)
  - `CareerSpikeMenu` (dialogs)
  - `SongKeys`
- `Assets/Script/BandCareer/Sim/`: plain C# with no Unity (`Mastery`, `SongKey`), in its own assembly.
- Edits to YARG files:
  - `Gameplay/GameManager.cs`: static `SongFinished` event, raised before scores are recorded.
  - `Menu/GameModesMenu.cs`: **Yellow = Band Career**.
- Save file: `<YARG data folder>/bandcareer/spike.db`. Build as a **Dev build** so the data folder is `.../YARC/YARG/dev/`, not your normal YARG's `release/`.

## Written blind

This code was written on a Mac without Unity. **It has never been compiled.** Expect a few compile errors on the first Windows build; fix them there.

## Test checklist (Windows)

| # | Do | Expect |
|---|---|---|
| 1 | Main menu → Game Modes → press Yellow | "Band Career (spike)" dialog |
| 2 | Add 3 songs → Start gig → play all three | Normal band setup once, the songs back to back, then a gig report: 3 results with % and FC, mastery points |
| 3 | No-fail off, fail a song on purpose | That song: "failed", +0 |
| 4 | Fail, choose "Enable No Fail" on the fail screen, finish the song | Still "failed", +0 |
| 5 | Pause → Skip a song | "abandoned", +0; the next song plays |
| 6 | Restart a song halfway, then finish it | One counted result; the restarted try is abandoned |
| 7 | Quit to the menu in the middle of the gig | The report shows; unplayed songs say "not played" |
| 8 | Play a song at 90% speed | "(slowed down, no mastery)" |
| 9 | Kill the game mid-song, reopen, Game Modes → Yellow → Last gig report | The gig was closed out once; the song is "abandoned" |
| 10 | Edit a chart that has mastery (so its hash changes), rescan, play it again | Mastery continues from the old total |
| 11 | Two players | The best human result counts; bots are ignored |
| 12 | Full combo on a fresh song | +100, "MASTERED" |

Failing any row means the integration approach needs rethinking before building on it.
