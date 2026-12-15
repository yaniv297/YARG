---
id: S2-records-screens
title: Records screens - the Records tab, recording a single, promotion, the song page, popularity on Repertoire
status: draft 2026-12-15, for Yaniv's review (open questions in section 9)
builds on: S2-singles.md, UI_RESPONSE.md section 5, S1-rules.md section 5, tickets T16-T23
ticket: T36 (Windows)
---

# S2 Records screens

The screens that put S2 in front of the player. Everything here is built on the laptop from this page. The rules behind them are in `S2-singles.md`; the Sim already implements them (`Assets/Script/BandCareer/Sim/Rules/Records/`). Section 7 lists the few small Sim additions the screens need, to be done on the Mac first.

## 1. Building blocks and controls

Only the agreed building blocks from `UI_RESPONSE.md` section 5:

| Screen | Built from |
|---|---|
| Records tab | **List screen** (the runtime clone of YARG's History screen) + **Detail panel** on the right |
| Song picker (A-side, B-side) | The same list screen in pick mode, no tabs |
| Session plan, take review, studio result | **Report page** (code-built kit) |
| Release date, how to record, promotion, confirmations | **Dialogs** through `DialogManager` (`ShowList`, `ShowMessage`) |
| Song page (one per recording) | **Report page** with a code-built chart |
| Repertoire rows, Home tile, header strip | Additions to T19, T18 and the T16 header |

**What a History row can show** (`Menu/History/HistoryView.cs`): an icon, a primary line, a secondary line, a right-hand number (the band-score text, drawn in `<mspace>`) and a coloured pill (`ColoredPillElement`, presets White, Purple, Yellow, SoftRed, Green, HarshRed, Gray). Category rows are the section headings. Our row view replaces `HistoryView` on the clone and drives those same objects (as T16 does for Repertoire); the star view and instrument icons stay hidden.

**Controls on every career screen** (DECISIONS "Adopted from ChatGPT's UX proposal"):

| Input | Does |
|---|---|
| Strum up / down | Move (lists) or scroll by section (pages) |
| Green | Open / confirm |
| Red | Back |
| Yellow, Blue, Orange | Up to three actions per screen, labelled in the help bar |
| D-pad Left / Right | Switch tabs (tab screens only); Select cycles to the next tab |
| Start | Continue (tab screens only) |

Rules that matter here:
- **Same action, same fret.** Blue is always **Promote**, Orange is always **Preview** (YARG's `PreviewPlayer`), Yellow is the screen's own action.
- **Inside the record-a-single flow** the tabs are hidden, Left/Right and Select do nothing and **Start is disabled**: time can't move in the middle of a studio session.
- **Dialogs only take Up, Down and Green** (`Dialog.GetNavigationScheme`). `ShowDialog` adds a **Close** button to every dialog by itself, so Close is the way back out; Red does nothing in a dialog. Never rely on it.
- **One dialog at a time.** `ShowDialog` throws if one is open, and `ListDialog.AddListButton(..., closeOnClick: true)` runs the handler *before* it clears the dialog. To chain dialogs, use `closeOnClick: false`, call `DialogManager.Instance.ClearDialog()` and then show the next one.
- Help-bar labels need localization keys: `Menu.BandCareer.Records.*` in `en-US.json`. Everything else is plain English in code.
- Mouse clicks on rows and buttons work as in YARG, but nothing needs a mouse.

**Sim calls are pure.** Every command takes a state and returns a new one, so a screen can call one as a **dry run** to preview the result and simply drop it. Only a confirmed action is saved, and a confirmed action that makes several calls saves them in **one transaction**. If a Sim call throws (it shouldn't, because the screens check first), show a message dialog and save nothing.

## 2. The Records tab

One list with two sections, under the career header. The detail panel on the right describes the selected row.

### 2.1 Rows

**Top row: `+ RECORD A SINGLE`** (a Button row). Right-hand text: `Studio £400`.

**PROJECTS:** recordings that aren't out yet, in date order. Two kinds:

| Kind | Primary line | Right | Pill | Secondary line |
|---|---|---|---|---|
| Scheduled | A-side title | days to go (`in 18 days`) | `OUT FRI 2 JAN` (Yellow) | `Single, B-side Rid of Me. Big campaign booked.` |
| Recorded, no date | song title | | `NO DATE YET` (Gray) | `Recorded 1 Dec. Can come out from 15 Dec.` |

A scheduled B-side gets its own indented row under its A-side (`  Rid of Me (B-side)`), so its page and its promotion are one press away.

**DISCOGRAPHY:** every release, newest first. Never shrinks.

| Part | Shows | From |
|---|---|---|
| Primary | Title (the A-side) | `Release.Title` |
| Right | **This week's listens and a trend arrow**: `3,210 /wk ↑` | `Recording.LastListens`, `WeeklyListens` |
| Pill | **Status word**, at most one (table below) | `Airplay`, `Promotions`, `ReleasedOn` |
| Secondary | `Single, 7 Nov Y2. Popularity 63, caught on. 312 fans won.` | `Release.Date`, `Career.Popularity`, `Recording.FansWon` |

Its B-side follows as an indented row of its own: `  Dreaming (B-side)` with the same right column, pill and secondary line (`B-side of Grounded. Popularity 31, a small following. 40 fans won.`).

**Status words** (first that applies; facts only, never a judgement of the song):

| Pill | When |
|---|---|
| `ON THE RADIO` (Green) | Any station has it on air now (`Airplay.OnAir`) |
| `PROMOTED` (Purple) | A campaign in its first 4 weeks, or a video in its first 26 weeks |
| `NEW` (White) | Out less than 4 weeks |
| `QUIET` (Gray) | Fewer than 50 listens this week |
| none | otherwise |

The game never names a song's shape ("slow grower", "flop", "cult favourite"). Those are CareerSim reporting terms only (S2-singles "CareerSim").

**Trend arrow** (weekly listens, last Monday against the one before):
- `new` in the first week;
- `↑` at +10% or more, `↓` at −10% or more, `→` otherwise;
- `→` when both weeks are under 20 listens, so tiny numbers don't flicker.

Barlow may lack the arrow glyphs: check on the laptop. If it does, use a rotated chevron sprite from YARG's menu art, or the words `up`, `down`, `steady`.

An empty Discography shows one non-selectable row: `Nothing out yet.`

### 2.2 Detail panel

For a **release or B-side row**:
- album art of the song (`SongEntry.LoadAlbumData`);
- title, kind and date: `Single, out 7 Nov, Year 2`;
- a **sparkline**: the last 12 weeks of listens as small bars (the chart builder of section 4.3, at 400 × 80, no labels);
- `This week 3,210 ↑`, `Total 41,800`, `Fans won 312 (about 47 in London)`;
- `Popularity 63, caught on`;
- what's going on now, one line each: `On the indie station, week 3`, `Big campaign, week 2`, `Video since 7 Nov`, `Radio pitch open until 2 Jan`.

For a **project row**: the take (`Your own take, 97%` or `Simulated take, 95%`), the release date and days to go, booked promotion, and `Never played live` when the song hasn't had its live debut.

For the **`+ RECORD A SINGLE` row**: `Two days in the studio for an A-side and an optional B-side: £400. You have £620.` If it can't start now, the reason instead (section 3.1).

"About 47 in London" is `FansWon × release.londonShare`, rounded. The Sim rounds per scene, so it's "about".

### 2.3 Mockup

```
 THE WESTERN HOURS                  Year 2 / Mon 15 Dec            £620       START  Continue
 MON 15   TUE 16   WED 17   THU 18   FRI 19   SAT 20   SUN 21
                                                        GIG
 [ Home ]    [ Repertoire ]    [ Live ]    [ RECORDS ]    [ My Band ]
+---------------------------------------------------------+-----------------------------------+
|  + RECORD A SINGLE                         Studio £400  |  [ album art ]                    |
|  PROJECTS                                               |  GROUNDED                         |
|  Cannonball                 in 18 days  [OUT FRI 2 JAN] |  Single, out 7 Nov, Year 2        |
|    Single, B-side Rid of Me. Big campaign booked.       |                                   |
|    Rid of Me (B-side)                   [OUT FRI 2 JAN] |   .  .  #  #  #  #  #  #  #  #  # |
|  Debaser                                  [NO DATE YET] |   .  #  #  #  #  #  #  #  #  #  # |
|    Recorded 1 Dec. Can come out from 15 Dec.            |   last 12 weeks                   |
|  DISCOGRAPHY                                            |                                   |
|> Grounded                    3,210 /wk ↑ [ON THE RADIO] |  This week     3,210 ↑            |
|    Single, 7 Nov Y2. Popularity 63, caught on. 312 fans |  Total        41,800              |
|    Dreaming (B-side)            640 /wk ↓               |  Fans won        312 (about 47    |
|    B-side of Grounded. Popularity 31. 40 fans won.      |                  in London)       |
|  Marquee Moon                    85 /wk →     [QUIET]   |  Popularity 63, caught on         |
|    Single, 3 Mar Y2. Popularity 22. 12 fans won.        |  On the indie station, week 3     |
|                                                         |  Video since 7 Nov                |
+---------------------------------------------------------+-----------------------------------+
 Green Open   Yellow Record a single   Blue Promote   Orange Preview   Red Back
```

### 2.4 Frets

| Input | Does | Sim |
|---|---|---|
| Green | `+ RECORD A SINGLE`: start the flow (section 3). Release or B-side: open its **song page** (section 4). Scheduled project: its song page. Project with no date: the **release date dialog** (section 3.5) | reads only |
| Yellow | Record a single, from any row | |
| Blue | **Promote** the selected recording (section 5). On a project with no date: message `Give it a release date first.` with a `Choose a date` button | `Career.Promote` |
| Orange | Preview the selected song (start / stop) | |
| Red | Back to Home | |
| Left / Right, Select | Tabs | |
| Start | Continue | `Career.Continue` |

**Data:** `state.Recordings`, `state.Releases`, `state.Promotions`, `state.Airplay`, `state.Funds`, `career.Popularity(state, songKey)`. The list rebuilds after Continue (new Monday numbers) and after any action.

## 3. Recording a single

Eight steps. Nothing is saved or paid until step 8, except the takes' mastery when the player leaves the studio (step 4).

```
 [1 checks] -> [2 A-side] -> [3 B-side] -> [4 how to record] -> (YARG takes <-> take review)
           -> [5 studio result] -> [6 release date] -> [7 confirm] -> [8 saved, back to Records]
```

### 3.1 Step 1: checks before anything opens

| Check | If it fails (message dialog) |
|---|---|
| Funds at least `release.recordingCost` (£400) | `The studio costs £400. You have £220.` |
| No gig booked today or tomorrow (the two studio days, section 7 item 1) | `You're playing The Lexington tomorrow. The studio needs two free days.` |
| At least one song in the repertoire that isn't recorded yet | `Every song you have is already recorded. Add new material in Repertoire.` |

The money check matters for more than politeness: `RecordSingle` throws after applying the takes if funds are short, so the takes' mastery would be lost.

### 3.2 Steps 2 and 3: the song pickers

A list screen in pick mode. The header shows the band, date and funds, but no tabs.

**Sections:**
- **READY TO RECORD:** mastered songs not yet recorded.
- **LEARN IT IN THE STUDIO:** songs not yet mastered. Takes earn mastery like rehearsal plays; the recording is made once the song is mastered (S2-singles "Recording").
- Songs already recorded don't appear.

**Rows:**
- Primary: title. Right: popularity (`-` if nobody knows it).
- Pill: `NEVER PLAYED LIVE` (Yellow) when the song has no live debut (`RepertoireEntry.Debuted` false). These are the previously unheard singles: a gamble on the band's own judgement.
- Secondary: mastery (`Mastered` or `Mastery 70 / 100`), then the live words from `Words.SongDescription` (`A favourite among your longtime fans`), or `Never played live` again in words.

**B-side picker:** the same list without the chosen A-side, with a first row `No B-side`.

**Detail panel:** album art, length, mastery, best manual percent, times played live, and a reminder for unheard songs: `Nobody has heard this one yet.`

```
 RECORD A SINGLE: PICK THE A-SIDE                        Year 2 / Mon 15 Dec     £620
+---------------------------------------------------------+-----------------------------------+
|  READY TO RECORD                                        |  [ album art ]                    |
|> Cannonball                    38 [NEVER PLAYED LIVE]   |  CANNONBALL                       |
|    Mastered. Never played live.                         |  3:36                             |
|  Debaser                       29                       |  Mastered. Best take 98%.         |
|    Mastered. A favourite among your longtime fans.      |  Never played live.               |
|  Random Rules                  24                       |  Nobody has heard this one yet.   |
|    Mastered. Frequently played but rarely requested.    |                                   |
|  LEARN IT IN THE STUDIO                                 |                                   |
|  Rid of Me                      -                       |                                   |
|    Mastery 70 / 100. Not yet performed.                 |                                   |
+---------------------------------------------------------+-----------------------------------+
 Green Pick   Orange Preview   Red Back
```

| Input | Does |
|---|---|
| Green | Pick, go to the next step |
| Orange | Preview |
| Red | Back one step (from the A-side picker: leave the flow) |

### 3.3 Step 4: how to record each song, and the takes

**How to record.** One list dialog per chosen song, A-side first: `HOW TO RECORD CANNONBALL`.
- `Play takes yourself`
- `Use the band's usual take (simulated, never above your best: 98%)`: only for a mastered song.
- (YARG's own `Close` button goes back.)

A song that isn't mastered skips the dialog: it has to be played.

**Session plan** (report page), shown before YARG starts:

```
 STUDIO SESSION                                                       Today and tomorrow
 ---------------------------------------------------------------------------------------
 A-side   Cannonball     you play it
 B-side   Rid of Me      you play it (mastery 70 / 100: it's recorded once it's mastered)

 Cost     £400 for the session, paid when you confirm at the end. You have £620.
 Your best take of each song is the one that's used. Slowed-down plays don't count.
 ---------------------------------------------------------------------------------------
 Green Into the studio   Red Back
```

If both songs are simulated, the plan's Green goes straight to step 5.

**Takes.** Green starts a YARG setlist of the songs to play, in session order, exactly like a rehearsal (T19): band setup once, then the songs, then back to the career. The attempt monitor records each take as an attempt tagged with the studio session. The menu returns to the **take review** (our studio screen is in MenuManager's return list, like the gig report).

The pending session lives in `CareerSession` memory: the songs, how each is recorded and every take so far. Takes are `RawSlotResult`s, the same shape a rehearsal uses.

**Take review** (report page). It shows the best usable take per played song, and the mastery each unmastered song would have after these takes. Mastery comes from a dry run of `career.RecordRehearsal(state, allTakes)`, nothing saved.

```
 TAKES                                                                    Take 2 of the day
 ---------------------------------------------------------------------------------------
 Cannonball     best take 97%   (takes: 93%, 97%)
 Rid of Me      best take 91%   Mastery 100 / 100: mastered, it can be recorded
 ---------------------------------------------------------------------------------------
 Green Record with these takes   Yellow Play another take   Red Leave the studio
```

| Input | Does | Sim |
|---|---|---|
| Green | Enabled when the dry run shows every song mastered. Go to step 5 | dry run `RecordSingle` (5) |
| Yellow | Another round in YARG. With two played songs, a list dialog asks which: `Both`, `Cannonball`, `Rid of Me`. New takes are added; the best one counts | none until return |
| Red | Confirm dialog: `Leave the studio? Your takes count as practice. Nothing is recorded or paid.` `Leave` / Close | `career.RecordRehearsal(state, allTakes)`, saved |

How takes are judged (all from the Sim):
- A take must be **performed** to be used: full song, 100% speed (`PerformanceRules.Classify`).
- A rough take (fail, then no-fail) counts at its percent.
- Slowed-down, skipped or quit takes are listed as `didn't count` and give no mastery, as in rehearsal.
- `RecordSingle` picks the best performed take: an FC first, then the highest percent. A worse later take never hurts.

**Quit or crash during takes:** the next time the career opens, the session's recorded takes are applied as a rehearsal (`RecordRehearsal`), nothing is recorded or paid, and a toast says `The studio session ended early. Your takes counted as practice.` That's the same rule as a quit gig.

### 3.4 Step 5: the studio result

A dry run of `career.RecordSingle(state, aSide, bSide, takes)`. It returns the would-be recordings (`TakePercent`, `TakeFullCombo`, `TakeSimulated`), and its state is dropped. The simulated take is seeded by date (`Reception.Simulate`), so the real call in step 8 gives the same take.

```
 IN THE CAN                                                              Mon 15 - Tue 16 Dec
 ---------------------------------------------------------------------------------------
 [ art ]  CANNONBALL (A-side)
          Your own take, 97%. A clean, confident take.
          Never played live: nobody has heard it yet.

 [ art ]  RID OF ME (B-side)
          Your own take, 91%. A solid take.
 ---------------------------------------------------------------------------------------
 Green Choose a release date   Yellow Decide the date later   Red Back to the takes
```

**Take words** (the Sim's take tiers, `Career.TakeQuality`):
- FC: `A flawless take`
- 95% or more: `A clean, confident take`
- 90% or more: `A solid take`
- 80% or more: `A take with a few rough edges`
- below: `A rough take`

Simulated takes read `Simulated take, 95%. The band's usual standard.` Nothing on this page hints at how the record will do: recorded resonance and appeal stay hidden.

| Input | Does |
|---|---|
| Green | Step 6 (release date dialog), then step 7 |
| Yellow | Step 7 without a date: the recording goes to Projects as `NO DATE YET` |
| Red | Back to the take review (or to the session plan if nothing was played) |

### 3.5 Step 6: the release date

A list dialog, `RELEASE DATE FOR CANNONBALL`. It offers the **earliest allowed day**, then **every Friday** after it for 12 weeks.

- Earliest allowed day: the recording day + `release.minDaysToRelease` (14), and never before today.
- Each entry is a date plus at most one fact, so the player can plan around gigs and earlier singles:
  - `Fri 2 Jan`
  - `Fri 9 Jan   gig that week: The Lexington`
  - `Fri 16 Jan  3 weeks after Grounded`
- "Weeks after" is shown when another release is less than 8 weeks earlier. Releases close together split the fans' attention (S2-singles "Following"), and this states the fact without a warning.

Picking a date goes to step 7; `Close` goes back to step 5.

From a **project with no date** (Green on its row) the same dialog opens. If another unreleased recording exists, a list dialog asks for the B-side first: `No B-side`, `Debaser (recorded 1 Dec)`.

### 3.6 Step 7: confirmation

A message dialog with one added button. `Close` is the way back.

```
+--------------------------------------------------------------+
|  RECORD CANNONBALL                                           |
|                                                              |
|  A-side   Cannonball (your take, 97%)                        |
|  B-side   Rid of Me (your take, 91%)                         |
|  Studio   today and tomorrow                                 |
|  Out      Fri 2 Jan, Year 3                                  |
|  Cost     £400. You have £620, £220 after.                   |
|                                                              |
|          [ Record for £400 ]          [ Close ]              |
+--------------------------------------------------------------+
```

Without a date the `Out` line reads `No date yet. Choose one from Records.` Scheduling a project that's already recorded shows the same dialog without the studio and cost lines, and the button reads `Release on Fri 2 Jan`.

### 3.7 Step 8: saving

| Confirmed | Sim calls, one transaction |
|---|---|
| Record and release | `RecordSingle(state, aKey, bKey, takes)` then `ScheduleSingle(next, aRec.Id, bRec?.Id, date)` |
| Record, no date | `RecordSingle(state, aKey, bKey, takes)` |
| Schedule a project | `ScheduleSingle(state, aId, bId, date)` |

Back on Records, the new project row is selected. Toast: `Cannonball is recorded. Out Fri 2 Jan.`

The header strip shows `STUDIO` on today and tomorrow and `OUT` on the release day. The first Monday on or after the release day brings the **release-week report** into the inbox (`ReleaseWords`, event `Released`).

## 4. The song page

One permanent page per **recording**, for A-sides and B-sides alike. It opens from:
- Records rows;
- the Repertoire detail of a recorded song (section 6);
- release messages in the Inbox, through `Message.RecordingId` (section 7 item 3).

It's a report page under the career header: a fixed top card and chart, then sections the player scrolls through with strum.

### 4.1 Layout

```
 THE WESTERN HOURS                  Year 2 / Mon 15 Dec            £620       START  Continue
+-------------------------------------------------------------------------------------------+
| [ album ]  GROUNDED                                            Single, out Fri 7 Nov Y2   |
| [  art  ]  B-side: Dreaming                                    Your own take, 97%         |
|                                                                                           |
|  This week  3,210 ↑     Total  41,800     Fans won  312 (about 47 in London)              |
|  Popularity  47, caught on            Listening this week: indie 2,100  punk 800  pop 310 |
+-------------------------------------------------------------------------------------------+
| WEEKLY LISTENS                                             whole life (Yellow: last 26)   |
| 12,400 -                  (2)                                                             |
|                           ##                                                              |
|          (1)              ####                                                            |
|  6,200 - - - - - - - - -##-####- - - - - - - - - - - - - - - - - - - - - - - - - - - -    |
|                      ### ######                                                           |
|                 ######## ########                                       (3)               |
|           ##############################                               ###                |
|     0 -  ######################################################################.......    |
|  radio          =========                                                                 |
|  promo   oooooooo         o  o  o  o  o  o  o  o                                          |
|  live       |        |          |     |           |        |         |    |               |
|         Week 1 (7 Nov)        Week 13                    Week 26                  Now     |
+-------------------------------------------------------------------------------------------+
| MOMENTS                                                                                   |
|  (1) Week 3   Picked up by a DJ in the punk scene                                         |
|      Week 4   Added by the indie station (pitched)                                        |
|  (2) Week 6   Peak: 12,400 listens                                                        |
|      Week 10  Dropped by the indie station after 6 weeks                                  |
|  (3) Week 31  First gig where the crowd sang it back: The Lexington                       |
| RADIO                                                                                     |
|  Indie station   added 28 Nov (pitched), 6 weeks, dropped 9 Jan                           |
|  Rock station    never played it                                                          |
|  Pitch           sent 7 Nov, closed 2 Jan                                                 |
| PROMOTION                                                                                 |
|  Big campaign    from 7 Nov, about 4 weeks             £600                               |
|  Music video     since 7 Nov, still finding viewers    £500                               |
|  Radio pitch     7 Nov                                  £100                              |
| LIVE                                                                                      |
|  Played live 14 times: 9 for real, 5 simulated. First: The Windmill, 3 Mar Y2.            |
|  Best night: huge response. Biggest crowd that heard it: 280.                             |
|  Sung back: The Lexington, 12 Jun Y3.                                                     |
|  Last five: 12 Jun The Lexington (played) . 30 May The Windmill (simulated) . ...         |
|  What fans say: A favourite among your longtime fans.                                     |
| FROM THE INBOX                                                                            |
|  Mon 10 Nov   RELEASE WEEK   (the release-week report, title and body)                    |
|  Mon 24 Nov   (spark message, title and body)                                             |
|  Mon 1 Dec    (radio add message, title and body)                                         |
+-------------------------------------------------------------------------------------------+
 Blue Promote   Yellow Last 26 weeks   Orange Preview   Green Other side   Red Back
```

### 4.2 What each part shows, and where it comes from

| Part | Shows | From |
|---|---|---|
| Top card | Title, art, kind and date (`Single`, or `B-side of Grounded`), the other side, the take | `Release`, `Recording.TakePercent/TakeFullCombo/TakeSimulated` |
| Numbers | This week + arrow, total listens, fans won (and about how many in London) | `LastListens`, `WeeklyListens`, `TotalListens`, `FansWon` |
| Popularity | Number and words (section 6.2) | `career.Popularity(state, songKey)` |
| Listening this week | The top three scenes by this week's listens, scene names in lower case | `Recording.Scenes[*].LastListens` |
| Chart | Section 4.3 | `WeeklyListens`, moments, `Airplay`, `Promotions`, `state.Gigs` |
| Moments | Numbered markers on the chart: sparks, the peak, the first sung-back gig, the first live play after release. Unnumbered lines for radio adds and drops | `Recording.Moments` (section 7 item 2), `PeakWeek`, `Airplay` |
| Radio | Per station that ever played it: added (pitched or not), weeks, dropped or `on air now, week 3`. Then the pitch window | `state.Airplay` where `RecordingId` matches; `Promotions` of kind `RadioPitch` |
| Promotion | Every promotion with its start, how far along it is, and its price | `state.Promotions` where `RecordingId` matches |
| Live | Times played (real and simulated), first and last gig, best night in words, biggest crowd, sung back, the last five gigs, the live words | `RepertoireEntry`, `SongReputation`, `state.Gigs` (SongKeys, Outcomes), `Words.ReactionBandOf(BestReaction)`, `Words.SongDescription` |
| From the inbox | The release-week report first, then every release message for this recording, newest first, title and body in full | `state.Inbox` where `RecordingId` matches (section 7 item 3) |

**Not out yet:** the numbers read `Out Fri 2 Jan`, the chart area says `Weekly listens start on the first Monday after it comes out.`, and Radio and Moments are hidden. Promotion and Live still show.

**Never played live:** the Live section reads `Never played live yet.`

### 4.3 Drawing the chart

Built in code from uGUI `Image`s inside one `RectTransform`. There's no chart library and nothing runs per frame; it rebuilds on open and when Yellow toggles the range.

**Area.** About 1,600 × 300 px on the 1920 × 1080 canvas, plus three 8 px strips underneath.

**Weeks.** `WeeklyListens[i]` is the Monday tick `i`. Week 1 is the first Monday on or after `ReleasedOn` (the Sim counts a recording on the first Monday it's out). The date of week `i` is that Monday plus 7 × i days. Events map to a week by `(eventDate - firstMonday) / 7 + 1`.

**Bars.**
- One bar per week, in at least 26 slots, so a three-week-old single shows three bars at the left, not three wide blocks.
- Past 104 weeks, bars become buckets of `ceil(n / 104)` weeks (their average). The axis says `each bar = 4 weeks`.
- Height = listens / the highest bar shown × the area height. Any week above zero gets at least 2 px, so a long quiet tail stays visible: 800 a week for years is a success too.
- Linear scale.

**Labels** (TMP, Barlow):
- the highest value at the top, `0` at the bottom, a faint line at half;
- `Week 1 (date)` at the left, a tick every 13 weeks, `Now` under the last bar.

**Colours** (YARG's palette, UI_PROPOSAL section 5):
- bars in the setlist pink `#FFD4DA` (the band's own stuff);
- this week's bar in cyan `#2ED9FF`;
- the peak bar at full opacity, the others at 80%.

**Strips under the bars:**
- **radio:** blue `#3784F9` on weeks any station had it on air;
- **promotion:** orange `#FF8413` on campaign weeks (4), and on video weeks fading out over 26 weeks;
- **live:** a green `#17E289` tick on weeks it was played at a gig.

**Markers.** Numbered yellow `#FFBB0D` circles above the bars, matching the Moments list.

**Last 26 weeks** (Yellow): the same drawing, 26 slots, the last 26 weeks.

The Records sparkline is the same builder: 12 slots, 400 × 80, no labels, strips or markers.

### 4.4 Frets

| Input | Does | Sim |
|---|---|---|
| Strum | Scroll by section | |
| Blue | Promote (section 5) | `Career.Promote` |
| Yellow | Chart: whole life ↔ last 26 weeks | |
| Orange | Preview the song | |
| Green | `Other side`: open the B-side's page from the A-side, and the reverse (hidden when there's no other side) | |
| Red | Back | |

The designer overlay (T24's dev key) works here as on other pages and shows whatever weekly breakdown the Sim records.

## 5. Promotion

From the Records list or a song page, Blue on any recording that has a release date: scheduled, just out, a B-side or a years-old single.

### 5.1 The choice

A list dialog, `PROMOTE GROUNDED`. Prices come from `Career.PromotionCost(tuning.Release, kind)`, never hard-coded.

```
+--------------------------------------------------+
|  PROMOTE GROUNDED                  You have £620 |
|                                                  |
|   Small campaign                         £150    |
|   Big campaign                           £600    |
|   Music video                            £500    |
|   Pitch to radio                         £100    |
|                                                  |
|   [ Close ]                                      |
+--------------------------------------------------+
```

When an entry can't be bought, its text says why, and pressing it explains in a message dialog without charging:
- `Big campaign  £600  (you have £420)`
- `Pitch to radio  with the stations until 27 Feb`: a pitch is open for `release.radioPitchWeeks` (8) weeks.
- `Pitch to radio  every station has played it`: in S2 a station never comes back to a song.

The Sim would take the money for a second pitch while one is open; the screen doesn't offer it.

### 5.2 The confirmation

A message dialog per kind with one `Pay £x` button (plus `Close`). It shows the price, the funds before and after, the effect in plain words, and the start: `Starts today`, or `Starts on release day, Fri 2 Jan` (the Sim starts promotion on the release day when that's later).

Every confirmation ends with the same line: **`Promotion brings people to a song. Whether they like it is up to the song.`**

| Kind | Price | Plain words |
|---|---|---|
| Small campaign | £150 | A short push online. Some of your fans and some new people hear it over the next few weeks. |
| Big campaign | £600 | A proper push for about a month. It reaches your fans, lots of people who'd probably like this song, and some who've never heard of you. |
| Music video | £500 | Fewer people at first than a big campaign, but it keeps finding viewers for months. |
| Pitch to radio | £100 | Sends the song to every scene's station. Each station decides for itself, and some will pass. Stations listen for 8 weeks. They sometimes play songs nobody pitched, too. |

Several promotions can run on one recording, and campaigns can be repeated. The page's Promotion section lists them all.

### 5.3 Sim

`career.Promote(state, recordingId, kind)`, saved. Back where it came from, with a toast: `Big campaign for Grounded starts today.`

## 6. Popularity on Repertoire, and the rest of the career

### 6.1 Repertoire rows (T19)

Every row gets **popularity**:
- in the right-hand number (`<mspace>`), and in words on the secondary line;
- from `career.Popularity(state, songKey)`, which counts released songs and live-only songs alike (live care: fans who know it × how much they like it);
- `-` for a song nobody knows yet (0 and never played).

The pill shows the record status: `SINGLE`, `B-SIDE`, `OUT 2 JAN` (scheduled) or `RECORDED` (no date). No pill for songs never recorded.

```
|  MASTERED                                                         |
|> Grounded                                  47   [SINGLE]          |
|    Mastered. Caught on. 3,210 listens this week ↑                 |
|  Cannonball                                38   [OUT 2 JAN]       |
|    Mastered. A small following. Never played live.                |
|  Debaser                                   29   [RECORDED]        |
|    Mastered. A small following. A favourite among your fans.      |
|  LEARNING                                                         |
|  Rid of Me                                  -                     |
|    Mastery 70 / 100. Not yet performed.                           |
```

Sections stay Mastered, Learning and New, in T19's order. Popularity isn't a sort key: the list doesn't turn into a league table.

**Detail panel** additions for a recorded song:
- `Popularity 63, caught on`;
- `Single, out 7 Nov Y2. 3,210 listens this week ↑`, or `Out Fri 2 Jan`.

T19's scheme gets one action, `Record page`, on its first free contextual fret (Blue if free), shown only for recorded songs. It opens the song page.

### 6.2 Words for popularity

The spec shows popularity as a number and in words; the Sim has the number only, so the words are a Sim addition (section 7 item 4). Popularity is 20 × log10(1 + people who care), so each band is roughly ten times more people. These are placeholders, like every threshold:

| Popularity | Words | About this many people care |
|---|---|---|
| 0 | (shown as `-`) | nobody yet |
| 1 to 9 | barely known | a handful |
| 10 to 24 | a few people care | up to 15 |
| 25 to 44 | a small following | up to 180 |
| 45 to 59 | getting around | up to 1,000 |
| 60 to 74 | caught on | up to 5,500 (`liveRelease.caughtOnPopularity` is 60, about 1,000 people) |
| 75 to 89 | popular | up to 30,000 |
| 90 and up | huge | more |

Popularity is current interest: it falls as people move on, so a forgotten single drops back down the list.

**Three kinds of song recognition (ChatGPT/Yaniv, 12-15), kept separate:**
- **Fan favourite:** strong attachment relative to the band's own following, whatever the size. 300 devoted listeners can make a song an underground favourite for a small punk or metal band. This needs a small Sim function: the engaged listeners' attachment against the band's fan count, with a placeholder threshold.
- **Caught on:** popularity 60, about 1,000 people engaged right now.
- **Breakthrough:** a big expansion beyond the band's established audience (the CareerSim "breakthrough" shape: a peak well above the band's usual one).

### 6.3 Home, header and Inbox

- **Home's Records tile** (T18):
  - the biggest song this week: `Grounded: 3,210 listens this week ↑`;
  - the next release: `Next: Cannonball, out Fri 2 Jan`;
  - with nothing yet: `No records yet. Studio £400.`
- **Header strip** (T16): `STUDIO` on studio days, `OUT` on release days. Neither stops Continue (only gigs do, S1-rules 4.1).
- **Inbox** (T23): release messages open the song page with Green, through `Message.RecordingId`.

## 7. Sim additions the screens need (Mac, before or with T36)

Small and test-first, like the rest of the Sim.

1. **Studio days.** `release.studioDays` (2) exists but `RecordSingle` doesn't use it, and nothing blocks the calendar. Proposal (open question 1):
   - the session takes **today and tomorrow**;
   - `RecordSingle` refuses if a gig is booked on either day;
   - `RequestBooking` refuses those days (`You're in the studio.`);
   - the state keeps the studio days so the header strip can show them;
   - the date doesn't jump, and Continue carries on as usual.
2. **`Recording.Moments`**: a list of `{ Week, Kind, SceneId }` appended in `Listening.Week` (spark, radio add, radio drop, new peak) and at gigs (first live play after release, sung back). It drives the numbered chart markers without parsing message text. `ListeningEventKind.NewPeak` exists but is never raised yet; raise it when a peak is beaten by a clear margin, as a moment only. No inbox message, so a growing song doesn't spam the inbox.
3. **`Message.RecordingId`** (nullable), set by `Career.Continue` when it posts release messages. That gives the song page its inbox section and lets the Inbox open the song page.
4. **Popularity words**: `Words.PopularityWords(double)` with the thresholds of 6.2 in the `words` tuning section, so the Words banned-phrase tests cover them.
5. **Sung back per song**: `SongReputation.SungBackOn` (date and gig id of the first time) and `TimesSungBack`. These are counted at every gig with the same test `ReleasedSongMilestones` already runs; only the inbox milestone stays once per career. Today only `CareerState.FirstSungBackDone` exists, so the Live section couldn't say which song or how often.

Nothing else is missing. The weekly numbers, totals, fans won, peak, popularity, airplay history, promotions, takes, prices and the release date rule are already in the state and tuning.

## 8. What's out

- **Charts and chart positions.** Weekly listens and words only (UI_RESPONSE section 2).
- **Money beyond the fixed prices:** income from listens, royalties, budgets, financing, a finances breakdown per release. The song page shows what was spent, nothing earned.
- **EPs, albums, compilations,** tracklists, sequencing, "release a single from this album" (S3).
- **Artwork editing and titles.** The art is the song's album art and the release title is the A-side.
- **Studio choice, producers, re-recording,** labels, critics and reviews.
- **Moving or cancelling a scheduled release.** The Sim has no command for it (open question 3).
- **Per-city listeners and touring.** "Listening this week" names scenes, not places.
- **Labels for a song's shape** ("slow grower", "flop"). CareerSim only.
- **Popularity history.** The page shows today's popularity; the trend arrow follows listens.
- A calendar grid with studio and release days: the header strip and Projects are the calendar for now.

## 9. Open questions for Yaniv

1. **Studio days.** Record today and tomorrow, as proposed in section 7 item 1? Or book the studio ahead on a chosen date, like a gig? The first is simpler and keeps "recording is never a chore".
2. **Release days.** The earliest allowed day, then Fridays (real singles come out on Fridays)? Or any day?
3. **Moving a release.** Can a scheduled release be moved or cancelled before it comes out? Today it can't (no Sim command).
4. **Popularity words.** Are the seven words in 6.2 right? "caught on" at 40 matches the Sim's own "caught on" line for first live plays.
5. **Simulated vs played.** If the player plays a mastered song in the studio, their own best take is used even when the simulated one might be higher (the Sim prefers real takes). Fine, or should the studio result offer `Use the band's usual take instead`?

## 10. Done when (T36)

- [ ] Records lists Projects and Discography with the rows of section 2.1; the detail panel follows the selection.
- [ ] A single can be recorded and released with a guitar only: pickers, takes in YARG, take review, studio result, release date, confirmation. Nothing is paid before the confirmation.
- [ ] An unmastered song can be learned in the studio. Leaving the studio keeps the takes' mastery and costs nothing; a crash mid-session does the same.
- [ ] Promotion works from Records and the song page, for B-sides and old releases; prices come from tuning.
- [ ] The song page draws a whole-life chart from `WeeklyListens` with radio, promotion and live strips and numbered moments, and lists radio, promotion, live history and the song's inbox messages.
- [ ] Repertoire rows show popularity in numbers and words.
- [ ] Start never moves time during the record-a-single flow; Left/Right and Select switch tabs everywhere else.
