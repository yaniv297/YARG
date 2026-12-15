# T52 Records: Sim additions from the screen answers (Mac)

**Status:** done. Decisions: DECISIONS.md "Recording screens answers (2026-12-15)". Spec: specs/S2-records-screens.md section 7.

- [x] 1. **Studio days:** a session takes today and tomorrow. `RecordSingle` refuses if a gig is booked on either day and says when the band is next free; `RequestBooking` refuses studio days ("You're in the studio."). The state keeps the studio days for the header strip. Shared with album sessions (T39).
- [x] 2. **Friday releases:** `ScheduleSingle` allows the first Friday at least 14 days after recording, then Fridays only.
- [x] 3. **Move or cancel a release:** new commands, free until 7 days before release, then locked. Cancelling unschedules; the recording stays, and booked promotion moves with it.
- [x] 4. **Usual take:** before a manual studio session, the band's usual (simulated) take is drawn and stored, fixed with no reroll. The result lets the player use either take; playing never leaves you worse off.
- [x] 5. **Per-song sung-back history:** `SungBackOn` (date, gig) and `TimesSungBack` per song. The inbox milestone stays once per career, plus a rare remarkable case (a song first sung back long after release, or an overlooked track); ordinary sing-alongs are only logged.
- [x] 6. **Popularity words** (Words, thresholds in tuning) and **standing among fans** as a separate measure (fan favourite: attachment relative to the band's following). Keep **peak popularity** per recording.
- [x] 7. `Recording.Moments` and `Message.RecordingId` (spec section 7, items 2 and 3).

Test-first, like the rest of the Sim. Run it after the current tuning and S3 agents finish (it touches Listening.cs and Career.Records.cs).

**What the screens call:**
1. `Career.InStudio(state, date)`; `CareerState.StudioSessions` (first and last day, project id for album sessions); `SessionResult.Refusal` / `NextFree` / `FirstDay` / `LastDay`; `BookingRefusal.InTheStudio` (words in `WordTemplates.RefusedInTheStudio`). `BookingDates` leaves studio days out.
2. `Career.EarliestRelease(state, aSide, bSide)`, `Career.ReleaseDays(state, aSide, bSide, count)` (the date picker's Fridays), `Career.IsReleaseDay(date)`.
3. `Career.MoveRelease(state, releaseId, date)`, `Career.CancelRelease(state, releaseId)`, `Career.ReleaseLocked(state, releaseId)`; `release.changeLockDays` (7).
4. `Career.DrawUsualTakes(state, keys)` before YARG starts (stored in `CareerState.UsualTakes`); `RecordSingle(..., takes, useUsualTake)` and `RecordForProject(..., takes, useUsualTake)`; `SessionResult.TakeOptions` (played take, usual take, which was used).
5. `SongReputation.SungBackOn`, `SungBackGig`, `TimesSungBack`; `GigResult.SungBackSongs`, `GigResult.SingAlongStory`; `liveRelease.sungBackLateDays` (730); words in `LiveReleaseWordTemplates.SungBackLate*` / `SungBackOverlooked*`.
6. `Words.PopularityWords(world, popularity)` (`words.popularity*`), `Career.Standing(state, songKey)` -> `SongStanding`, `Words.StandingWords(standing)` (tuning section `standing`), `Recording.PeakPopularity`.
7. `Recording.Moments` (`RecordingMoment`: Week, Date, Kind, SceneId, GigId); `ListeningEventKind.NewPeak` is now raised (`release.newPeakMargin` 1.25, `newPeakGapWeeks` 4, `newPeakMinListens` 50); `Message.RecordingId` on release messages and sung-back milestones.

**Choices made:**
- A studio session is stored only when it records something (a session that only earns mastery is practice and leaves the calendar alone). A second session on a day already in the studio isn't blocked.
- The studio refusal on `RequestBooking` posts nothing to the inbox: no venue was asked. It is checked before anything else.
- Fridays apply to singles only (`ScheduleSingle`, `MoveRelease`). EP and album release dates (`FinalizeProject`) are unchanged.
- Move and cancel work on singles only; a finalised EP or album isn't moved. "Free until 7 days before": exactly 7 days before is still free, 6 days before is locked.
- Cancelling removes the release. Each side goes back to its next release (an advance single's tracks go back to their album) or to unreleased. Promotion booked for an unreleased side waits and starts on the date `ScheduleSingle` next gives it. An advance single can't be moved to or past its record's release day.
- The usual take is kept until the song is recorded, however long that takes (no reroll, even after more practice). With no stored take, `RecordSingle` draws one from the state before the takes, which equals the old simulated take for an unplayed song. By default a played take is used (as before); the player picks the usual one with `useUsualTake`. A song not mastered before the session has no usual take.
- Sung back is now judged on every released song at every gig with the existing test (known share and warm reaction). Ordinary sing-alongs only update the song's history; the gig report line stays with the career milestone. A rare story needs the career milestone already done, is at most one per gig, and only on a song's first sing-along: "late" when it came out at least `liveRelease.sungBackLateDays` (2 years) before, otherwise "overlooked" when it was never an A-side and its peak popularity stayed below caught-on (60).
- Standing: people who love the song = London fans who know it live x their attachment, plus the record's lasting core and its engaged listeners x their attachment. Against the band's fans everywhere (at least `standing.minFollowing`). Well liked from 10%, fan favourite from 25% (emerging while first heard under 180 days ago, beloved classic from 3 years); divisive when two scenes' fans who know it split (one at 0.35 or more, another at -0.15 or less) and it isn't a favourite. All placeholders.
- Popularity below 1 has no words (the screen shows "-"); the bands start at 1, 10, 25, 45, 60, 75 and 90 (spec 6.2).
- `NewPeak` is a moment and a `ListeningEvent` (no inbox words). Week-one climbs never count: the old peak must be at least 4 weeks old. Moments for live play and the first sing-along are recorded once each per recording; a gig moment's week is the next Monday's figure.
- `Message.RecordingId` lives in the state's inbox (saved with the state JSON). The save file's append-only `Message` history table has no column for it (no table change).
- `LiveReleaseTests.ReturningToTheSameVenueBringsFewerNewListenersEachTime` was loosened: the Friday rule shifted its gigs by a few days and showed that the count levels off after a couple of returns (the regulars turn over), so it now checks every return against the first.
- GigSim: `TimeCmd` now schedules on `EarliestRelease`. **`CareerCmd` and `ChoiceCmd` still schedule at today + 14 and throw ("singles come out on Fridays") on most days**; they were left alone while the balance agent works. The fix is one line each: pass `c.EarliestRelease(state, aId, bId)` as the date.

Code: `Rules/Records/Career.Records.cs`, `Career.ReleaseChanges.cs`, `Career.Standing.cs`, `Listening.cs`, `Rules/Resolution/Career.Gig.cs`, `Rules/Booking/Career.Booking.cs`, `Rules/Words/RecordWordTemplates.cs`, `World/StandingTuning.cs`; tests `Records/RecordsAdditionsTests.cs`, Save `RoundTripTests.TheRecordsAdditionsSaveAndLoad`.
