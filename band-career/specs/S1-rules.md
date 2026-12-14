# S1 rules: the first playable career in detail

**Status:** agreed through grilling on 2026-12-14. Companion to `S1-first-playable.md` (the spec); tickets point at the sections here. **Sources:** `DECISIONS.md` (every decision is there), `UI_RESPONSE.md`, `vision/`.
**Next spec:** S2, the first single release.

## 1. Goal

A career that's fun to play for a few hours with a small rated library:
- **Start:** create a band in London and pick its first songs.
- **Book and play:** book real venues, move through the days, build setlists that mix played and simulated songs, and play the gigs in YARG.
- **See what happened:** read reports where different crowds react differently to different songs, and watch return visits fill a venue up to the first sold-out show.

A designer view shows the hidden numbers, for tuning.

**Done when:**
1. A band can be created with a name and 4–6 starting songs, in London. Several bands can exist, each in its own save.
2. Venues can be booked days ahead, several at once. Each request is accepted or gets a "not yet" with a reason.
3. Continue moves day by day and stops on a gig day.
4. A setlist fits the slot. Mastered, debuted songs can be simulated; at least one song is played for real.
5. The played songs run in YARG back to back. The career records each result exactly once, including fails, skips, restarts, quits and crashes.
6. The report shows attendance against capacity, the fee, new fans, and a crowd reaction per song, in words.
7. The same setlist lands differently at a punk venue and at a folk venue, and differently in two saves with different seeds. Reloading a save never rerolls anything.
8. Playing a venue again soon draws a smaller crowd. Growing the fan base fills bigger rooms, and the first sell-out is marked.
9. The designer view explains every number in the report.
10. Quitting and reopening YARG at any point loses nothing that was really played.

**Not in S1:**
- releases (S2);
- invitations and support slots;
- other cities and touring;
- the My Band tabs, a calendar grid and charts;
- band members, promotion, labels and festivals.

## 2. Architecture

| Part | What | Where |
|---|---|---|
| **Sim** | Every rule in §4. Plain C#: netstandard2.1, C# 9, no Unity references. It's deterministic and unit-tested. | `Assets/Script/BandCareer/Sim/` |
| **Game** | Screens, YARG glue (setlist playback, the results hook, the attempt monitor), saving | `Assets/Script/BandCareer/` |
| **Data** | `attributes.json`, `song_attributes.json`, `scenes.json`, `cities/london.json`, `tuning.json` | `Assets/StreamingAssets/BandCareer/` |
| **Tests** | NUnit project that compiles the Sim sources; `dotnet test` | `band-career/tests/` |
| **Tools** | Rating pipeline (Python); GigSim command-line tool (C#, uses the Sim) | `band-career/rating/`, `band-career/tools/` |

**How the Sim is used:**
- It's one facade, `Career`, with commands (create band, adopt song, request booking, cancel, Continue, resolve gig, record rehearsal) and queries.
- Every command takes the current `CareerState`, the world data and its inputs, and returns the new state plus a result: report, messages, breakdown.
- It never reads files and never keeps a clock. The Game passes "today" in.

**Saving: one SQLite file per band.**
- A `State` row holds `CareerState` as versioned JSON.
- Append-only history tables: `Gig`, `GigSlot`, `Attempt`, `AttemptResult`, `Message`.
- A command's new state and its history rows are written in **one transaction**.
- A gig is marked processed in that same transaction, so it can never be processed twice.
- **Why:** the Sim stays free of storage code, there's one transaction per action, and schema changes are JSON migrations.

**Randomness:** `Rng.For(bandSeed, …parts)` gives a deterministic stream for each purpose, for example a gig, a slot or a booking. The same save and the same choices give the same outcome.

## 3. Data

- **Song attributes:** the 22 in `attributes.json`, 0–10, never shown to the player. They're looked up in this order:
  1. the song key;
  2. normalized `artist|title`, because ids differ between machines and 6 songs share the placeholder id `0`;
  3. a **genre default**: the average of rated songs in the same genre, else 5s. The song is flagged *untagged*.

  `SongKey` treats id `0` as no id.
- **Scenes** (`scenes.json`): there are seven: indie & alternative, rock, pop, punk, metal, folk & singer-songwriter, prog. Each scene has:
  - `likes`: an attribute → weight table, −1 to +1. Attributes it doesn't list don't matter to it.
  - `newMaterialAppetite`, 0–1;
  - a display name.

  Adding a scene means adding an entry.
- **City** (`cities/london.json`): name, currency (£), `sceneAudience` (gig-goers per scene), and about 15 real venues. Each venue has:
  - id, name, area and capacity;
  - the scenes it books, as `sceneId → weight`;
  - fee, slot minutes and booking lead days (min–max);
  - its regulars: the walk-in pool;
  - a size tier from capacity: T1 ≤150, T2 ≤400, T3 ≤1,000, T4 ≤2,500, T5 ≤5,000.
- **Tuning** (`tuning.json`): every number in §4. All of them are provisional. Nothing in §4 is a hard-coded constant.

## 4. Rules

### 4.1 Calendar and Continue
- Dates are real weekdays and months, shown as "Year N". A new band starts on a Monday in Year 1.
- Continue advances one day at a time. It stops on the first day with a gig, or after 7 days.
- On a gig day it waits until the gig is played or cancelled.
- The Monday tick: buzz fades (`buzzWeeklyDecay`). Fans never fade.
- Rehearsal takes no in-game time.

### 4.2 Repertoire and mastery
- Any library song can be adopted at any time. There's no limit, and songs never leave the repertoire.
- Each entry records:
  - adopted date and mastery points;
  - debut date;
  - the last 5 counted manual results (percent, FC), the best percent ever and the FC count;
  - times played and times simulated.
- **Mastery** points per counted play (existing `Mastery.PointsFor`): FC 100, ≥98% 65, ≥95% 50, ≥90% 34, ≥80% 20, else 10, a real fail 0. A song is mastered at 100 points and **stays mastered**.
- Mastery is band-wide and comes from the **best human result** in the slot. Bots never count; a slot only bots played counts as not performed.
- **Debut:** the song's first Performed or Rough manual slot at a gig.
- **Simulation eligible:** mastered *and* debuted. Eligible songs can still be played manually.
- **Rehearsal:** plays at 100% speed or faster earn mastery. There's no debut, no audience effect and no time cost. Slower plays are recorded only.
- **Ability** (used by simulated slots, §4.6): the mean of the **best 3 of the last 5** counted manual results.
  - Early learning attempts drop out after five newer results.
  - One bad night doesn't drag it down.

### 4.3 Performance rules
**Each slot gets one outcome:**

| Outcome | When | Mastery | Debut | Crowd | Counts for the reward gate |
|---|---|---|---|---|---|
| Performed | Reached the end at ≥100% speed with no real fail | by percent | yes | normal reaction | yes |
| Rough | A real fail, then continued with no-fail from the fail screen | 0 | yes | normal, execution −0.25 | yes |
| Slowed | Reached the end below 100% speed | 0 | no | normal, execution −0.25 | **no** |
| Skipped | Skipped from pause | 0 | no | fixed `skipReaction` (see §4.6) | no |
| Not reached | After a quit | 0 | no | not in the set | no |
| Simulated | Eligible song marked SIM | — | — | normal, execution from ability | no |

- **No-fail from the start:** YARG never reports a fail while no-fail is on. The song is Performed and its percent sets mastery and execution. A low percent already costs execution (below 80%: −0.12).
- **Restart:** the last attempt counts.

**The gig as a whole:**
- **Completed** or **cut short** (quit, or a crash found on the next open).
- **Reward gate:** the gig is not cut short *and* has at least one Performed or Rough slot.
- **Money:**
  - The venue's fixed fee is paid in full when the gate passes, whatever the crowd thought.
  - **Gig costs** (`gigCost[tier]`) are paid for every gig that takes place, cut short or not.
  - So a cut-short gig loses its costs, and a gig whose gate fails earns no fee.
- Completed manual slots always keep their mastery and debut, even in a cut-short gig.

**Cancelling (minor):**
- **Before the gig day:** free. The venue says "not yet" for `cancelCooldownDays` (21).
- **On the gig day,** from Continue's stop: you pay `lateCancelShare` × the gig's costs, buzz drops by `lateCancelBuzz`, and the venue refuses for `lateCancelCooldownDays` (42).

### 4.4 Audience and attendance
**The principle (vision review, 2026-12-14):** the seven scenes are **the world you can explore, not seven panels of judges**. Three separate things:
- **Compatibility:** how likely someone from a scene is to enjoy a song *if they hear it*. It's the hidden Fit, there from the start, and never shown.
- **Awareness:** whether they have heard the band at all. Only people who were actually reached exist in the simulation: the admitted crowd, then the fans it produced. Everyone else simply doesn't know you, and nobody simulates their opinion.
- **Attachment:** how much the people who know you care about a song (§4.7).

In S1, venues are the only way to reach people. Radio, promotion, festivals and word of mouth come later and will be more ways to expose people.

**Units:** fans and people are whole numbers. Probabilities and shares are 0–1.

**Fans**
- For each scene s, the band has `devoted[s]` and `casual[s]`: real people who follow the band, with that scene's taste.
- **Friends and family:** `friends` (15) people with no scene, who come to early shows (`pFriends`, ×`friendsFade` per gig after the first few). They react warmly (+`friendsWarmth`, with average taste), never convert and never grow. A new band starts with **no scene fans at all**.
- **Scene audience:** the city data gives each scene a size, `sceneAudience[s]`: London's gig-goers for that scene. It sets diminishing returns (§4.7).

**Identity fit** to a scene is the average, over the band's recent live songs (its repertoire before any gig), of `max(0, Fit(song, s))`. An eclectic band fits several scenes partly; it isn't averaged into blandness.

**Who wants to come** (demand), for a gig at venue v:
- **Venue affinity** of a scene: `aff(v, s)` = the venue's booking weight for s, normalized so its top scene = 1.
- **Devoted fans:** `devoted[s] × pDevoted × (devFloor + (1 − devFloor) × aff(v, s)) × fanFatigue_dev`
- **Casual fans:** `casual[s] × pCasual × (casFloor + (1 − casFloor) × aff(v, s)) × fanFatigue_cas`
  - Casual fans care more about the room: `casFloor` (0.25) is well below `devFloor` (0.7).
  - So the venue decides which fans turn up.
- **Locals**, for each of the venue's scenes s: `regulars(v) × share(v, s) × (localBase + buzz × localBuzz + identityFit(s) × localFit) × venueFatigue`

**Fatigue.** London is one city, so this is kept mild:
- **Fan fatigue** depends only on the days since the band's last gig:
  - casual fans: ×0.75 under 7 days, ×0.9 under 14 days;
  - devoted fans: ×0.9 under 7 days, ×1 after that.
- **Venue fatigue** applies to the locals of *that venue only*: ×0.5 under 14 days, ×0.75 under 30 days since the band last played it.
- Playing different clubs every week is nearly unpenalized. Returning to the same club every week isn't (GigSim checks this, §4.10).

**Who gets in.** Capacity is filled in priority order: devoted first, then casual, then locals. Each group is scaled down evenly if it doesn't fit.
- **Attendance** = the people admitted, with seeded noise (±`attendanceNoise`) applied to demand before admission.
- **Turned away** = demand − attendance. More than 0 means a **sell-out**; the first sell-out is a milestone.
- The crowd composition, the reactions and the conversions in §4.6–§4.7 all use the **admitted** people, never demand. Friends are admitted with the devoted fans.

### 4.5 Booking
- Choosing a venue lists the dates in its lead window that are free for the venue and free for the band.
  - A venue's busy nights are seeded per venue and date.
  - The band can't play two gigs on one day.
  - Several future gigs are fine.
- **Forecast:** the expected attendance *on the gig date*. It uses:
  - today's fans;
  - buzz decayed to that date;
  - fatigue as if every gig already booked before that date has been played.
- **Acceptance:**
  - T1 venues always accept a free date.
  - Bigger venues accept when the forecast is at least `acceptShare[tier]` × capacity.
  - The answer is final; it isn't re-checked later.
- **"Not yet" reasons**, in words: not enough draw, no free dates, a cancellation cooldown, or a bad last show there (§4.7).

### 4.6 Reception
**Units:** a reaction is a number from −1 (lost them) to +1 (euphoric). Every term below is in reaction points.

**Segments.** The admitted crowd is split into segments: a scene s × a group g, where g is devoted, casual or local. Each segment reacts on its own. The song's reaction is the headcount-weighted mean over the segments.

**Fit(song, s)** is compatibility: "is this potentially the right audience?", from −1 to +1. It is **not** appeal. Resonance, familiarity and the performance decide how a song actually goes down. Hybrid model (2026-12-15, `World/Taste.cs`, data in scenes.json, weights in `tuning.taste`):
- **Reference (0.65):** each scene has 6–9 **branches** (e.g. indie: slacker & lo-fi, jangle, shoegaze, post-punk, art rock…), each with 1–4 reference songs it loves.
  - Similarity is −distance on attributes standardized over the rated library, soft-maxed over the reference songs. So a song fits by strongly resembling **one** branch, never the average of all of them.
  - It's standardized per scene over the library, plus the scene's `openness`, then tanh.
- **Traits (0.35):** ranges a scene tolerates. Inside costs nothing; up to −1 at 3 points outside. They are **objections only** ("too heavy for us"), never enthusiasm.
- **Genre (0.15):** a modest hint from the song's genre, 0 if unlisted.
- **Results:**
  - Broad scenes accept more of the library than niche ones (songs with fit > 0.2: pop 104, rock 86, indie 74, folk 60, punk 39, metal 26, prog 26 of 252).
  - A scene's own reference-style set reaches about 0.75.
  - Uniformly inflated ratings don't change the order.
- The reference lists are a draft by Claude for the vision side to edit; reference songs only need a rating, not a place in the library.

**The segment's base reaction** to a played or simulated song:

`base = wFit × Fit(song, s) + resonance + execution + newMaterial + noise`

- `wFit` = 0.6, so fit spans ±0.6 and stays the biggest term.
- **Resonance:** the song's save-specific live modifier, in reaction points, the same for every segment.
  - It's drawn once per song per save from the seed (no storage; songs added later are covered).
  - Its magnitude is |r| ≤ 0.05 for 70% of songs, ≤ 0.15 for 25% and ≤ 0.30 for 5%, with a random sign.
  - At most it moves a song by half the fit range, so it can't turn every misfit into a hit.
- **Execution:** FC +0.15, ≥95% +0.08, ≥90% +0.03, ≥80% −0.05, below that −0.12; Rough or Slowed −0.25.
- **newMaterial** = `−wNew × (1 − appetite[s]) × (1 − recognition)` with `wNew` = 0.15.
  - recognition is the segment's (§4.7). For locals it's 0.
  - So an unknown song costs up to 0.15 with a scene that wants the hits, and almost nothing with an adventurous one.
- **Noise:** seeded, ±`reactionNoise` (0.05).

**Familiarity** applies to fans only. It needs recognition **and** attachment:

`familiar = recognition[s] × (wRecog + wAttach × attachment[s])` with `wRecog` = 0.03, `wAttach` = 0.25

- A known but unloved song gets almost nothing. A known and disliked song (attachment below 0) is worse for being known.
- A known and loved one gets up to +0.28.

**The segment's reaction** = clamp(base + familiar, −1, +1). Devoted fans get `+devotedWarmth` (0.05).

**Skipped slot:** every segment reacts at exactly `skipReaction` (−0.3). No fit, familiarity or resonance applies. It doesn't update recognition or attachment, and it weighs `skipMinutes` (1) in the gig reaction.

**Simulated slot:** the performance is the song's **ability** (§4.2) + seeded jitter (±1.5 points), capped at its best manual percent ever. The execution tier comes from that figure. FC-tier execution is allowed only if at least 2 of its last 5 manual results were FCs.

**Gig reaction** = the mean of song reactions, weighted by song length (minutes). A set under 75% of the slot gets −`shortSetPenalty` (0.1).

### 4.7 Gig resolution
**Gig money:** §4.3.

**Song reputation** is a career-level record per song. Per-scene entries exist **only for scenes whose people have actually heard it**. Storage is sparse: no entry means nobody there knows it. That's different from them disliking it.
- **Career-level:** times played live, times simulated, the best and recent reactions, and its peak crowd.
- **Per exposed scene:**
  - **`known[s]`:** how many of the band's scene-s fans know the song. recognition[s] = known[s] / fans[s] (devoted + casual), capped at 1.
    - When the song is played (manual or simulated), every admitted scene-s fan who didn't know it now does: `known[s] += attendingFans[s] × (1 − recognition[s])`.
    - New fans converted at this gig count as knowing this gig's songs.
    - Fans who drift away take their share of `known` with them.
  - **`attachment[s]`,** from −1 to +1, starting at 0. After each play, it moves toward that scene's fan reaction *without* the familiarity term:
    `attachment += attachRate × exposure × (baseReaction − attachment)`
    - exposure = attending scene-s fans / scene-s fans;
    - attachRate = 0.25.
    - So a song becomes beloved only by going down well again and again, never just by being played often. Leaving out the familiarity term stops it feeding on itself.
  - **`evidence[s]`:** the number of performances seen by scene-s fans. Words like "Too early to tell" read it.

**Fan changes.** These apply only when the reward gate passes, except the bad-gig losses.
- **Locals → casual:** `newCasual[s] = locals[s] × convLocal × f(r) × room[s]`
- **Casual → devoted** is a **transfer**: `n = casualAttending[s] × convCasual × f(r) × room[s]`, then `casual[s] −= n` and `devoted[s] += n`.
- **The terms:**
  - r is the reaction of that scene's segments;
  - f(r) = max(0, r)²: a merely warm gig converts little and a great one converts a lot;
  - room[s] = 1 − (devoted[s] + casual[s]) / sceneAudience[s]: the diminishing returns.
- **Bad gigs** (gig reaction below `badGig`, −0.15) **cost** something. Some casual fans who were there drift away: `casualAttending[s] × badGigCasualLoss × |r|`.
  - Buzz drops by `badGigBuzz`.
  - That venue's outlook drops for `badGigVenueDays` (30): its acceptance share +0.1, reason "your last show here didn't go well".
  - Devoted fans never leave over one gig. Time away costs only buzz.

**Buzz** stays between 0 and 1. After a gig: `buzz += buzzGain × fullness × max(0, gigReaction)`, where fullness = attendance / capacity. Bad gigs: above.

**Messages:** a gig summary, the first sell-out, and copies of booking answers.

### 4.8 Words
- Reports, reasons and song descriptions come from templates. The template is picked by seeded RNG and the wording by thresholds in `tuning.json`.
- The player sees facts as numbers (attendance, fee, accuracy, FC) and hidden values only as words.
- A new song reads "Not yet performed" or "Too early to tell" until it has evidence.
- **Song descriptions are about the band's actual career, never about theoretical compatibility.** There's no table of scenes judging a song. Examples, each with its trigger:
  - "A favourite among your longtime fans": high attachment among devoted fans.
  - "Your most recognizable live song": the highest recognition in the repertoire.
  - "Relatively unknown outside your local scene": exposure mostly in one scene.
  - "Starting to attract listeners beyond your established audience": rising known count in a newer scene.
  - "Frequently played but rarely requested": a lot of evidence, little attachment.
  - "An unexpected crossover hit": strong attachment in a scene away from the band's main one.

### 4.9 Inbox
- A message has a date, kind, title, body, read flag and an optional link (a gig).
- Nothing required lives only in the inbox, and Continue never stops for mail.

### 4.10 Designer breakdown
Every result carries a `Breakdown`:
- for each slot: fit by scene, familiarity, resonance, execution, noise and total;
- the attendance parts;
- the booking's expected draw against its threshold;
- the seeds.

The Game shows it behind a dev key. GigSim prints it.

**GigSim checks balance and exploits, not only the maths.** Each scenario is a short scripted career, run over many seeds:
- the same club every week vs a different club every week (rotating must win clearly, and must not be penalized much);
- the smallest legal manual part (one short song played, the rest simulated): it must not beat playing more;
- quitting after the first song, and skip-heavy sets: these must never be profitable;
- short sets;
- booking above your level early;
- cancel-and-rebook churn;
- staying in tiny venues forever: income and fans must plateau;
- an eclectic band vs a focused band: both must be able to grow;
- a song's early bad attempts followed by real improvement: its simulated slots must catch up;
- a song played often to a scene that dislikes it: it must not become beloved;
- a single huge resonance song in a bad-fit room;
- growth over 50 gigs: diminishing returns must show.

### 4.11 Later mechanics (explicitly not in S1)
- **Changes of direction:** existing fans react to new material by their expectations and loyalty, while new material can reach new audiences *only through exposure* (venues, radio, promotion, festivals, word of mouth). S1 already handles the first half through scene taste and devoted warmth.
- **Setlist sequencing and crowd momentum:** openers, closers, energy flow, contrast, and a crowd that warms up or tires within a set.
  - S1 stores each slot's position, and the breakdown has a `momentum` term that is always 0, so adding it later changes no data.
- **Releases:** the first single (S2) is the next major gameplay feature after S1.

## 5. Screens (Game)

Built as in `UI_RESPONSE.md` §5:
- **Your bands**, then **Create band**: name, then starting songs through the library search in a loop.
- **Home:**
  - next commitment;
  - tiles for Repertoire, Live and Records (Records is empty until S2);
  - inbox preview;
  - Start = Continue.
- **Repertoire:** Mastered, Learning and New sections. Song detail, add material, rehearse.
- **Live:** Upcoming, then Venues. Venue detail has a booking dialog; an upcoming gig can be cancelled.
- **Setlist builder:**
  - two columns, with slot time against set time;
  - PLAY or SIM per eligible song;
  - a LIVE DEBUT tag;
  - at least one PLAY.
- **The gig:** the PLAY slots go to YARG's setlist in set order. The Sim resolves the gig when the menu returns.
- **Gig report.**
- **Inbox.**
- **Designer overlay**, behind a dev key.

## 6. Testing

- **Sim:** one test file per module in §4. Tests come first. Seeds make every case reproducible.
  - Tests run with `dotnet test` wherever the .NET SDK exists: the laptop, or this Mac if the SDK gets installed.
  - They can also run in Unity's Test Runner.
- **Game:** each screen ticket ends with a short play checklist on Windows.
- **Balance:** GigSim runs set × venue × seed matrices, so we can see reactions spread across scenes before play-testing.
