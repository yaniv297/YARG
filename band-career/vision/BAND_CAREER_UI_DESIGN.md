# Band Career — UI & Gameplay Flow

**Target:** Native career mode inside a personal YARG fork  
**Status:** Revised UX proposal, December 2026  
**Audience:** Claude, implementing and reviewing the design against YARG's actual architecture

This document supplements `BAND_CAREER_TECH_REVIEW.md` and the earlier game design brief. Where they conflict, the revised player-facing direction below takes precedence. It is not a request to implement every screen immediately. First challenge the scope, identify reusable YARG components, and propose a small playable version.

## 1. Design direction

Think **FIFA Career Mode for the interface, Football Manager for the simulation underneath, and Rock Band/YARG for the actual performance**.

The player is creating the career of a fictional band using songs from their own library as the band's original material. The experience should feel like being a musician making artistic decisions, not managing an email account or optimizing a spreadsheet.

### Principles

- One native game, with automatic transfer of gameplay results. No companion app, manual score entry or switching between programs.
- The player actively decides where to perform, what to play, when to record and how to develop the band. Incoming opportunities are supplementary, not the main progression mechanism.
- Musical attributes, save-specific potential and numerical song reputation remain hidden. Show actual scores and factual statistics, but express audience perception in ordinary language.
- Every song must receive a real manual live performance before it can be simulated in a gig. Mastery reduces repetition; it does not replace playing the game entirely.
- There is no mandatory rehearsal grind and no retirement/restore-song mechanic.
- All established musical niches are viable. Mainstream popularity is not the universal measure of success.
- This is initially a personal project, with a manually/AI-tagged library of roughly 6,000 songs eventually, and a much smaller pilot. Public distribution and universal metadata coverage are outside the initial scope.

### Visual direction

A polished controller-friendly 16:9 game menu, not a dense management dashboard. Use YARG's visual language where practical, with a music-oriented identity: album artwork, venue photography or illustrations, prominent typography, compact cards, restrained accent colors and a persistent calendar. Avoid decorative rock clichés and excessive colored ratings, charts and tables.

Keyboard/mouse can support power-user operations, but the main career loop should work with a guitar controller. Reuse YARG navigation, song selection, audio previews, difficulty selection, gameplay and scoring whenever possible. The proposed code-built uGUI approach is acceptable for a prototype; visual polish remains a goal.

## 2. Top-level navigation

There are four main destinations plus Home. Finance and calendar are contextual utilities, not additional permanent navigation categories. Rehearsal is an action within Repertoire rather than its own major mode.

```mermaid
flowchart TD
    A[YARG Game Modes] --> B[Band Career / Save Selection]
    B -->|New| C[Band Creation]
    B -->|Continue| H[Career Home]
    C --> H
    H <--> R[Repertoire]
    H <--> L[Live]
    H <--> D[Records]
    H <--> M[My Band]
    H <--> K[Calendar]
    H <--> F[Finances]
    R --> P[Song Detail]
    R --> Q[Add Material / Optional Rehearsal]
    L --> V[Venue Directory / Offers]
    L --> T[Tour Planning - later]
    D --> N[Recording Projects]
    D --> O[Discography]
    M --> U[Audience and Identity]
    M --> X[Career History]
```

All four major destinations should remain directly reachable from management screens, subject to YARG controller navigation constraints. The arrows through Home indicate the hierarchy, not a requirement to return Home between every action. Calendar and funds are accessible from the persistent header.

## 3. Persistent shell and Home

### Shared header

```text
 THE WESTERN HOURS              Year 2 / June 14         $4,850    [ CONTINUE > ]

 MON 12    TUE 13    WED 14    THU 15    FRI 16    SAT 17    SUN 18
                        TODAY                          GIG       SINGLE

 [ Home ]       [ Repertoire ]       [ Live ]       [ Records ]       [ My Band ]
```

- Band name and identity; current simulated date; available funds; Continue button.
- A compact timeline showing the current day and upcoming commitments. Selecting it opens the full calendar.
- Navigation should be consistent across all career management screens, but disappear during normal gameplay and modal flows where appropriate.
- Funds link to the finances screen. Avoid putting every metric in the header.

### Home screen

```text
 +--------------------------------------------------------------+
 | NEXT UP: THE ELECTRIC ROOM                 Saturday, June 17 |
 | 150-capacity alternative club | 30-minute set                |
 | [ Prepare setlist ]                         [ View details ] |
 +--------------------------------------------------------------+
 | REPERTOIRE                  | LIVE                           |
 | 18 songs / 12 mastered     | Book a show / Upcoming gigs    |
 +----------------------------+---------------------------------+
 | RECORDS                    | MY BAND                        |
 | Debut album in development | Following, identity, history   |
 +----------------------------+---------------------------------+
 | LATEST NEWS                                                  |
 | Grounded is gaining independent radio play.                  |
 | Dreaming got an unusually strong reaction last night.         |
 +--------------------------------------------------------------+
```

Home answers: What am I doing next? How is the band doing? What can I do now? It should prioritize the next meaningful action, recent developments and active projects.

**No dedicated inbox as a core mechanic.** Important offers or decisions can appear as compact news cards or contextual prompts; routine developments belong in the appropriate screen. A small recent-news feed is enough. The player should not have to clear notifications to progress.

## 4. Entry, creation and saving

| Screen | Contents | Main action / destination |
|---|---|---|
| Career selection | Existing saves, dates, band names, new career | Continue or create |
| Create band | Name, optional visual style/logo; gameplay settings | Choose starting repertoire |
| Starting repertoire | Existing YARG song library with search/preview; select roughly 4–6 songs | Begin career |
| Career Home | Initial funds, first booking opportunities, no releases | Start playing |

Do not require a genre selection. The starting songs and later decisions establish musical identity. Initial difficulty and co-op rules need confirmation before implementation. Use automatic career saves at transaction boundaries, with clear feedback if a save cannot be written.

## 5. Calendar and time progression

Time is simulated, never tied to real-world days. The player controls advancement.

```mermaid
flowchart TD
    A[Make decisions / schedule activities] --> B[Continue]
    B --> C[Advance simulation toward next meaningful event]
    C --> D{Event type}
    D -->|Routine news, sales, trends| E[Apply updates]
    E --> C
    D -->|Decision or scheduled gig| F[Pause at event]
    F --> G[Resolve decision or perform]
    G --> H[Return to career]
    D -->|No scheduled meaningful event| I[Advance a bounded interval]
    I --> H
```

The main Continue button should behave broadly like FIFA Career Mode: advance through uneventful time, stop at meaningful commitments or decisions. A full calendar can offer targeted advancement to a date, subject to stopping for required events. Do not jump past a booked gig or silently ignore a consequential decision.

Calendar contains booked gigs, scheduled recording projects, release dates and other active commitments. It is not a daily chore planner. Rehearsals can initially be immediate actions that consume a small amount of simulated time; a full scheduling system is unnecessary.

Open design questions: exact time costs, booking lead times, how far Continue advances with an empty calendar, cancellation behavior. Prototype with simple deterministic rules.

## 6. Repertoire and song development

### Repertoire screen

All songs adopted by the band remain in its permanent catalogue. There is no retired-song status, archive filter that hides material, or cost to restore old songs. A song may simply go unplayed for years.

| Song | Readiness | Release | Audience perception | Last live play |
|---|---|---|---|---|
| Grounded | Mastered | Single | Signature song | 3 days ago |
| Cannonball | Mastered | Album | Crowd favorite | 1 week ago |
| Dreaming | Learning | Unreleased | Promising live response | Last night |
| Marquee Moon | New | Unreleased | Unknown | Never |

Display artist/title from the real library for usability; within the fictional career, these are treated as the band's own songs. Search and filter by mastery, release status, instrument difficulty, genre and recent performance. Avoid making hidden musical ratings sortable or visible.

Actions: select a song for details; rehearse; add new material; select material when building a gig or recording project. Keep the underlying repertoire model simple.

### Adding new material

The player preferred introducing new songs through rehearsal, but questioned the purpose of mandatory rehearsals. The proposed compromise is:

- Repertoire has a contextual **Rehearse / Develop new material** action, using YARG's library picker to add songs to the band and optionally play them.
- Also allow the setlist builder to introduce new material directly from the library (with a clear new-material indicator and automatic adoption upon confirmation). This avoids forcing an uninteresting rehearsal before a live debut.
- New songs have no audience history and must be played manually on their first actual live outing.
- Do not expose a mysterious separate songwriting minigame or require arbitrary unlocks based on song difficulty.

Whether to limit how much new material can be adopted at once remains open. For the pilot, use a small starting repertoire and avoid a complicated songwriting-capacity economy.

### Song detail (not scouting)

```text
 GROUNDED                                  Mastered | Released single
 Pavement / Alternative rock / 3:53        [ Preview ] [ Rehearse ]

 Audience perception: Signature song
 Core following: Beloved     Current momentum: Growing
 Wider recognition: Limited

 Live performances: 32       Best manual performance: 99%
 Last played: June 11        First live performance: Year 1, April

 Recent audience observations
 - June 11: Huge response to the instrumental climax.
 - May 28: Strong reception from a less familiar festival audience.

 Appears on: Nothing to Declare / Grounded (single)
```

This is a permanent song profile, not a stream of scouting reports. Its audience descriptions summarize observed reactions and evolving reputation. New songs should display uncertainty (e.g., Not yet performed, Too early to tell), not their hidden potential.

Maintain internal recognition, current popularity/momentum and audience attachment, with evidence from gigs and releases. Numerical musical attributes, hidden save-specific potential and reputation values are developer-only. Actual counts, score percentages, FC status, chart positions and sales can be displayed.

## 7. Optional rehearsal flow

```mermaid
flowchart LR
    A[Repertoire / Rehearse] --> B[Choose existing or new songs]
    B --> C[Optional YARG play session]
    C --> D[Accuracy and mastery results]
    D --> E[Repertoire / Home]
```

Rehearsal is useful if a player wants to prepare challenging material in a low-stakes setting. It should not be mandatory and should not create audience popularity or public reputation.

Proposed rule: rehearsal can contribute toward mastery, but a song cannot be simulated at a gig until it has been manually performed live at least once. The live debut rule applies even to a song FC'd in rehearsal. No mastery decay.

The rehearsal result can be a lightweight summary rather than a dedicated elaborate screen. If testing shows rehearsal contributes little beyond existing Quickplay, reduce it further. Quickplay itself should remain separate from career progression.

## 8. Live: player-initiated bookings

Live is a central destination, not a list of incoming offers.

```mermaid
flowchart TD
    A[Live] --> B[Venue Directory]
    A --> C[Incoming Invitations]
    A --> D[Upcoming Shows]
    A --> E[Plan Tour - later]
    B --> F[Venue Detail / Request Booking]
    F --> G{Booking result}
    G -->|Accepted or alternative slot| H[Confirm Date and Terms]
    G -->|Rejected| B
    C --> H
    H --> D
    D --> I[Gig Detail]
    I --> J[Setlist Builder]
    J --> K[Normal YARG Setup and Gameplay]
    K --> L[Gig Report]
    L --> A
```

### Venue directory

The player approaches clubs and venues. Show their capacity, broad musical audience, set length, payment/cost expectations, availability and a qualitative indication of booking prospects.

| Venue | Audience | Capacity | Booking outlook |
|---|---|---:|---|
| The Basement | Punk / alternative | 80 | Likely |
| The Electric Room | Indie / alternative | 150 | Likely |
| Grand Theater | Singer-songwriter / alternative | 800 | Ambitious |
| Metro Arena | Broad touring acts | 8,500 | Not yet realistic |

Venue detail explains the opportunity and lets the player request a date/slot. A venue may reject the request or offer a support slot instead of a headline gig. Use simple immediate outcomes initially rather than email chains or negotiation systems. Venue fit is described qualitatively, never as a hidden score.

Incoming invitations still matter: supporting established acts, festivals, special performances, unexpected opportunities. They appear contextually on Home or Live, but progression must not depend on waiting for random offers.

### Touring (later)

Tour planning should also be initiated by the player: select an appropriate group of venues, dates and a touring set, review costs and feasibility, then confirm. Do not make the player wait for every individual offer. Reuse the booking and setlist systems. Full routing, travel logistics and simulated tour dates are deferred until individual gigs are fun.

## 9. Gig detail and setlist builder

Gig detail contains venue, date, type of audience, capacity/attendance estimate, available playing time, expected compensation and any relevant audience expectations. No arbitrary score objectives by default.

```text
 THE ELECTRIC ROOM / JUNE 17               [ Confirm setlist ]
 30:00 available | 25:19 scheduled | 13:48 actual gameplay

 CURRENT SETLIST                          AVAILABLE MATERIAL
 1. Cannonball      3:36  [Simulate]       Debaser        2:52
 2. Random Rules    4:02  [Simulate]       Cut Your Hair  3:06
 3. Dreaming        3:08  [Play]           Rid of Me      4:28
 4. Marquee Moon   10:40  [Play]           [Add new material...]
 5. Grounded       3:53  [Simulate]

 Audience: Familiar with your debut single; open to new songs.
 [Move up/down] [Remove] [Play/Simulate] [Preview]
```

(The durations above are illustrative; the implementation computes totals from the actual song metadata.)

### Rules

- The fictional set length includes every song, simulated or manual. Actual gameplay duration includes only manual slots.
- A mastered song with a completed manual live performance is eligible for simulation, never forced to simulate.
- Unmastered songs and songs that have never been manually played live must be manually played.
- **At least one song per ordinary gig must be manually played.** The player can choose any eligible song, including an old hit; no obligation to introduce new material every night.
- Allow reorder, removal, add from repertoire, preview and a simple controller-friendly Play/Simulate toggle. New library songs can be added subject to the adoption rule in Section 6.
- Prevent confirmation if the time limit is exceeded, the set is empty, or no manual slot exists. Allow reasonable underfilling; later balancing can model the consequences of an extremely short set.
- Show the audience's expected familiarity and major omissions qualitatively. A headline audience may want the hits; a festival audience may respond better to accessible or energetic material. No rigid rule requiring a specific set shape.

### Mastery

The previous brief's cumulative mastery approach remains: a full combo can immediately master a song; repeated strong plays can also do so. Exact thresholds are provisional and should be tuned. Mastery exists to reduce repetition, not reward grinding.

Separate mastery status from `hasCompletedManualLivePerformance` and compute simulation eligibility from both. Decide what qualifies as a completed performance if the song is failed, restarted, slowed down or played on an easier difficulty. Do not silently treat an abandoned attempt as a live debut.

## 10. Performing and returning to career

```mermaid
flowchart TD
    A[Confirmed setlist] --> B[Pre-show summary]
    B --> C[YARG difficulty and instrument setup]
    C --> D[Manual song slots in original relative order]
    D --> E[Automatically capture results]
    E --> F[Resolve simulated slots and complete gig once]
    F --> G[Post-gig report]
    G --> H[Career Home / Live]
```

Reuse YARG gameplay. The player should never feel they are leaving Career Mode and manually entering Quickplay. Only manually played slots need to be loaded into the YARG setlist; the career engine retains the full fictional order. A simple pre-show summary can establish venue, audience and context. Custom crowd effects and venue-specific presentation are enhancements, not prototype blockers.

Claude's technical review proposes a `SongFinished` hook in `GameManager`, a gameplay monitor and an attempt table. Preserve that approach subject to the spike. Ensure results are recorded exactly once, including failure/quit/restart/skip/crash cases, and that incomplete gigs cannot generate free money, fame or mastery. Decide explicitly what happens when a player quits after playing only part of a show.

### Post-gig report

```text
 THE ELECTRIC ROOM                                      A GREAT NIGHT
 Attendance 142/150          Revenue $385          New fans +37

 SONG                 PERFORMANCE              CROWD REACTION
 Cannonball           Simulated                Huge response
 Random Rules         Simulated                Warm reception
 Dreaming             98%                      Surprise favorite
 Marquee Moon         89%                      Mixed reaction
 Grounded             Simulated                Huge response

 Standout: Dreaming connected unusually well for an unreleased song.
 Mastery: Dreaming is now mastered.

 [ Continue ]                         [ View set / individual song ]
```

This is the main discovery mechanism. The player learns what works by playing gigs, not through fictional scouting emails. Show separate performance quality and audience reaction: an excellent performance can still be a poor fit, and a difficult song can attract a devoted niche audience.

For simulated slots, show that the performance was simulated and use plausible results informed by the player's prior real performances. The complete set contributes to the gig's reception, including order and familiar hits. Avoid making simulations more advantageous than actual performance. Update song history, audience perception, band following, finances and calendar automatically.

## 11. Records: projects, releases and promotion

The Records section is organized around **recording projects and the resulting catalogue**, not a Record button on every song.

```mermaid
flowchart TD
    A[Records] --> B[New Recording Project]
    A --> C[Existing Projects]
    A --> D[Discography]
    B --> E[Choose Single / EP / Album]
    E --> F[Select and sequence material]
    F --> G[Choose studio and budget]
    G --> H[Schedule recording]
    H --> I[Recording completed]
    I --> J[Artwork / release date / single / promotion]
    J --> K[Release scheduled on calendar]
    K --> L[Release goes live]
    L --> M[Reception and sales evolve]
    M --> D
```

### Records home

Display current projects prominently, followed by released singles/EPs/albums with artwork, release dates and concise reception summaries. Selecting a project resumes editing; selecting a release opens its permanent detail page.

### Recording project editor

- Format: standalone single, EP or album.
- Title, tracklist and ordering; simple artwork option or placeholder.
- Track readiness (mastered, needs work) and recording status.
- Studio and budget; schedule and total cost before committing.
- Financing: self-financed initially. Record deals may later provide funding, distribution or promotional reach but should not be a prerequisite for making music.
- Release date, lead single and basic promotion choices. Albums can have subsequent singles; standalone releases should be supported.

Allow incomplete projects to remain open while the player develops material. Avoid requiring the player to finish a complex wizard in one sitting.

**Open decision:** the original design suggested that recorded tracks must be mastered. This is a good simple starting rule, but decide whether studio readiness can come from rehearsal alone, and whether recording can itself involve playable takes. Do not force repeated performances of every mastered song. A possible later enhancement is optional manual focus tracks that improve recording quality. Keep the first implementation focused on projects, costs, release timing and consequences.

### Release detail

```text
 NOTHING TO DECLARE                          Debut album / Year 2
 [ Cover art ]                               10 tracks / 6,800 copies
                                             Underground success

 Tracks                                      Reception
 1. Cannonball   - Fan favorite              Core audience: Enthusiastic
 2. Grounded    - Lead single                Wider awareness: Limited
 3. Dreaming    - Growing interest            Current momentum: Steady
 ...
 [ Release a single from this album ]        [ Promote ]
```

After release, results develop over simulated time, not just a one-off success roll. Show factual sales/chart positions and qualitative reception; distinguish current popularity from lasting attachment. A deep cut can unexpectedly become a favorite. Actual promotion and recording economics may be very simple initially.

## 12. My Band, finances and history

**My Band** combines three related views, preferably tabs rather than independent top-level menus:

| View | Contents |
|---|---|
| Overview | Band name, visual identity, qualitative musical profile, current following, major achievements |
| Audience | Core musical communities, relative loyalty, broad recognition, most beloved songs, recent direction changes |
| History | Releases, gigs, career milestones, significant musical eras and archived reports |

Do not expose the hidden musical identity vector or audience compatibility numbers. The player learns their identity through descriptions such as "Guitar-driven, melancholic alternative rock with a devoted independent following." Eclectic or evolving bands are allowed.

History archives **events**, not retired songs. Clicking a past gig opens its setlist and results; clicking a release opens its release detail; clicking a song opens its song detail. Reuse these views rather than creating duplicate archive screens.

**Finances** is accessed from the funds header. Show current balance, recent income/expenses and upcoming commitments. Spend money directly in the relevant action (booking, recording, promotion); no separate bill-paying mechanic. Detailed accounting is deferred.

## 13. Hidden simulation and presentation contract

The UI is an interface to the simulation, not its debug panel.

| Data | Ordinary player sees |
|---|---|
| Fixed song attributes (catchiness, heaviness, complexity, melancholy, etc.) | Never numerical ratings |
| Limited, seeded save-specific resonance | Never directly shown |
| Song recognition, popularity and attachment | Qualitative descriptions backed by observed evidence |
| Audience preferences and band compatibility | Descriptions, venue characteristics, actual reception |
| Real performance results and mastery | Accuracy, FC, readiness/progress |
| Sales, chart positions, attendance, funds | Actual simulated factual values |

Generate short varied feedback from simulation state and contextual templates. A dedicated developer toggle can display internal values, factors and deterministic seeds for testing. Do not show raw values in the ordinary career UI, even as a tooltip.

For the initial metadata pilot, retain the ability to expand the attribute schema later. The full-library tagging task can be performed offline for this personal project; avoid sacrificing useful musical distinctions solely due to tagging volume, but avoid adding redundant dimensions before they have gameplay purpose. Untagged material can use low-confidence defaults. No runtime AI service is required.

## 14. Practical UI inventory and scope

These are logical views, not necessarily separate Unity scenes or prefabs. Use shared list/detail components, a reusable header, dialogs and a reusable results component. The developer should map them onto YARG's existing menu stack.

| Logical view | First integrated prototype | First real career slice | Later |
|---|---|---|---|
| Career entry/save/creation | Basic fixed test career | Yes | Visual polish |
| Shared header/Home/calendar | Minimal return screen | Yes | Rich timeline |
| Repertoire and song detail | Three test songs | Yes | Filters and history |
| Library picker | Reuse if practical | Yes | Full-library polish |
| Optional rehearsal | No | Basic or defer | Refine if useful |
| Live/venue directory/booking | Fixed test gig | Yes | Offers, larger venue ecosystem |
| Setlist builder | Fixed sequence | Yes, manual/simulated | Advanced sorting and presets |
| YARG setup/gameplay/results | Core integration | Reuse | Crowd and venue presentation |
| Gig report | Scores and mastery | Audience response and money | Richer reports |
| Records/project/release detail | No | At least a simple single release | EPs, albums, studio choices, campaigns |
| My Band and finances | No | Compact summary | Full history/audience views |
| Tour planner | No | No | Yes, after individual shows work |

### Suggested development sequence

1. **Integration spike:** career entry, native screen, fixed three-song setlist, automatic capture of results, return to career and persistent save; test failure, quit, skip and restart.
2. **Playable vertical slice:** new band, small tagged library, repertoire, proactive venue selection, calendar/Continue, setlist with manual/simulated slots, mastery/live-debut gating, gig report, cash and simple audience reactions.
3. **Validate the distinctive hook early:** release a single as a simple recording project, advance time, see its reception develop and observe the difference in future gigs. Do not spend months building a generic gig career before testing the release-and-reputation loop.
4. Expand into full albums, deeper audiences, history, production and promotion. Add touring, labels, richer visuals and other systems only after the core loop is enjoyable.

## 15. Questions for Claude before implementation expands

Use the checked-out YARG source and the existing technical review, not assumptions about what Unity should support.

1. Which existing YARG screens, widgets, list virtualization, navigation schemes, dialogs and song preview systems can be reused? Which proposed logical views can be combined?
2. How should the shared career header and navigation persist across code-built menus without creating fragile upstream changes? Can we retain native guitar navigation throughout?
3. Can a native library picker be launched from the setlist builder, return a chosen song and preserve the in-progress setlist? Can it support several selections conveniently?
4. What is the smallest feasible end-to-end UI for the spike? Provide the precise entry, gameplay, result and return transitions, including the save/session boundaries.
5. What is the safest way to handle completed versus interrupted manual gigs, simulation eligibility, mastery and co-op/difficulty settings? Propose simple rules rather than building many special cases.
6. Can the calendar advance deterministically and stop at required events without complex background processing? Propose a simple time model.
7. Which UI assets or Unity tooling are needed for a polished native look? How can we iterate visually without constant manual prefab editing?
8. Can a minimal single-release project and qualitative audience reactions fit into an early vertical slice? What can be cut without losing the core experience?
9. Are there any technical obstacles that materially undermine the proposed UX? Identify verified facts versus untested assumptions and reference actual files/classes where possible.

Please return a grounded critique, a proposed screen/component architecture, and a prioritized plan. Do not implement the entire specification at once. Favor a small native game that feels good to play over a feature-complete management interface.

## 16. Acceptance criteria for the first meaningful career build

A player can create a band, choose songs from their library, actively book a venue, advance to the date, build a setlist, perform it natively, see automatically captured results and audience reactions, and continue their career. Mastered songs can be simulated only after a real live debut; every ordinary gig requires at least one manual performance. Existing songs remain available indefinitely. A simple single project can be released and its reception evolves with time. The player can understand what happened without seeing hidden numerical attributes or reading a pile of messages. The save survives quitting and reopening the game.

The game should answer one essential question: **What kind of band are you becoming?**
