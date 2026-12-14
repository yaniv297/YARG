# Band Career UI: response from the build side

**Replying to:** `vision/BAND_CAREER_UI_DESIGN.md` (revised UX proposal, December 2026)
**Checked against:** YARG `dev` @ 01c3a72 and YARG.Core @ 0ddc666
**Mockups in this combined style:** the "Band Career screens" canvas, revised to match this document

Nothing in the proposed UX is blocked by YARG. Its playing, result capture, setlist playback and return-to-menu already work the way the vision needs.

The cost is in layout. List screens are cheap, because they're built from YARG's own list screen. Card layouts (Home, the header's week strip, the two-column setlist builder, the report) have to be laid out in code.

The UX needs three adjustments: guitar navigation, booking outcomes and chart positions. All of them are below.

## 1. What I'm adopting as written

- No inbox-driven design. Home shows the next commitment, the band's areas and an inbox preview. *(Updated 2026-12-14: Yaniv wants an inbox somewhere, not at the centre. See DECISIONS.md, "Inbox".)*
- Bookings are player-initiated from a venue directory. Invitations are extra.
- **Live debut rule:** a song can be simulated only once it's mastered *and* has had a real live performance.
- At least one manual song per ordinary gig.
- Songs never leave the catalogue: no retiring, no restoring. (My earlier Repertoire mock had "drop from repertoire"; it's gone.)
- Days plus a **Continue** button, in place of my "weeks per action".
- Records are organised around projects. My Band is one screen with tabs. Finances opens from the header.
- Hidden values are shown only as words. Facts (accuracy, FC, attendance, money, sales) are shown as numbers.
- The visual direction: YARG's look, plus cards, album art and a persistent calendar strip. The revised mockups show the combination.

## 2. Where I'd change the vision

| Vision | Change | Why |
|---|---|---|
| Five top tabs reachable from every management screen | Keep the tabs, which are YARG's own `HeaderTabs`. Switch them with **Left/Right**, with **Select** as a fallback that cycles to the next tab. **Start = Continue.** The frets stay with the screen. | A guitar has five frets, strum, Start, Select and a d-pad. YARG's default guitar menu bindings map all of them, Left/Right included (`Input/Bindings/Reusable/Defaults/ReusableBindingSetDefaults.FiveFretGuitar.cs` L266+). Not every guitar's d-pad is comfortable, hence the Select fallback. |
| A clickable timeline in the header | The 7-day strip stays, **read-only**. The full calendar is a list of commitments on Live, plus one fret on Home. A calendar grid screen comes later. | A focusable header would steal strum and fret input from every screen. |
| Booking can be rejected or answered with an alternative slot | First slice: **accepted** or **not yet**, with a reason in words. Support slots arrive later as invitations. | The alternative-slot negotiation is a second booking flow inside the first one. |
| Chart positions shown for releases | First slice: **sales plus reception in words.** Charts later. | A chart needs a simulated market of competing releases. That's a whole system. |
| Pick a 4–6 song starting repertoire from the library | First slice: the library search dialog in a loop ("Add another / Done"). A dedicated multi-select picker with previews comes later if the loop feels clumsy. | YARG's `LibrarySearchDialog` returns one song and closes (`Menu/Common/Dialogs/LibrarySearchDialog.cs`, `DialogManager.ShowLibrarySearchDialog` L222). |
| Venue photography or illustrations | Album art and typography only in the first slices. Venue images are optional and come later. | Loading images at runtime is solved: YARG does it in `Gameplay/Visuals/TrackMaterial.cs` L278. *Sourcing* the images is the work. |
| Simulated results "informed by prior real performances" | Agreed. A simulated slot draws from the band's own manual results for that song and is never better than the best of them. | Keeps playing worth more than simulating. |

## 3. Performance rules (§9 and question 5)

These are simple rules, one case each:

| Case | Rule |
|---|---|
| **Performed** | A manual slot that reached the end of the song at 100% speed. A fail that continued with no-fail still counts as performed, marked rough. |
| **Live debut** | A song's first performance in a gig. Rehearsals never count as a debut. |
| **Simulation eligible** | Mastered *and* debuted. Never forced: the player can always play it. |
| Restart during a show | The last attempt counts. |
| Skip during a show | The slot wasn't performed. The show goes on and the crowd notices. |
| **Quit during a show** | The show ends there: **cut short**. No fee, no new fans, no reputation gain. Songs already completed keep their mastery and debut, because they were really played. |
| Crash or kill | Handled like a quit, the next time the career opens. |
| Slowed down (< 100%) | Practice, not a performance: no debut, no mastery. |
| Instrument and difficulty | Any counts for now. Mastery is per song for the band, from the best human result in the slot. Bots never count. Calibrating by difficulty is an open design question. |
| Recorded once | Already built into the spike: an attempt table, plus a gig that's processed once in one transaction. |

## 4. Time model (question 6)

- **Days.** The calendar is a list of events: gigs, recording sessions, release days, invitation deadlines.
- **Continue** advances one day at a time, running the day's tick, and stops at the first day with a required event or decision. With nothing booked, it stops after 7 days. It can never pass a booked gig.
- Slow things (sales, momentum, trends) update on each Monday's tick.
- **Deterministic:** randomness is seeded from the band's seed, the date and the event. The same choices give the same outcome.
- **No background processing.** All of it runs inside Continue, as plain C# that takes milliseconds.
- Starting numbers, for tuning:
  - booking lead time 7–21 days, depending on venue size;
  - a rehearsal takes 1 day;
  - recording a single takes 2 scheduled days.

## 5. Screen and component architecture (questions 1, 2 and 7)

| Building block | Source | Used for |
|---|---|---|
| **Career shell:** header with band, date, funds, 7-day strip and tabs | Built in code once, kept alive while the career is open. Each career screen re-parents it when it opens. | All management screens |
| **List screen** | A runtime clone of YARG's History screen (`ListMenu` + rows + scrollbar) | Career selection, Repertoire, Live, Records, History |
| **Detail panel** | Code-built kit: text styles, meter, album art via `SongEntry.LoadAlbumData` (`MusicLibrary/Sidebar.cs` L594–601) | Song, venue and release detail |
| **Cards** | Code-built kit | Home, My Band overview |
| **Report page** | Code-built kit | Gig report, release reception, rehearsal summary |
| **Setlist builder** | Two list columns: the set and the available material | Gig preparation |
| Dialogs | YARG's `DialogManager`: list, text input (`ShowRenameDialog`), message, library search | Choices, names, confirmations, picking songs |
| Song previews | YARG's `Audio/PreviewPlayer.cs`: a standalone class the music library also uses | Repertoire, setlist, picker |
| Help bar | Drawn by YARG from each screen's fret scheme | Everywhere |

**Combined views:**
- **Rehearse** is an action on Repertoire with a small summary, not a mode.
- **Live** is one list with sections: Upcoming, Invitations (later), Venues.
- **Records** is one list with sections: Projects, Discography.
- **Calendar** in the first slice is the Upcoming section plus the header strip.
- **Finances** in the first slice is a panel: balance, last five transactions, upcoming costs.

**Header persistence without fragile upstream changes.** YARG's own files change in one place only, `MenuManager`, where we:
- register our menus;
- add our screen ids;
- add one entry to the list of menus the game may return to after songs.

That's about 15 lines. The shell and every screen live in our own folder.

**Visual polish without prefab editing (question 7):**
- Iterate in the **Unity Editor's Play mode** on Windows, not by making builds.
- Keep layout numbers in one C# file.
- Add a dev key that rebuilds the open career screen.
- Screenshots come back to me for review.
- YARG already ships what we need: Barlow and Red Hat Display, its `MenuColors` palette, header, dialog and selection sprites, and star, instrument and difficulty icons.
- What's missing is content (venue images, logos), not tooling.

## 6. The smallest end-to-end build (question 4)

This is the spike that's already written. Its only missing piece is a native screen in place of dialogs.

1. **Enter.** Game Modes → Yellow "Band Career" → career screen (the History clone). The band's database opens.
2. **Start.** "Play test gig" with three fixed songs.
   - **Save point 1:** the gig row is written.
   - YARG's setlist starts, then band setup and difficulty, once for the whole set.
3. **Each song loads.**
   - **Save point 2:** the attempt is recorded as started.
   - A small monitor is attached to the song. It records a fail at the moment it happens.
4. **Each song ends.** Through the spike's `SongFinished` hook in `GameManager.EndSong`:
   - **Save point 3:** the attempt is completed, with each player's accuracy, FC, score, instrument and difficulty.
5. **YARG's score screen.** Continue goes to the next song in the set.
6. **The set ends, or the player quits.** The menu scene reloads and YARG reopens the career screen.
   - **Save point 4:** the gig is processed once, in one transaction.
   - The report shows.
7. **Skip, quit, restart and crash** leave attempts that were started but never finished. They become abandoned. A gig that was never processed is processed the next time the career opens.

## 7. A single release early (question 8)

Yes, in the slice right after the first gig loop.

**In:**
- A Records list.
- A "new single" project: one song (must be mastered and debuted), an optional B-side, one studio at a fixed cost, and a release date on the calendar.
- A promotion choice: none, small or big.
- After release, weekly reception: sales plus words.
- Gig crowds react to familiarity ("they knew the single").
- Song detail shows "Released single".

**Out:** EPs and albums, sequencing, studio choice, artwork editing, labels, charts, campaigns.

## 8. Verified facts vs untested assumptions (question 9)

| Claim | Status | Where |
|---|---|---|
| A setlist plays back to back, with band setup once | Verified | `Playlists/Setlist.cs`, `Menu/DifficultySelect/DifficultySelectMenu.cs` |
| End-of-song results include accuracy, FC, score, instrument, difficulty | Verified | `Gameplay/GameManager.cs`, `EndSong` |
| No-fail never reports a fail; continuing after a fail resumes the same song | Verified | `Gameplay/EngineManager.FailMeter.cs` L146–167, `Gameplay/HUD/Pause/FailPause.cs` |
| The game returns to a career menu after songs | Verified | `Menu/MenuManager.cs` L38–46 (allowed last-open menus) |
| List screens, category rows, tabs settable from code | Verified | `Menu/Common/ListMenu/`, `Menu/Common/Header/HeaderTabs.cs` |
| Guitar has Start, Select, d-pad Left/Right in menus | Verified (defaults) | `ReusableBindingSetDefaults.FiveFretGuitar.cs` L266+ |
| Song previews reusable | Verified | `Audio/PreviewPlayer.cs` |
| Images load from files at runtime | Verified | `Gameplay/Visuals/TrackMaterial.cs` L278 |
| One dialog at a time; library search returns one song | Verified | `DialogManager.ShowDialog` L254, `LibrarySearchDialog.cs` |
| Cloning the History screen at runtime and swapping in our logic | **Untested** | First Windows test |
| One header object shared across career screens | **Untested** | First Windows test |
| Our menus register before YARG opens the last menu | **Untested** | Needs the first build |
| Start is free on career screens | **Untested** | Start toggles the player card wherever the band strip shows (`Menu/Overshell/OvershellMenu.cs` L251); career screens won't show it. |
| The whole spike | **Written, never compiled** | `band-career/SPIKE.md` checklist |

**Obstacles that change the UX:** none block it. Two shape it:
- the one-dialog-at-a-time, single-select library picker;
- the fact that every visual beyond YARG's own assets needs image files someone has to make or find.

## 9. Plan, in order

| # | What | Built on | Done when |
|---|---|---|---|
| 0 | Unity 6000.3.5f2 on Yaniv's new Windows laptop (arriving in a few days; not the old PC), clone, Dev build, run the spike checklist | Windows | All 12 checks pass |
| 1 | One native career screen (History clone) in the spike | Windows | The 3-song gig runs from a native screen and returns to it |
| 2 | Simulation core, tests first | Mac | Band, days + Continue, repertoire, mastery + debut rules, 3 scenes, ~12 venues, booking, cash: all unit-tested |
| 3 | First real career slice | Windows | §16's acceptance criteria minus the single: create band, pick songs, book, advance, build setlist, perform, report, quit and reopen |
| 4 | Single release + reception over time | Both | A released single changes later gig reports |
| 5 | Designer view + 100-song metadata pilot | Both | Hidden values visible to the designer; tuning starts |
| 6 | My Band tabs, full calendar, invitations, EP/album, tours | Later | — |

Until the laptop arrives, the work is Mac-side: specs and tickets, and step 2 (needs the .NET SDK on the Mac). The metadata pilot can run alongside steps 1–3 once the attribute list is signed off.

## 10. Decisions needed from the vision side

1. Confirm the performance rules in §3, especially "quit mid-show = no fee, no fans".
2. Booking outcomes in the first slice: accepted / not yet only?
3. The starting numbers in §4: booking lead times, action costs, how far Continue goes when nothing is booked.
4. The attribute list for the tagging pilot.
5. Co-op and difficulty: is "any difficulty counts, best human result" right for now?
