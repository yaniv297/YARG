# Band Career: decisions

A living list of design decisions. Newest additions go at the bottom of each section.

## Scope

- **Roles:** Yaniv works with ChatGPT on the vision (what the game should be) and with Claude on the implementation (how it gets built in YARG). Docs here are the implementation side.

- A **personal project built around Yaniv's own library**, at least for now. No general-purpose tooling for other people's libraries.
- The library is ~6,000 songs on the PC (the Mac's rb-library-manager cache has 4,465 from July 2026; the final list comes from the PC).
- Song attributes are **tagged once for the whole library by an agent** (offline, AI-assisted). No automatic classifier. Songs added later get defaults from their genre until they're tagged. The number of songs is not a reason to simplify the simulation.

## Design principles (agreed 2026-12-14)

- Subjective attributes, hidden potential and reputation scores are **invisible to players**. Written reports communicate discoveries and consequences.
- A designer debug view shows the real numbers. It's for tuning only.
- **Mastery removes repetition, never adds grinding.** Once mastered, a song stays mastered.
- **Every established niche stays viable.** Trends mostly affect crossover opportunities.
- **Randomness is limited, fixed per save, and discoverable** through audience feedback.
- **Untagged songs stay playable. Chart updates keep their career history** (songs are keyed by DTA `song_id`, else `yarg_guid`, else artist + title, never by hash).
- The eventual interface should feel like a polished native game. The first versions can look basic.
- **A rudimentary single release + audience response comes early**, so the career concept itself gets tested, not just gigs and mastery.

## Defaults chosen for the first playable (open to change)

- **Mastery is per song, for the band.** A performance counts with the best human result in it. Any instrument and any difficulty count; there's no calibration by difficulty for now.
- **Slowed-down plays (speed < 100%) earn no mastery.** They're still recorded.
- **No-fail plays count normally.** YARG can't report a fail while no-fail is on. A real fail is recorded even if you then turn on no-fail from the fail screen and finish the song.
- **Quickplay never counts toward the career.**
- **A gig can't contain the same song twice** (YARG's setlist doesn't allow it).
- **Several bands, each its own save** (Yaniv, 2026-12-14). Starting a new band never retires or ends another; retiring is sad and must never be the price of trying something new. A band can take a break and come back.

## Complexity cut from the first playable

| Design idea | First playable | Later |
|---|---|---|
| 5–8 scenes | 3–4 scenes | more |
| Several fan groups per scene, each with loyalty, expectations and attachments | one fan pool per scene (size, loyalty, taste) | segments |
| Song reputation per fan group | per song: recognition, current popularity, attachment, evidence count | per group |
| Setlist flow and pacing scoring | set length + familiar/new balance + crowd energy | pacing, contrast |
| Venues, promoters, support slots | offers from a small venue table per scene | promoters, support slots |
| Albums with producers, studios, labels | **single first**, then EP/album with a budget | producers, labels |
| Crowd reacting inside songs | after-gig report only | in-song crowd |
| Calendar | weeks; each action costs a fixed number of weeks | finer |
| Economy | cash in/out from gigs and releases | merch, deals |

## Song attributes v1 (superseded by the vision list below)

Ten attributes, each 0–10, plus one category:
- catchiness, energy, heaviness, complexity, experimentalism, melancholy, intimacy, sing-along, danceability, lyrical focus
- **home scene** (category)

Factual data (genre, year, length, instruments, difficulty tiers) comes from YARG.

**Tagging pass:**
1. A pilot of ~100 songs first, to calibrate the attribute definitions.
2. Then the full library in batches of ~100, about 45 batches.
3. Output: JSON keyed by song key, plus an overrides file Yaniv edits by hand.

## Adopted from ChatGPT's UX proposal (2026-12-14, see vision/BAND_CAREER_UI_DESIGN.md and UI_RESPONSE.md)

- ~~No inbox.~~ Superseded: there is an inbox, but the design isn't built around it (see the last section). Home = next commitment, section tiles, inbox preview.
- **Player-initiated bookings** from a venue directory; invitations are extra. First slice: booking answers are "accepted" or "not yet".
- **Live debut rule:** a song can be simulated only when mastered AND debuted live. Rehearsals never count as a debut.
- **At least one manual song per ordinary gig.**
- **Songs never leave the catalogue** (no retiring or restoring songs).
- **Days + Continue** (Start button) replace "weeks per action". Continue stops at the first required event, or after 7 days.
- **Tabs:** Home, Repertoire, Live, Records, My Band; switched with d-pad Left/Right, Select as fallback. Frets always belong to the screen.
- **Performance rules:** see UI_RESPONSE.md §3 (quit mid-show = cut short: no fee/fans/reputation; completed songs keep mastery and debut; < 100% speed = practice).
- **Records** are projects; the first slice is singles only. No chart positions yet (sales + words).

## Vision answers, second round (2026-12-14)

The vision side approved the revised UX, the component architecture and the plan. **The priority is implementation and testing, not new design features.** Every balancing number is provisional.

- **Performance rules approved in principle** (UI_RESPONSE.md §3).
  - A gig earns positive rewards (fee, new fans, reputation gain) only with **at least one completed manual performance**.
  - Quitting forfeits the fee. Completed songs keep their mastery.
  - No-fail is allowed.
- **Bookings:** accepted / not yet is enough at first. Later, acceptance depends on musical fit, audience size and reputation.
- **Several future gigs can be booked at the same time.**
- **The time values in UI_RESPONSE.md §4 stand** as provisional tuning numbers.
- **Any difficulty counts** for now. Mastery is band-wide, from the best human result. Bots never count.
- **Song attributes v1:** 19 attributes, all hidden from the player, stored so more can be added later:
  catchiness, accessibility, sing-along potential, danceability, heaviness, energy, aggression, groove, rawness, atmosphere, melancholy, emotional intensity, intimacy, playfulness, complexity, experimentalism, technical musicianship, lyrical emphasis, lyrical depth.
  (My "home scene" category isn't in the list; dropped for now.)
- **A basic designer/debug view and a small classified song sample come early**, in time to test audience reactions and musical fit in the first playable gigs.

## Inbox (Yaniv, 2026-12-14)

"There should be an inbox somewhere", but the design isn't built around it.
- It lives on **Home**: the news panel becomes an inbox preview (latest messages, unread count), and one fret opens the full Inbox list.
- Messages: booking replies, gig report summaries, release reception, scene and press notes; invitations later.
- **Nothing required lives only in the inbox.** Continue never stops for mail. An actionable message also appears where its action lives (an invitation shows on Live).
- Cost: one list screen (the History clone) and one message table.

## Grilling round 1 (Yaniv + ChatGPT, 2026-12-14)

- **Real cities, real venue names.** The first draft starts in **London**. Later the player chooses a starting city from a few major cities. Cities and venues are data, not code.
- **Scenes are data:** one taste profile per scene (weights over the song attributes). Adding folk, prog, electronic or singer-songwriter later means adding a profile. The library's genre mix must not dictate the world. Punk and metal are not one scene, and "rock" is very broad (ChatGPT). The first-playable list is in round 2.
- **Playing well matters, moderately, both ways.** Good playing makes the audience more receptive; weaker playing makes them like the song less. The song itself counts more. (Mastery already rewards playing well.)
- **Set length:** the builder blocks a set longer than the slot. Short sets are allowed; under ~75% of the slot gets noticed.
- **Pay:** a fixed fee per venue at first. **Attendance is simulated properly from the start** and shown as attendance/capacity. Return visits should visibly fill a venue, and **the first sold-out show should feel like an achievement**.
- **New material:** no limit.
- **Rehearsal is optional:** no pressure, no penalties, never required.
- **Booking:** bigger venues judge your **potential draw**, not your raw fan count (300 devoted fans can fill a 200-cap room; 1,000 casual fans may not). A simple threshold is fine at first.
  - Several future gigs can be booked; you can't double-book yourself.
  - **Playing the same venue again soon gives diminishing returns**, so the best strategy is never "the same profitable club every week".
- **Inbox:** as proposed (Home preview + full list; Continue never stops for mail).
- **Song sample:** we pick the songs; **a different agent rates them**.
- **Don't cut attributes** (Yaniv): many attributes give the world its variety and depth.
- **Designer view:** as proposed (dev key shows hidden numbers and a per-song "why" on the gig report; read-only; plus a Mac-side gig simulator command).

## Grilling round 2 (2026-12-14)

Yaniv answered Q5 and Q6 and said yes to everything else.
- **Scenes in the first playable (seven):** Indie & alternative, Rock (classic and mainstream), Pop, Punk, Metal, **Folk & singer-songwriter**, **Prog** (the last two added by Yaniv). Each is one data entry.
- **London:** about 15 real venues, from ~100-capacity pub rooms up to O2 Academy Brixton (~5,000), each tagged with the scenes it books. Capacities are looked up and kept in a data file. Arenas come later.
- **Rehearsal takes no in-game time.** It earns mastery; no debut, no audience effect.
- **Attendance** comes from devoted fans (most shows), casual fans (sometimes) and curious locals (the venue's regulars, more with buzz).
  - Good shows move people up those groups.
  - Returning to the same venue within about a month draws fewer.
  - The booking decision estimates your draw with the same calculation.
  - The first sold-out show gets its own report line and an inbox message.
- **ChatGPT rates the songs.** Claude writes the rating guide and the song list, then validates and imports the answers.
- ~~The attributes stay at the 19.~~ Superseded below: 22.
- **Sample:** Claude drafts ~100 songs from the library across the scenes, fits and misfits alike; Yaniv edits the list.

## Grilling round 3 (2026-12-14): done

Both yes, and **neither is a core mechanism**: build them minimally and late, and tune them lightly.
- **Cancelling a booked gig:** allowed before its day, with no money lost; that venue says "not yet" for a few weeks. On the gig day, Continue stops: play it or cancel it.
- **Time away:** only buzz fades. Fans never leave, so a break costs nothing one or two good shows can't win back.

Grilling finished. Next: spec, glossary and tickets (local files in `band-career/`), the 100-song sample list and the rating guide for ChatGPT.
- **The sample includes deep cuts and variety** (Yaniv), not just the most famous songs: 139 songs, 73 of them deep cuts (album tracks and lesser-known artists from the library), plus 6 novelty wildcards.
- **Correction (Yaniv): "no penalties" meant rehearsal only. Bad gigs can cost:** money (every gig has costs, paid even when it's cut short), buzz, some casual fans, and the venue's keenness. One bad gig never costs devoted fans; time away still costs only buzz.
- **Sample enlarged to ~250 songs** (Yaniv: the list felt narrow): the 139 picks plus 113 random songs, one per artist, from artists not yet listed, spread across every genre in the library. 7 ChatGPT batches.

## Vision review of S1 (ChatGPT via Yaniv, 2026-12-14)

The scope and architecture are approved; proceed. Releases stay in S2, and **the first single is the next major gameplay feature after S1.** The ten clarifications are applied in S1-rules §4.2–§4.7 and §4.10–§4.11:
1. **Song recognition and attachment are stored per scene.** The UI summarizes them.
2. **The venue decides which fans come**, casual fans most of all. Capacity admits devoted fans first, then casual, then locals. Composition and conversions use the people admitted.
3. **Familiarity needs attachment:** known-and-loved helps, known-and-disliked hurts. Attachment updates leave out the familiarity term so it can't feed on itself.
4. **Skipped slots have their own fixed reaction.** No fit, resonance or familiarity applies.
5. **Exact units:** reactions run −1…+1. Resonance is in reaction points (≤0.05 for 70% of songs, ≤0.15 for 25%, ≤0.30 for 5%). New material = −0.15 × (1 − appetite) × (1 − recognition).
6. **Fatigue is mild:** fan fatigue depends only on days since the last gig; venue fatigue hits only that venue's locals. Rotating clubs weekly is nearly free.
7. **Casual → devoted is a transfer.** Conversion is scaled by room = 1 − fans / scene audience (diminishing returns).
8. **Simulated slots use ability:** the best 3 of the last 5 manual results, capped at the best ever.
9. **Clarified:**
   - Gig-day cancellation costs a share of the gig's costs, some buzz and a 42-day cooldown.
   - A gig that passes the gate pays its full fee whatever the reaction; costs are always paid.
   - No-fail from the start counts as Performed, judged by percent. A real fail continued with no-fail is Rough.
   - A slowed play at a gig earns no mastery or debut and doesn't open the reward gate.
   - Booking forecasts use the gig date.
10. **Setlist sequencing and crowd momentum are explicit later mechanics.** S1 stores slot positions and a zero momentum term.

**GigSim must investigate balance and exploits**, not just the maths. The scenario list is in S1-rules §4.10.

**Audience model (ChatGPT, same day): scenes are a world to explore, not seven panels of judges.**
- **Compatibility** (hidden Fit) exists from the start.
- **Awareness** exists only where people were really reached.
- **Attachment** grows among those who know you.
- A new band starts with friends and family only, and no scene fans.
- Song reputation is career-level, with per-scene entries only where the song was actually heard. Descriptions talk about the real career ("A favourite among your longtime fans", "An unexpected crossover hit"), never a table of scenes judging the song.

**Attributes: 22** (ChatGPT via Yaniv). The 19 plus **euphoria, melodicism, dynamics**, appended in that order. The rating batches have been regenerated.

## Build notes, 2026-12-14
- **Ratings imported:** all 252 songs on all 22 attributes. The lyrics columns came in a second ChatGPT sheet that matched the first in every other cell. Medusa was rated by Claude from Yaniv's description. There's no confidence column.
  - The ratings skew high: catchiness, melodicism and accessibility average 7–7.7 and almost never go below 3. Fit still separates the scenes sensibly (metal's top song is Meshuggah, folk's is Skeeter Davis, prog's is King Crimson).
  - Two oddities to watch: the indie scene's top songs are prog and metal (Opeth, King Crimson), and the rock scene's include ABBA and Footloose. That points to the scene weights (scenes.json), not the ratings.
- **Pacing, provisional (Claude):** the S1-rules conversion numbers made bands shrink. With friends fading and about 0.1 new fans a gig, a perfect punk set at a 100-cap pub went from 27 people down to 15 over 30 gigs. Retuned with the formulas' shapes unchanged:
  - convLocal 0.25 → 1.5, convCasual 0.2 → 0.5;
  - pCasual 0.2 → 0.35, localBase 0.12 → 0.4, localFit 0.25 → 0.6.
  - Target: with an ideal-fit set, fortnightly gigs sell out a 100-cap pub around gig 22 (about 10 months). GigSim (T13) measures this on the real data.
  - **The pacing target is the vision side's call.** This is a placeholder.

## Vision review of the build, 2026-12-14 (ChatGPT via Yaniv)
- **Scene taste isn't additive.** The combination of attributes matters (indie likes experimentalism but not virtuosity, rawness but not extreme heaviness). Genre may give a modest compatibility hint.
  - Claude prototyped three models on the 252 songs (scratch script).
    - The additive model puts Opeth and King Crimson in indie's top 6.
    - Exemplars alone are noisy with the sample's thin scene tags.
    - A **hybrid works best**: about 0.6 similarity to the scene's exemplar songs, 0.25 traits and 0.15 genre hint. Indie's top 6 become Mitski, Slowdive, Psychedelic Furs, Sunny Day Real Estate, The National and Pixies. Punk's become the Clash, Buzzcocks and the Replacements.
  - Proposal: each scene in scenes.json gets a curated "loves songs like" list (Claude drafts, the vision side edits), traits as ideal ranges rather than "more is better", and a genre hint table.
  - Exemplar similarity is measured against the library itself, so it's robust to inflated ratings.
- **Growth pace:** about 10 months to sell out a 100-cap pub is fine. What matters is the **range of trajectories**: breakout, steady, small cult following (not a failure), struggling until the band finds its audience. Not every band should follow the same curve.
- **Fan loss, agreed scale:**
  - inactivity: buzz fades, fans stay;
  - mediocre gig: little or no growth;
  - genuinely bad gig: some casual fans leave;
  - repeatedly terrible gigs: damaged live reputation (NOT BUILT YET);
  - artistic change: some fans leave and others find you (later, §4.11);
  - devoted fans are much harder to lose.
  - A slightly disappointing gig must never erase months of progress.
- **GigSim must answer career questions:**
  - Can a mediocre but persistent band get huge through repetition alone?
  - Can an excellent but inaccessible band build a devoted niche?
  - Can one unusually strong song change a career?
  - Does the same band get different outcomes in different saves?
  - Can an eclectic band succeed?
  - Does changing venues help a struggling band find its audience?
  - Does musical identity emerge from the repertoire?
- **Gigs alone should have a ceiling.** Releases, radio, promotion and word of mouth (S2+) are the big growth levers. A single taking off should let you fill a 400-cap room three months later. So: don't perfect long-term growth rates until releases exist; only make sure early growth works and the live-only ceiling is real.

## Vision on the hybrid model, 2026-12-14 (ChatGPT via Yaniv)
- **Reference songs cover a scene's branches.** For example, indie covers slacker rock, jangle pop, shoegaze, noise rock, indie folk, post-punk, art rock and lo-fi.
  - A song fits a scene by strongly resembling **one branch**, never an average of all of them. In the maths, that means nearest-branch (soft-max) similarity, not the mean.
  - The song titles given were examples only (Yaniv).
- **Compatibility is not appeal.** Compatibility asks "is this potentially the right audience?". Resonance asks "does this song connect?". Then familiarity and performance, and only then the actual reception. Conforming to a style must not be the best strategy.
- **Eclectic bands must be viable:**
  - A, conventional: finds an audience easily.
  - B, diverse with a recognizable character: slower, but distinctive and with broader appeal.
  - C, incoherent: struggles to set expectations, though single songs can still work.
  - Neither conformity nor diversity is rewarded automatically.
- **Standout songs matter.** One extraordinary song can be why someone follows the band. Add a modest standout-song effect to fan conversion, so a simple average doesn't dilute it.
- **Success test:** interesting careers emerge without being scripted. Examples:
  - a competent band with no signature song;
  - a difficult band with a loyal cult;
  - a one-hit band;
  - success with an audience the band wasn't aiming for;
  - artistic evolution that shifts the following;
  - the same songs producing different histories.

## Simulation isn't a punishment (Yaniv, 2026-12-15)
- Every gig needs at least **2 songs played for real** (`resolution.minManualSlots`, enforced in PlayGig). The rest may be simulated, especially as sets get longer. Nobody should have to play 20 songs a gig.
- So "2 played, the rest simulated" doing as well as playing everything is intended (GigSim scenario 2), not a flaw. Playing for real matters through mastery, debuts and FC-tier execution, not through a penalty on simulating.

## Vision on the GigSim results, 2026-12-15 (ChatGPT via Yaniv)
- **No reward for playing more songs yourself.** No money, growth or reputation for it. The same result manual or simulated gives the same crowd reaction (already true in Reception). Manual play pays off through mastery, performance history, exceptional nights and the fun of playing.
  - Minimum manual songs: ChatGPT said 1, Yaniv said 2. It is **2** (Yaniv's call) and tunable (`resolution.minManualSlots`).
- **Balance on real playing time, not career months.** 60 gigs is 8–20 hours of play. Illustrative targets for a successful band:
  - first encouraging response: gigs 1–3;
  - noticeable local following: gigs 4–8;
  - first small sell-out: gigs 8–15;
  - bigger clubs: gigs 15–25;
  - established local underground act: gigs 25–40.
  - **Tempered by the follow-up:** don't overbalance an incomplete economy. **S1 goal:** rewarding first gigs, a modest local following, and musical choices that matter. **S2 (singles)** is where career pace gets balanced. Releases create the feedback loop (single → attendance → new listeners → next single). Careers should be uneven: slow stretches, breakthroughs, releases that disappoint.
- **The live-only ceiling must emerge from declining exposure**, never a fan cap:
  - early gigs reach new people;
  - later gigs mostly reach people who already know you;
  - releases, promotion, festivals and touring bring new audiences.
- **No band-character/coherence score.** Diversity plays out through what existing fans expect, how much variety they enjoy, whether new songs connect, and whether different material reaches new listeners. A varied identity (Ween, the Beatles, the Clash, Talking Heads) emerges from history.
- **Short sets** are judged on the share of booked time played, not the song count. Three long prog songs filling 35 minutes is a full set.
- **GigSim player-time benchmarks:**
  - manual songs performed;
  - estimated play hours;
  - gigs until the first meaningful achievement;
  - how often new opportunities appear;
  - how many gigs pass with nothing interesting happening.

## It must feel limitless (Yaniv, 2026-12-15)
- The big long-term challenge: the career must never feel like replaying the same things. There must be lots of different texts, never the same line over and over, and a feeling that you can do anything.
- Implications to design for (not built yet):
  - text built from facts specific to this career (song names, the scene, this venue's history with you, streaks, firsts, comparisons with last time) rather than one fixed template per situation;
  - many fragments per situation, plus a memory of recently used lines so they don't repeat soon;
  - one-off events that only happen once in a career.

## Built 2026-12-15 (Claude), all in the Sim with tests (180 passing)
- **Hybrid scene model**: branches + reference songs, soft trait objections, genre nudge (`World/Taste.cs`). Readable draft for audit: `reports/scenes-for-review.md`.
- **Compatibility is not appeal** (`reception.fitKnee` 0.45): positive fit saturates, so conforming harder adds less. Resonance is wider: ±0.06 for 70% of songs, ±0.18 for 25%, ±0.35 for 5%.
- **Standout song** (`resolution.standoutWeight` 0.35): conversion uses mean + 0.35 × (best song − mean).
- **Short sets** convert in proportion to the booked minutes actually played, not the song count.
- **Repeat crowds**: each venue has a catchment (regulars × `catchmentFactor` 8) per scene. People who have already seen you there don't convert again, and 3% turn over each week. This is the gigs-only ceiling, which emerges from exhausted opportunities and is never a fan cap.
- **Live reputation**: 3 bad or cut-short gigs in the last 5 damage it for 60 days. Every venue wants 10% more of its capacity, locals come at 75%, there's a new booking refusal ("we've heard your last few gigs haven't gone well"), and one inbox message. One bad gig never triggers it.
- **Minimum 2 manual songs** a gig (`resolution.minManualSlots`).

## Vision follow-ups, 2026-12-15 (ChatGPT via Yaniv)
- ChatGPT will audit `reports/scenes-for-review.md`:
  - references should cover distinct directions, not just the most famous songs;
  - branches can overlap between scenes (post-punk for indie, rock and punk);
  - objections stay soft, so crossover is always possible;
  - judge the model on non-reference songs;
  - lower ratings may change relative distances, not just shift them.
- **Every scene needs a credible venue ladder** in london.json. Pop, metal and prog bands are short of suitable venues, and prog shouldn't have to become accessible because a venue is missing.
- **Career-aware reports** reveal relationships between events: "six months ago you played here to 28 people; tonight it sold out". The more the game remembers, the less it needs scripted content.
- **Eclectic bands:** don't judge incoherence. A random mix doing badly everywhere isn't the goal; audiences should come to expect a band's eclecticism (needs the audience-expectation system, later).
- **Move to S2 (singles) soon.** Before that, check:
  - every scene is viable;
  - songs produce distinguishable reactions;
  - exceptional songs stand out;
  - there are no obvious exploits;
  - saves diverge;
  - the first few hours are fun.
- **Economy, later (Yaniv):** music videos, hiring producers to boost a song, merch, radio promotion. Money management becomes a real system once releases exist.

## More exposure sources are coming (Yaniv, 2026-12-15)
- Festivals, opening/support slots and showcases are planned on top of singles, EPs and albums. In the model they are **exposure**: each puts the band in front of a fresh pool of people who have never seen it (new faces), the same lever singles use. So the gigs-only ceiling (repeat crowds at your own venues) is deliberately left untuned.
- ChatGPT (2026-12-15): early-growth pass approved, but **no special first-20-gigs bonus**. Conversion is made more responsive to memorable nights instead (`resolution.conversionCurve`, a reaction → share table). A first small sell-out in gigs 8–15 is a plausible outcome for a successful band, not a guarantee. Venue gaps are fixed in the venue list, never through growth numbers. Next: the native playable build and S2 singles. "The next thing I really want is to actually play this game." (Yaniv via ChatGPT)
- ChatGPT asked to confirm the manual minimum (it recalls 1; Yaniv set 2 on 2026-12-15). Still 2 until Yaniv says otherwise.

## S2 starts (2026-12-15)

- ChatGPT: start S2 now, in the standalone Sim. Recording and releasing is the core; extend GigSim into a CareerSim (five years, many saves) as the balancing tool. No elaborate UI or secondary mechanics before the laptop.
- Yaniv: **finances can come a bit later.** S2 is singles, the songs and the audience side first.
- The early-growth tuning pass carries on in the background (report: `reports/gigsim-2026-12-15b.md`).

### S2 grilling, round 1 (Yaniv + ChatGPT, 2026-12-15)

- **Singles only in S2.** Yaniv loves albums, but singles first, one step at a time. Albums, EPs, labels, critics and commercial versus artistic reputation are S3+.
- **Song, recording and release are three separate things.** One recording can later appear on a single, an album and a compilation without becoming three songs.
- **Money:** fixed placeholder prices for recording and promotion, paid from gig funds. The first single must be affordable early, not after 20 gigs.
- **Recording quality = performance quality + production quality.** S2 has performance (a manual take, or simulated from your own results and capped at your best) plus one fixed studio level. Producer, budget and how well the production suits the song come later. **Keep the differences modest:** an FC take must never be the difference between a flop and a hit.
- **Mastery is required; a live debut is not.** Two kinds of single:
  - road-tested: played live, so there's some evidence of audience appeal;
  - previously unheard: a creative gamble. The payoff is playing a song live for the first time after it has already caught on as a recording.
- **Live resonance and recorded resonance are separate hidden modifiers,** correlated but not equal. Some songs are great live and weak as singles, and the reverse. A strong live reception is evidence, never a guarantee.
- **Weekly listens** (plus new fans and the reception in words). Every released song keeps a permanent page with its weekly listens over time. Singles should take different shapes: an instant peak, a slow grower, a second life months or years later.
- **Timing:** recording takes 2 days, and the release comes at least 14 days later. Placeholders. Gigs and booking carry on while a release is being prepared.
- **CareerSim** is part of S2. It compares release strategies across many seeds, not only scenes, and reports both average and exceptional careers. Strategies: live-only; a single every 3 months; one heavily promoted single; frequent singles with little promotion; releasing a live favourite; releasing an untested song; niche singles; accessible crossover singles.
- **Mastery gates the record (Yaniv, 2026-12-15).** A song must be mastered before it can go on a record. Live play isn't needed.
  - Already mastered (through rehearsal or gigs): it can be recorded without being played; the take is simulated from the band's own results and capped at its best.
  - Not mastered: the band plays it for real first, in rehearsal or as studio takes. Studio takes earn mastery points the same way rehearsal plays do, and the recording is made once the song is mastered.

### S2 grilling, round 2 (approved by ChatGPT and Yaniv, 2026-12-15, with changes)

- **Word of mouth** as proposed. Weekly listeners who like the single bring in new listeners; if more come in than drop away, it grows. Promotion only buys early reach, fading over about 4 weeks, and can't make anyone like a song.
- **Promotion is not limited to the band's own scenes.** Its reach splits three ways, in hidden proportions handled automatically in S2:
  - the existing following;
  - new listeners who'd likely enjoy *this song* (by the song's fit per scene);
  - general exposure outside the band's musical world.
  So promotion reflects both who the band is and what the song sounds like, which lets a band cross over.
- **Listens are not listeners.** Kept apart internally: new listeners (people discovering the song), returning listeners, total listens, new fans, and attachment (how much listeners care about this song). Only new listeners count as exposure and can become fans, once. Repeat listens never create new fans or fresh word of mouth.
- **Sparks are exposure, not hits.** A spark (playlist, DJ, radio show, blog) brings a burst of new listeners; what follows depends on whether they connect: a breakthrough, a brief spike, a small lasting core of devoted fans, or a crossover into another scene. Repeat sparks for the same song get less and less likely, and spark frequency is calibrated over long careers so that releasing many singles isn't buying lottery tickets.
- **Catalogue:** old releases fade to residual interest and can be revived (new fans finding the back catalogue, live favourites, late sparks). Some releases stay genuinely obscure. The floor is residual interest, never a guarantee.
- **Five shapes must emerge from the rules, never as song categories:** instant hit, slow grower, unexpected breakthrough, cult favourite, commercial flop. Success isn't just peak: 800 weekly listens for years can be worth more than a brief 5,000.
- **B-side** kept. A successful B-side can later get its own promotion as the main song without being recorded again.
- **Live/recorded resonance correlation 0.5,** provisional. Later, attributes may weigh differently live and recorded (energy and sing-along more live; intimacy, atmosphere, lyrics and catchiness more on record), never as a universal rule.
- **Soft attention share** between recent singles; fans and listeners as proposed in Q4/Q5; placeholder prices (recording £400, promotion £150 / £600).
- **No guaranteed return** on recording or promotion. An expensive single can flop, a cheap one can be the biggest hit, a difficult song can build a loyal niche, a live favourite can fail on record. Choosing a single is an artistic decision, not an optimisation.
- **CareerSim** must show each shape (flop, cult favourite, instant hit, slow grower, breakthrough, catalogue rediscovery) across seeds.

### S2 grilling, round 3 (Yaniv, 2026-12-15)

- Approved: release fans split ~15% London / the rest elsewhere (gig fans stay London); a worldwide listener size per scene (pop largest, prog/metal smallest, tuned with CareerSim); the inbox gets a release-week report and then only events, weekly numbers live on the song page; the S2 spec order and the out-of-scope list.
- **Yaniv's addition: what you do with a song after release matters.**
  - Playing a released song live, and playing it a lot, pushes it.
  - Your decisions push it too: recording a music video, promoting it, and choosing which songs to pitch to radio stations.
  - Radio decides for itself: it can ignore a pitched song, and it can play songs you never pitched. Pitching gives a song its chance, nothing more.

### S2 grilling, round 4 (Yaniv, 2026-12-15)

- Approved: playing a released song live pushes it (new listeners from the crowd, more attachment, diminishing at the same venues, revives old releases); promotion as separate per-song actions at any time (campaign small/big, radio pitch, music video with a slow long fade), fixed placeholder prices; one radio station per scene that adds and drops songs on its own judgement (a pitch raises the chance a lot, unpitched songs rarely get picked); inbox lines only for real events.
- **Yaniv: every song has a popularity rating** on its repertoire and discography pages. It rises from live play, airplay, streams and promotion, but **not as points** ("played X times + 3 radio plays = X points"). It follows its own trajectory: it comes from how many people know the song and how much they care, so it can climb, plateau, fade and come back.

### Gig venues look like the place (Yaniv, 2026-12-15)

- YARG has 3D venues: a default one, downloadable ones from its online content, and community `.yarground` files. Their metadata is only name, author, description and preview, with no size or type.
- Yaniv: download a big variety. **A metal club and a folk club should look different,** not like one generic small venue; some downloads may even resemble real venues.
- So each gig loads a YARG venue picked by our data, most specific first: the named venue (a look-alike for The Lexington, Brixton...), then its size tier + main scene (metal club, folk room, punk pub, indie club, theatre, arena...), then its size tier, then the player's normal rotation. Ticket T37 (laptop).

### Roadmap ideas (Yaniv, 2026-12-15, for later, not S2)

- **Random events, good and bad.** A song shared by a celebrity or a real musician, used in a TV show, an offer to open for a real band. Real names (bands, musicians, TV shows) are welcome. Some events are bad.
  - They'd be the same kind of thing as S2 sparks (exposure, never guaranteed success), with named sources and their own words.
- **Touring beyond London (Yaniv):** a European / international tour comes soon after albums. S2 already prepares it: fans won by releases are kept per scene as "elsewhere", so a tour has an audience to draw on from day one. Needs other cities (venues, scene sizes), then a tour as a run of gigs.
- Rough order: S2 singles, S3 EPs and albums, then other cities and touring.

### CareerSim review (ChatGPT, 2026-12-15)

- **The mockup numbers were illustrative, not targets.** 7,000 London fans after five years of weekly gigs and ~20 singles isn't necessarily too much, nor is a very successful single at 150,000 weekly listens. Don't suppress exciting outcomes to match mockups. Tune against career meaning: the venues a band can fill, how many releases break through, how many bands stay obscure, how hard a national following is, how exceptional a big success feels.
- **Report outcome distributions,** not only medians: e.g. remained obscure / modest following / niche success / major breakthrough / exceptional, per strategy and scene. The outliers are the excitement: obscure songs can occasionally become a phenomenon, and a devoted underground following can be a band's greatest achievement.
- **Verify:** fan conversion deduplicated across the whole catalogue (a fan from single 1 hearing single 2 is a new listener, never a new fan); the frequent strategy handles running out of songs; a heavily promoted single can flop; a strong niche song can keep a long following without going mainstream.
- **Remember CareerSim's band is unusually disciplined** (40 mastered songs, weekly gigs, biggest venues, fixed strategy, five years non-stop). Add less optimised strategies: underground, inconsistent, reinvention, one-hit follow-up; album-oriented with S3.
- **Radio should become a relationship** (later): stations with memory and character that ignore early singles, pick up one with organic momentum, keep playing it for months, take interest in the next release because of the last, or reject a change of direction. Keep the data shape ready for it (per-station history per band); S2 has per-station airplay records only.

### Vision answers (ChatGPT + Yaniv, 2026-12-15)

- **(b): leave attendance as it is.** Evaluate progression once singles are integrated; don't optimise the live-only career further in isolation.
- **Check that execution isn't outweighing musical choice:** 93% vs 97% now changes careers a lot. A player should feel comfortable choosing ambitious, difficult material. (Analysis running: `reports/execution-vs-choice-2026-12-15.md`.)
- **Metal: fix venue coverage before any global growth change.** Done 2026-12-15 in `cities/london.json` (49 venues): the dedicated metal venues now book mostly metal crowds (The Black Heart, The Underworld, Boston Music Room, The Unicorn, Fiddler's Elbow; The Garage gets a metal share), and three real small heavy-music pubs were added (The Grosvenor, The Fighting Cocks, The Sound Lounge) plus New Cross Inn. Before, a metal band only had two small metal venues, so it played jazz and indie pubs between them. Metal at 97%, policy climb, 40 gigs: first sell-out 1–2/10 seeds → 10/10 (median gig 33), fans 179 → 273, now level with rock.
- **Keep three things distinct:** song recognition (does this crowd know it), current popularity (how many care now) and devoted fan attachment (how much the fans care about this song).
- Next balancing pass only after the combined CareerSim results (singles + live play together).

### Accuracy and career success (ChatGPT, 2026-12-15)

- Metal fixed through world data, not rules: the right way. Scenes progressing at different speeds is fine.
- **Accuracy must not decide careers.** Lean: reduce accuracy's influence on reception, perhaps with a modest chart-difficulty adjustment (ratings are inconsistent). Accuracy already drives mastery.
  - FC exceptional; 95–99% excellent; 90–94% a respectable professional show; 80–89% somewhat rough; below 80% increasingly noticeable problems; a fail genuinely damaging.
  - 93% vs 97% noticeable, never the difference between success and failure.
  - **No sharp thresholds:** 94.9% must not get a clearly worse reception than 95.1%. A smooth curve.
- **The test:** Band A (safe rock, 98%, conventional, decent songs) vs Band B (ambitious distinctive alternative rock, 91%, several exceptional songs). B must be able to have the more successful career. "If Band A consistently wins because of its accuracy, we've built a rhythm-game progression system rather than a music-industry simulation."
- **The story to validate:** a song's lukewarm live debut, released anyway, becomes an unexpected hit, and six months later the crowd at that venue sings it back.
- **Hold further design changes until the combined CareerSim results.** The systems are interconnected now; tuning one in isolation can do harm.

## S3 albums grilling (started 2026-12-15)

### Round 1 (Yaniv)
- **EPs and albums together** in S3 (EP 3–6 tracks, album ~8–14); compilations, live albums, deluxe later.
- **Making one:** every track mastered; an album project collects recordings over several sessions, ~1 studio day per track, around gigs; released singles go on the album without re-recording.
- **Two layers:** each track keeps its own S2 life; the album has its own listeners (whole-record plays, slower but more devoted fans). Album pull from its best tracks, strength all the way through, and identity (not genre purity; eclectic can be a strong identity).
- **Yaniv: album identity is derived from the songs,** with extra weight on the opener, the singles and the closer. A record full of sad or emotional songs is received as a sad album: not a bad thing, just what it is. Albums have a name and artwork.
- **Reviews and artistic reputation** in S3, separate from sales.
- **Eras:** each album defines the band's sound at the time; **fans react to the sound** (embrace, drift, new scenes arrive).
- **Out of S3:** labels (S4); money stays fixed placeholder prices.

### Round 1 refinements (ChatGPT, approved, 2026-12-15)
- **Formats are guidelines:** single 1–2 tracks / 3–12 min, EP 3–6 / 12–30 min, album 8–14 / 30–65 min. Five long prog pieces is an album; 16 two-minute punk songs is an album. The player picks the format, validated on duration and count together.
- **Album projects stay editable until finalised:** add/remove tracks, reorder, replace a take, record more than ends up on it, keep unused recordings for later singles/B-sides/albums, release advance singles while it's still in development (and rethink the album after one).
- **Whole-album appeal is distinct from its tracks' commercial appeal.** Four legitimate outcomes: the debut (two huge singles, little interest in the rest), the cult classic (no hits, loved as a whole), the breakthrough (hits + album + acclaim), the difficult follow-up (commercial disappointment, a new generation of devoted fans). An album without an obvious single can be a masterpiece.
- **No automatic "filler":** songs have no inherent quality; a less catchy or less popular track (interludes, quiet tracks, experiments, long instrumentals) can matter a lot to the whole. Album reception is not an average of its tracks' commercial potential.
- **Sequencing matters for albums, modestly:** openers and closers, contrast in energy and mood, development, long similar stretches, climaxes, immediate vs demanding balance. No invisible formula to satisfy.
- **A hidden, save-specific album resonance** besides each track's recorded resonance.
- **Critics have tastes, like audiences:** independent press (distinctiveness, identity), mainstream press (songwriting, impact, accessibility), underground publications (commitment to their culture), prog press (ambition, composition, musicianship), singer-songwriter press (lyrics, emotion), retrospective critics (longevity, influence, development). Tendencies, not formulas. **Complexity and experimentalism must never automatically win:** a great punk, pop or folk record can get exceptional reviews. Publications disagree sometimes. Retrospective reassessment: a commercial disappointment can become the band's defining achievement years later.
- **Eras across all 22 attributes,** not genre or scene: two indie albums can be very different directions.
- **Public identity evolves gradually,** from releases, how they did, and what's played live. A failed experiment barely moves it; a successful one can redefine the band.
- **Fans don't automatically dislike change;** some love unpredictability.
- **Song / recording / release stay separate,** so nothing is counted twice across releases.
- Goal: after ten fictional years you can rank your own discography. "The game should give you a history worth being nostalgic about."

### Accuracy fix: approved, applied after the combined results (Yaniv, 2026-12-15)
- Smooth execution curve `[[0.70,-0.15],[0.80,-0.07],[0.90,0.01],[0.95,0.05],[1.00,0.09]]` (−0.15 below 70%), FC a separate +0.12, rough/slowed −0.25; `reception.fitKnee` 0.45 → 0.65. Report: `reports/execution-vs-choice-2026-12-15.md` (Band B beats Band A 32/40 vs 10/40 today).
- Apply once the combined CareerSim results are in, then re-run CareerSim with it.
- Later: a modest chart-difficulty touch from YARG's per-instrument intensity, and a cut below Expert (closes the Easy-FC exploit).

### S3 round 2 (ChatGPT, approved by Yaniv, 2026-12-15)
- Execution fix approved (apply after the combined results). **Difficulty adjustment stays modest:** chart tiers are unreliable across customs; never penalise a player for choosing a difficulty that suits them.
- **An album's profile keeps averages, variation and sequential development** per attribute. Ten medium songs ≠ five quiet + five explosive ≠ a build from quiet to overwhelming. Use all three for descriptions, reviews and reactions.
- **Be conservative with coherence and sequencing.** Contrast is not incompatibility (Something in the Way, Within You Without You, The Battle of Evermore, the White Album, OK Computer); sustained sameness is not boring (shoegaze, ambient, doom, singer-songwriter). **Neither variety nor uniformity is rewarded automatically.**
- **Critics have persistent editorial identities and a history with the band** (one that championed you early may sour when you go commercial; another may finally discover you). **Critical attention** (how many cover you) is separate from **critical acclaim**; being reviewed at all is a sign of relevance.
- **Retrospective acclaim must not depend on later commercial success.** It comes from sustained listening, devoted fan attachment, rediscovery, critical reconsideration and how the album relates to the band's later artistic development. An obscure band's overlooked masterpiece can stay its most acclaimed record.
- **Three identities:** current artistic direction (what the band makes now; changes at once), public identity (what most people associate with the band; catches up slowly), historical identity (the eras). Players being frustrated that people still know them for ten-year-old material is a good story.
- **Appetite for new material and tolerance of stylistic change are separate.** A fan can want new songs that sound exactly like the last album.
- **Later album tracks can become surprise favourites** despite less first exposure ("track nine becoming the most loved song on the record").
- Approved: advance and later singles, album campaigns, unequal track exposure, permanent unused recordings, custom artwork, a modest pull toward recent material live, album resonance, publications with tastes, artistic reputation independent of sales.
- **Overriding rule:** "The simulation shouldn't become a machine that tells us how to make a good record. It should be a machine that tells us what happened after we made the record we wanted to make." Album-level effects modest; no objectively correct answers.

### S3 round 3 notes (Yaniv, 2026-12-15)
- **Sequencing is important.** There's no correct order, but **a strong opener matters**: more than the small opener/closer effect first proposed.
- **Publications of many kinds:** different types of publications and critics, with different personalities, preferences and genres (not one generic press).
- **No ranking feature (Yaniv):** "rank your discography" meant the emotional experience of loving some songs and records more than others, not a rating screen. Dropped.
- **Each album should feel like a character:** its own sound in words, its era, its press, its life story (release, singles, reviews, the songs people took to, how it's seen years later). The album page tells that story.

### S3 round 3: approved with refinements (ChatGPT + Yaniv, 2026-12-15). Design closed; no further rounds.
- **Q1:** album shape is taste, not quality. **Album resonance must not dominate:** it adds uncertainty and occasional surprises, never makes track choice irrelevant. **Samplers vs committed listeners:** people sampling an album may stop early (the opener decides how many continue); committed whole-album listeners hear every track.
- **Q2–Q3:** publications with persistent identities and a history with the band; a publication championing you before anyone else is a memorable part of the band's story. **An obscure debut can get no reviews at all;** attention is earned.
- **Q4:** 3/5/10 years are internal reassessment checkpoints, **not guaranteed articles:** something is written only when there's a story (no mechanical anniversary stream). **Opinion moves both ways:** acclaim can fade, a neglected record can become a classic.
- **Q5:** **one unusual release doesn't start an era** (an experimental B-side, a Christmas single, an acoustic EP). Temporary departure vs sustained change; eras emerge from the body of work. Renaming eras approved.
- **Q6:** **fans can be won back:** someone who left after album three can return with album five. Fan relationships are never irreversible.
- **Q7:** CareerSim must show each approach can succeed, none with an inherent artistic advantage (audiences, commercial potential and reception differ): short straightforward punk album; long ambitious prog album; very eclectic double album; consistent atmospheric shoegaze album; commercial singles-led album; intimate album with no obvious singles; radical reinvention.
- Q8 (ranking screen) dropped; albums feel like characters instead.

### S3: picking album tracks (Yaniv, 2026-12-15)
- **Free choice stays.** The player can make whatever album they want.
- **A suggestion helper.** Once a few tracks are chosen, the game suggests songs from the library that would fit what's there so far (sound, mood, scene). It's a list the player can ignore. It never ranks the songs already chosen, so it doesn't break the "no ranking feature" ruling.
- **At most 3 songs by the same original artist on one album.** A real artist wouldn't put more than three of one artist's songs on a record. The cap is tunable (default 3), and a 4th song is refused with a plain message.
- **No weak-track penalty (Yaniv, 2026-12-15).** A weaker track never pulls an album's appeal down. It gets fewer listeners of its own, samplers may stop before it, and a review may mention it. (This replaces the spec's "belonging" softening.)

### Combined CareerSim review (ChatGPT + Yaniv, 2026-12-15)
- **Frequent singles (4x the total fans of quarterly): investigate, don't add new mechanics yet.** Shared recording luck is REJECTED as the fix: it reduces the independence of each gamble, not the expected return, and it makes whole saves lucky or unlucky. Check first whether the existing attention sharing is strong enough (listeners' limited time for one band, a new single taking attention from one still growing, radio and press still busy with the previous release), and wait for the player-time benchmark: 117 songs is a lot of real playing.
- **B-sides: much less initial exposure, same potential.** Never lower a B-side's appeal or resonance. Word of mouth alone can still carry one occasionally; no spark required. Target: a rare story, not 41% of careers.
- **Records vs gigs: as is.** Live-only bands can become big locally; records reach people you never played for. This matters once touring exists.
- **Scene audience tendencies, kept separate:** conversion (how easily listeners become fans), devotion (how attached fans get), retention (how long they stay), live commitment (how likely they come to gigs), stylistic tolerance (how they take change). Punk and metal can have high devotion and live commitment without higher conversion. These are tendencies to test, not truths about fans and not compensation for small scenes. Smaller, committed audiences should give a different career, not a worse one.
- **Word of mouth stays 1.55 for now.** Re-test its sensitivity once albums and touring add exposure, so new sources don't push too many songs into self-sustaining growth.
- **Ordinary milestones can be common; extraordinary stories need extraordinary circumstances.** A quiet response to an unfamiliar song is not a rejection. The redemption story ("they doubted it, now they sing it back") needs an actively bad debut.
- **One big single: no change.** The rare case where it works (the band stuck in the shadow of its one hit) is a story worth keeping.
- **Order:** player-time benchmark, then the approved accuracy fix, then rerun CareerSim. No broad balancing pass before S3.

### Full CareerSim report review (ChatGPT, 2026-12-15)
- **Keep the overall listening scale.** Peak weekly listens: median 2.5k, 90th percentile 16k, 99th 162k; 5% over 25k, 1.5% over 100k.
- **Recorded resonance may dominate musical choice: the biggest open S2 question.** Test a modest reduction in its spread (never shared band luck). The key experiment: with ten mastered songs, how much does an intelligent pick (best fit, live favourite, accessible, unconventional) beat a random one across many seeds? Not predictable, but choice must matter.
- **B-sides:** a modest exposure cut only; first split the 41% by how many B-sides a band released and check resonance and word of mouth.
- **Promotion benchmark:** a big campaign on a strong, a random and a poor-fitting song, with an unpromoted control, plus one heavily promoted single a year.
- **Outcome labels:** eventually report live stature, recording success and audience size separately (the buckets mix them).
- **Testing:** all seven scenes, many more seeds for rare events. CareerSim simulates competent, productive bands, so a generous outcome spread is expected.
- **Mrs. Robinson case:** live reactions must not reliably predict hit singles.
- S3 albums: proceed.
- **"Caught on" = popularity 60, about 1,000 people engaged right now (approved provisionally).** Popularity is current interest, never cumulative exposure. **Three kinds of song recognition, kept separate:** fan favourite (strong attachment relative to the band's own following, so a small punk band's song with 300 devoted listeners counts), caught on (60), breakthrough (a big expansion beyond the band's established audience).
- **Artist cap is for suggestions only (Yaniv, 2026-12-15, replacing the earlier ruling).** The player can put any songs on an album, even a whole Beatles record track by track. The cap of 3 per original artist only shapes track suggestions (`album.enforceArtistCap` = false, kept as a switch).

### Recording screens answers (Yaniv + ChatGPT, 2026-12-15)
- **Studio:** today and tomorrow. A booked gig is never overwritten; the game says when the band is next free. The same applies to album sessions.
- **Releases on Fridays,** from the first Friday after the 14 days. Fridays should feel like an event, especially before an album.
- **Moving or cancelling a release:** free until 7 days before, then locked. The recording stays, booked promotion moves with it, and there are no fees.
- **Popularity words approved.** Standing among fans is a separate measure (well liked, fan favourite, emerging favourite, beloved classic, divisive). Later: keep each song's peak popularity, so a faded hit reads differently from a song that was always obscure.
- **Usual take vs your take:** playing should never leave you worse off. The band's usual take is generated BEFORE the manual session and stays fixed (no rerolling); the player picks either.
- **Sung back per song:** each song keeps its own history (first sung back, how often) as a small biography. The inbox milestone fires once per career, plus rare remarkable cases (e.g. an overlooked album track sung back for the first time years later); ordinary sing-alongs are only logged.
- **Rated-songs playlist:** built in the game from YARG's own playlists. It updates on every library scan and after each ratings import, includes every rated song whether or not a band adopted it, and leaves the rest of the library untouched.

### Yaniv's V2 songs rated (2026-12-15)
- 445 songs he upgraded to V2, rated by ChatGPT, added as `replies/yaniv-v2-songs-2026-12-15.csv` (kind "v2 upgrade (Yaniv)"). 114 aren't in the July library cache; they use artist + title keys, which the game already matches. With batch 08 that makes 997 rated songs.
- Yaniv's fix: Andrew Bird "Are You Serious" catchiness 5 → 8 (overrides.csv). He doesn't agree with every rating ("if it was a real game, I would not agree either"); ratings are a starting point.
- **Artist variety where the game picks for you.** The rated pool is lopsided (Springsteen 28, Neil Young 13, Randy Newman 12...). Keep every rating; limit by artist only where the game chooses songs on the player's behalf: a new band's starting songs, suggestions (songs to learn, album tracks) and CareerSim's adopted songs. The player can still pick anything themselves.
- **Studio sessions get their own look (Yaniv, 2026-12-15):** the "Guitar Hero World Tour - Recording Studio" venue from Nexus Mods loads for recording sessions (singles and album tracks) when installed. Nexus has only 6 YARG items; Electrodrome is a race track, not a club, and Moe's Tavern is at best a jokey stand-in for the smallest pubs.

### Random events, round 1 (ChatGPT via Yaniv, 2026-12-15)
- **Goal:** "a world that occasionally interferes with your plans, surprises you, presents opportunities and develops its own history with your band." Each save gets its own anecdotes; the next career tells a different story. Not everything is a reward, a punishment or a decision: sometimes something interesting simply happens.
- **Twelve content areas** (an event can be in several): live opportunities, music industry, media and culture, fans and communities, recording and catalogue, artistic challenges, reputation and controversy, geography, relationships, setbacks, strange and amusing, legacy. ChatGPT's message holds ~100 example events: band-career/vision/events-ideas-2026-12-15.md (to save).
- **Stories, not one-offs:** events can have follow-ups years later (the radio champion, the overlooked song). Never scripted chains that must complete; each step only makes later steps possible. Some people recur (the promoter, the DJ, the early critic).
- **Three formats:** news (~60%), opportunity: accept, decline or ignore (~25%), decision with real consequences (~15%). Targets, not enforced. Declining is harmless.
- **Playable special gigs:** support slots, festival discovery stages, acoustic sessions, secret shows, unusual venues; each with its own set length and audience expectations. Choosing what to play is the real decision.
- **Variety:** archetype, context, subject, source, magnitude, outcome, history. Per-save cooldowns by archetype (a different musician sharing a different song is the same archetype), one-time events, career-stage eligibility, deliberate scarcity. Optional cross-save memory favouring unseen rare archetypes, kept apart from the simulation and off in CareerSim.
- **Frequency bands, not a global timer:** small details every few weeks once there's activity; meaningful developments every 4–8 weeks; major events every 6–18 months; extraordinary ones maybe never. Busy periods can be busy, dormant bands quiet. Limit unsolicited random events; group minor notices.
- **Three sources:** simulation-driven (reports what really happened), conditional random (opportunities made possible by the band's situation), world-building (personality without stats). **One exposure system:** events describe and extend the existing sparks, never a second random exposure source. A "cult following" message must be backed by real attachment.
- **Real names:** real artists carry properties (musical affinities, stature, suitable event types, taste for experimental vs conventional), and cross-scene links are allowed. Scandals and other negative events are allowed for real artists too (Yaniv, 19 Dec; replaces the earlier positive-or-neutral rule). Real artists can also shrink or split up in a save (Yaniv, 19 Dec). "Your genre" is both: the one your fans are mostly in and one you choose (Yaniv, 19 Dec).
- **Setbacks:** recoverable, fairly rare, never delete recordings, mastery, songs or progress, and never make the rhythm gameplay itself malfunction.
- **Where they show:** inbox, Home, song and album histories, and venue and relationship histories.
- **Content targets:** first version 60–80 archetypes, 150+ variants, 8–12 multi-stage families, 15–25 recurring fictional people, 10–15 rare events. Long term 150–200+ archetypes. Definitions live in JSON (eligibility, weight, cooldown, subjects, consequences, variants, follow-up hooks). A CareerSim extension measures how often each archetype happens and how repetitive careers feel.

### Random events, round 2 (ChatGPT via Yaniv, 2026-12-15)
- **S4, right after albums,** before labels and touring. Legacy events that only need albums (an overlooked debut rediscovered) are in from the start. A rough first mix of 80 archetypes, not a quota: live 12, media 10, fans 12, recording and artistic 10, industry 8, setbacks 8, strange 10, legacy 10. Fans, artistic and strange events get proper attention.
- **Recurring fictional people per save, with personalities:** musical curiosity (conservative to adventurous), risk tolerance, influence (local to industry figure), loyalty, working style (commercial to artist-minded). These shape their offers and the relationship. **They can have careers of their own:** the small DJ gets a national show, the pub promoter starts a festival, the critic moves to a bigger publication, a fictional band you supported becomes big and invites you on tour.
- **Real artists:** start with ~150, several hundred later. Fields: musical affinities, commercial stature, **scene credibility** (separate from stature: a Stephen Malkmus nod reaches fewer people but means a lot to indie fans), event eligibility, career status (active or historical), cross-scene affinities. Unexpected matches are allowed. Their preferences are game fiction, not claims about the real person.
- **Special gigs** use the normal gig rules with their own objectives and expectations: support slot, secret show (deep cuts welcome), radio session (small crowd, recorded exposure), acoustic session (pick intimate songs; no acoustic versions needed), festival (mixed familiarity), album anniversary, curated arts event, record store show. **Event setlist requests** happen occasionally (a presenter asks for an overlooked song you love), and you can refuse.
- **Offer windows vary:** last-minute replacement 1–2 days, radio session 5–7, support 7–14, festival several weeks, anniversary up to months. Conflicts are shown before accepting. Declining is never punished, and a recurring person may ask again later.
- **Conditions are named checks in C#, composable** (AND, OR, NOT), with subject selection, cooldowns, weights and optional conditions that only raise the chance. **Consequences are named, tested operations too** (create an offer, add exposure, schedule a gig, start a relationship, record history). New events need JSON, not new C#.
- **Threads:** active, dormant (never deleted; the promoter from year 1 can return in year 9 running a festival) and completed history. The silence is part of what makes a return mean something.
- **Writing:** situational and outcome variety matter more than wording. Ten different ways a musician becomes interested in you, each with different follow-ups, beat ten phrasings of one.
- **Digest:** small items go into "Around the scene" only when there's something to report. Importance comes from emotional and story weight, not stats: a first fan tattoo or a touching letter gets its own message.
- **Artistic dilemmas, not just accept or decline:** a director wants your experimental B-side but shorter and more accessible; a festival wants your first two albums when you've moved on. No objectively correct answer.
- **Events give forgotten songs a purpose:** record an unreleased live favourite, a stripped-back session, a late-night atmospheric set, bring back a rediscovered album's tracks, a curator wants something experimental, a venue invites you to recreate your first ever setlist.
- **The world changes, not only you:** an early venue closes and you're asked to play its farewell night; a publication folds; a local radio show ends; an independent festival struggles.
- **EventSim is an S4 acceptance test.** Six career types (underground punk, mainstream pop, cult singer-songwriter, experimental prog, veteran rock, eclectic indie newcomers), over 5 AND 15 years. Report the distinct archetypes seen, repeats, unused eligible events, meaningful offers, recurring characters, follow-ups, event-driven fan growth, and how much two careers resemble each other.
- **Events must not dominate the simulation.** Consequences go through existing mechanics: a film placement creates listeners who may or may not like the song; a support slot creates a performance the crowd may or may not like; a good review creates attention, not devotion.
- **Principle:** not every interesting event involves your latest release or biggest hit. The game should remember a song from seven years ago, make people care about records you thought failed, and offer things that are artistically interesting rather than financially optimal. "That's how we make the seventh save as interesting as the first."

### Touring and festivals, round 1 (Yaniv + ChatGPT, 2026-12-15)
- **Order:** S4 events, then S5 the road (cities, tours, festivals).
- **Home city:** chosen when a band is created, London by default. Any city with a full ladder can be home (Tel Aviv included); different starts give different careers. "London fans" becomes "home fans".
- **No city locks.** Venues abroad book you on your draw there (the same booking-by-potential-draw rule).
- **Ways to tour:** one-off away gigs, player-routed tours, **support tours** (join an established artist's itinerary: shorter sets, less money, audiences that aren't yours, exposure in cities you'd never reach; a great one can start a relationship with the headliner), and festival runs. Tour "types" (discovery, album, cult circuit, anniversary, homecoming, experimental, international breakthrough) emerge from how dates are organised, plus event invitations. They aren't menu options.
- **Geography makes stories:** a persistent, modest **geographic affinity** per band, plus song-level and album-level regional followings (your biggest song in Germany can differ from home). Not plain population times scene size. **Audiences can exist outside playable cities** (regions), so adding Tokyo later doesn't invent a following from nothing.
- **Tour planner:** plan the whole route before confirming (no stranded Stockholm date). Suggested routes, conflicts, return trip, estimated money. No hotels, flights, vehicles or expense forms.
- **Touring without repetition:** a reusable tour master setlist, alternate and rotating slots, per-city sets, suggestions from local song popularity, reuse last night's set in one step. **Fatigue comes from overlapping audiences,** not from playing the same songs in different cities. A **tour summary** afterwards: the city that surprised you, the standout song, where the audience grew, whether the tour did what you hoped.
- **Festivals have their own identity:** the crowd chose the festival, not you. Festival identity (audiences), stage (discovery, specialist, main), time slot (afternoon discovery, evening, late night), competing acts, existing awareness, festival history, crowd movement. **The audience comes from the stage and slot, not total attendance.** Progression over years (emerging stage, specialist tent, second stage, main stage) is possible, never guaranteed. **Lineups are visible** (your band in small print next to real artists you love). Each festival keeps a permanent history of your appearances.
- **Reputation at three levels:** local (Berlin), regional (Germany), global. A good Berlin show helps Hamburg a little and Los Angeles hardly at all, so neighbouring cities are natural next steps. **Live reputation is separate from recorded popularity by place:** thousands of New York listeners don't make you a proven live act there.
- **Money:** transport, accommodation and travel days only. Everything shows in the home currency; costs vary by city. **No tiredness penalty** on gameplay or crowd reaction (the calendar is the cost). Paperwork is abstract: some markets need advance planning plus a permit cost that covers several dates. No real visa rules, prices or exchange rates.
- **Losing money on tour can be worth it:** building an audience in a new country is an investment.
- **Touring events** (via the event engine, describing real outcomes): unexpected sell-out, a local favourite song, the promoter who remembers you, a festival replacement while nearby, a tour extension, a local band connection, a foreign radio champion, a venue upgrade, first time overseas (milestone), a difficult market, an emotional homecoming, a festival cult moment, fans returning years later, an overseas signature song.
- **Expandable by data:** a city needs only venue ladders, scenes, audience sizes and affinities, regional links and travel, festivals and seasons, costs and booking patterns, local radio, publications and event sources. Smaller cities should feel different, not just smaller.
- **CareerSim for S5:** test domestic bands, international cult acts, support-tour strategies and festival-led careers separately.
- **The point:** "touring isn't just a way of accumulating more fans. It's a way of discovering what your music has become in the world."
- **Yaniv likes the festival lineup poster:** each festival edition shows a generated, fictional lineup of real artists, with your band in its slot (stage, day, time). It's a screen of its own and a career keepsake, kept in the festival's history.

### Future roadmap (proposed, 2026-12-15)
- ChatGPT proposed S6 to S9 (industry, business, wider world, legacy) and the five biggest open topics. Saved in vision/roadmap-future-2026-12-15.md. **Not agreed yet;** each gets a grilling when its turn comes. Agreed: playtesting on the laptop comes before more design.
- **The US is a full part of the world (Yaniv, 2026-12-15):** a band can start in New York, Los Angeles, Nashville or any US city with a full venue ladder. US cities are drafted the same way (14+ more, iconic closed venues allowed), with US festivals in the same data shape as Europe's.

### World setting per save (Yaniv, 2026-12-15) — superseded 2026-12-21: one timeless world, no starting modes (see "One timeless world" below)
- **Three settings, chosen when a band starts:** **Today** (about 2027; only artists who really perform now, including old acts that still tour; the rest are only influences and references), **a real year** (start in London 1977, Seattle 1991, New York 2001; the artists active then, with the world moving forward roughly as history did; your band's songs from any era are its own songs in the fiction), and **all-time fantasy** (artists from every era, never all at once: a rotating roster per in-game year). Default: Today.
- Every real artist in the list needs **active years**. Festival lineups and events only use artists active in the save's world that year.
- Still open: how the all-time roster rotates (fixed share vs real-feeling arcs with breaks and reunions as events), and whether the year changes scene sizes (proposed: names only for now, era-shaped scenes with the wider world, S8).

### The Musical Universe (ChatGPT via Yaniv, 2026-12-15; refines "World setting per save")
- **Default and first to build: all-time fantasy with partly randomised careers.** Modern infrastructure (streaming, radio, social media, festivals), no real historical year: the calendar is **Year 1, Year 2...** with real months, weekdays and seasons. Led Zeppelin and Radiohead can coexist; nobody explains why.
- **Each save generates its own musical landscape** from a large real-artist database (eventually 800–1,000+): 150–300 active per save, 20–40 major headliners, a rotating pool of emerging acts. Seeded and persistent, never re-rolled daily, so today's emerging artist can turn up again five years later.
- **Artists have a light career state:** emerging, established, major, legendary, inactive, returning. Each year some enter, rise or go quiet. Returns and farewells create openings ("Television are returning to the stage... selected independent artists as support"). This settles how the roster rotates: arcs, not a fixed share.
- **Stature is grounded in reality but not fixed:** real stature is the starting tendency. A rare reversal is a delight; the Beatles as a struggling pub band routinely is not.
- **Festival editions draw their lineups** from the active pool by affinity, stature and availability. Remember where your band sat on earlier posters.
- **Musical trends** change over a career (a garage rock revival, an electronic crossover, an indie folk resurgence...), a different sequence per save. They modestly affect discovery, media attention and opportunities, and never dictate what you play. An old record can become relevant again.
- **Your adopted songs belong to your band in this universe.** The original artists still exist and tour; the game never simulates them releasing those songs. Don't overthink it.
- **Later world options** on the new-band screen: contemporary (grounded in today), era-inspired (a chosen decade dominates, with some crossover), trends evolving or stable, stature grounded / partly random / full alternate history. Not all built at once. This replaces "a real year" with "era-inspired" and keeps Yaniv's three-option idea.
- **Roadmap place:** the roster and artist states arrive with S4 (events name artists) and S5 (festival lineups). Trends belong with the wider world (S8) unless pulled earlier.
- **Real artists exist; their music is abstracted (ChatGPT via Yaniv, 2026-12-15).** Real artists tour, headline, invite you to support, recommend your records, appear in the press, release *unnamed* records, take breaks and return, and build relationships with you. The game **never simulates their songs, albums or discographies** (no Bowie releasing Hunky Dory while you play Life on Mars?). Your band is the only artist with music at song level.
- **A hybrid world:** real artists for festivals, support tours, cultural events and personal encounters; **fictional artists for the detailed commercial side** (charts, competing releases), so they can have full careers, hits, flops and reputations without contradicting history.
- **Musical trends are dropped** as a continuous modifier: they'd push players toward particular music and undercut creative freedom. Scene tastes stay stable. What varies per save: the active artists, festival lineups, which publications and industry people take an interest, exposure opportunities, and **occasional genre revivals as rare events only**.
- The roster is persistent per save, changing yearly. It doesn't track what a real artist is "promoting" or a historical year. "The player should be the protagonist of the only fully simulated musical career."
- **No song ever belongs to two artists (Yaniv's worry, 2026-12-15).** Every song in the game is your band's. Real artists never release named songs, so Bowie can never put out "Life on Mars?" while it's on your record. **Charts list only your band and fictional artists;** real artists never appear on a chart. **An event never links a real artist to a song they originally recorded:** no Bowie praising or covering "your" Life on Mars?. A "cover of your song" event uses a fictional artist, or a real artist who isn't that song's original. The original artist in the song metadata is used only for suggestions, the artist variety rule and this check.

### S5 open questions answered (ChatGPT via Yaniv, 2026-12-15)
- **Q1 Fees and costs by city:** both vary, but separately. Fees don't simply follow costs: New York can pay well and still be hard to afford. Some cities suit independent touring bands; others only make sense once you're established.
- **Q2 Currency:** a fixed rate per currency, everything in the home currency.
- **Q3 Home cities:** any city with venues at every size. **Gaps are character:** a Tel Aviv metal band may have to tour abroad earlier. Every home city offers a viable career, not an identical one (big scene, strong specialist scene, missing mid-size rooms, good transport, isolation).
- **Q4 Closed venues:** bookable in the default world, and actively wanted: the Astoria and the Marquee (London), CBGB and Max's Kansas City (New York), Winterland (San Francisco), the Haçienda (Manchester), Rothschild 12 and The Block (Tel Aviv). Don't list one physical space twice under different names. In time, an iconic-venues database across eras.
- **Q5 Language:** no penalty.
- **Q6 Reputation spreads gradually:** a bad Berlin night mostly hits Berlin; several bad German shows hit Germany; a consistent pattern abroad hits the band-wide live reputation. A bad night is not the same as a reputation for disappointing.
- **Q7 Asking to support:** allowed, including artists far above you, at lower odds. Acceptance comes from musical fit, relative stature, local draw, past relationships, availability and a little luck. Repeated asks to the same artist mustn't become a lottery exploit (cooldown).
- **Q8 Tour aims are optional and personal:** no pass/fail board objective. The summary shows the facts (fans by city, money against the estimate, highlights) and the player judges whether it was worth it.
- **Q9 Regions follow touring circuits and culture, not borders** (Britain and Ireland, Scandinavia, Central Europe, Benelux, Southern Europe, North American Northeast, Midwest, West Coast, South). Spillover uses distance plus regional affinity, not hard boundaries: Copenhagen helps Malmö more than Helsinki.

### S4 open questions answered (ChatGPT via Yaniv, 2026-12-15)
- **Q1 Urgent offers and Continue:** Continue stops only for an offer that would otherwise expire before the player could answer (it closes before Continue's next normal stop). Ordinary news, reviews and fan stories never stop it. The stop is just a stop: the offer can be dismissed at once, no forced decision screen.
- **Q2 Cancelling an accepted special gig:** normal cancellation rules, with consequences that scale with notice (two months ahead is mild, the morning of the show is serious). A recurring promoter or person remembers repeated let-downs and offers less often.
- **Q3-4 Real artists:** start with **400**, more later. Not dominated by the famous: spread across legendary, major international, established alternative, respected cult, specialist and smaller independent artists. A support offer from an obscure artist you love can mean more than one from a huge act you don't care about.
- **Q5 Syncs and media: real and fictional mixed.** Real names make the world tangible (*Black Mirror*, a FIFA soundtrack, a new Wes Anderson film, BBC Radio 6 Music). Never invent a specific real episode or imply a real thing happened. Real and made-up names can turn up in good and bad events alike (Yaniv, 2026-12-21: no protecting real names).
- **Q6 Briefs shift the audience's taste, not objectives.** Acoustic: intimacy and emotion; late-night festival: atmosphere and groove; punk benefit: rawness and energy; record store: the new album; secret fan-club show: deep cuts and overlooked favourites; arts festival: experimental, distinctive material; anniversary: songs from one era. An unconventional set can still work: a quiet song at a punk show doesn't automatically fail.
- **Q7 Credibility = reach and trust.** Reach (Taylor Swift) sets how many hear; trust (Stephen Malkmus) makes people in that scene listen more attentively, share and explore the catalogue. Neither makes anyone love a song: the music still decides.
- **Q8 Residencies have both sides.** Benefits: returning listeners grow attached, a local reputation, a stronger promoter relationship, a place to test unfamiliar material. Limits: repeated material surprises less, few new listeners, saturation, demand can fall. They generate their own events: regulars, recurring requests, a song becoming a local anthem, the final night.
- **Q9 Venue closures, reconsidered:** the world is a timeless fantasy, so real-life closures don't apply. Three possibilities: **temporary closure** (renovation, fictional reasons), a **farewell event** (a historically closed venue occasionally gets a farewell night and then closes for good in that save), **preservation** (iconic venues stay open). Permanent closures extremely rare, especially where a city has few venues of that size; never an arbitrary loss of a favourite venue.
- **Added checks:**
  - **No rerolling by reload:** an event's circumstances (who, which venue, the crowd, its seeded luck) are fixed when it's created and saved. Reloading and replaying changes only what the player's performance changes.
  - **Outstanding offers in one place:** a list of every open opportunity with its deadline, not just inbox messages.
  - **Degrees of specificity:** some events are broad creative openings, some ask for one existing song by name. The specific ones are the most valuable because they show the game knows the band's history; the mix should include plenty of them.
- **Theme:** events, festivals, the cast and the Musical Universe connect. A musician who recommends your debut single invites you to support them three years later; that slot builds your following in another country; ten years on you headline the same festival together.

### Real songs in the music world (Yaniv, 2026-12-15; replaces "real artists' music is abstracted" and "charts list only your band and fictional artists")
- **Why:** the Football Manager feeling: a world that exists without you. Open the charts and find Pulp with a surprise number one, Neil Young's new record getting great reviews, an obscure band suddenly enormous.
- **Two catalogues.** The **player catalogue** is the playable library (what the band adopts). The **world catalogue** is real songs released by real artists in the simulated world. **The whole playable library is excluded from the world catalogue**, not just adopted songs, so no artist ever releases a song you might want.
- **World options per save:** **Protected catalogue (default, build first):** real artists release real songs from outside your library. **Shared musical universe (optional mode, later):** artists can claim library songs you haven't adopted (adopted songs are protected); "The Smiths' new single, *Ask*, enters at number seven" and it's gone for that save. Not the default: it pushes hoarding over creative choice. **Abstract world:** real artists exist, their releases stay unnamed (the earlier ruling, kept as an option).
- **Other artists get light, persistent careers:** active or not, popularity, critical reputation, recent singles and albums, chart history, touring and festival appearances, relationships with your band. Not simulated: sessions, finances, individual fans, every gig. Real stature is the starting point; breakthroughs, disappointments and resurgences differ per save. **No changing trends needed:** the world evolves without its tastes changing.
- **Singles first.** Real albums are harder: a real album title only when none of its tracks is in the player catalogue; otherwise the album stays abstract (no tracklist). Fictional artists can have fully simulated singles and albums.
- **Expanding the library later:** a song released in the save's world before you added its chart stays released. History is kept, never rewritten: that song can't be adopted as original material in that save, but is free in any new career.
- **Deep cuts can be hits (Yaniv, 2026-12-15):** the world catalogue isn't only famous singles. Since the library already holds most of an artist's big songs, the world uses what's left, and in this alternate history an obscure Bowie song can suddenly become a hit. A world song's success comes from the artist's career state and luck in the save, not its real-world fame.
- **Artists claiming songs is a modifier (Yaniv, 2026-12-15):** a save option that can be switched on, never the only way to play. Protected catalogue stays the default.
- **Size:** 2,000-3,000 real world-catalogue songs to start is enough for years of charts, reviews and news.
- **Unchanged:** an event still never links a real artist to a song they originally recorded *in your catalogue* (no Bowie praising your Life on Mars?). A real artist releasing their own world-catalogue song is the point of this ruling.
- **Implementation notes (Claude):** the library exclusion runs **in the game at runtime** against the scanned library (artist|title keys, like song keys), not against a library snapshot, because Claude's copy of the library is out of date. The world catalogue file can be larger than needed. A world release is recorded in the save by song key, and adoption checks it. Charts and the weekly music news belong with the wider world (S8); S4's roster and artist career states are the base they grow on.

### Single choice: first reaction to the balancing results (ChatGPT via Yaniv, 2026-12-15)
- **The live favourite result (77%) is welcome:** playing songs live before recording them gives real information, so gigs have artistic value beyond money and fans.
- **Inclined to approve** the record fit knee 0.65 + LikeMid 0.29 (best fit 64%): judgment matters, with plenty of uncertainty. **Final judgment waits for the full report**, especially the breakthrough and flop distributions.
- **Before approving, show:**
  - Where the 77% comes from: the live/recorded resonance correlation, the existing audience already knowing the song, or both (decompose it).
  - Three single-choice approaches that should all stay valid: **the informed choice** (a live favourite), **the commercial choice** (the most broadly appealing), **the artistic gamble** (something unusual you believe in). The first two give useful advantages without making the third foolish.
  - Whether the 997-song library improves scene compatibility, especially for metal and prog.
- **World catalogue (Yaniv, 2026-12-15):** a database of real songs NOT in the library, with stats, so real artists can release them as singles. It's built by script and must be re-checked against the library as it grows (the drift check), plus a runtime exclusion in the game. First draft in band-career/world-catalogue/.

### Overnight review: rulings (ChatGPT via Yaniv, 2026-12-16)
- **Pushed** the ten overnight commits to the fork's band-career-spike branch. It stays off main until the game is tested on Windows.
- **Record fit approved as the baseline:** `release.fitKnee` 0.65, `release.likeMid` 0.29. Best fit beats the band's median song 64% of the time and is the best of ten only 14%: choosing well matters, but nobody can read hits off the attributes.
- **Live familiarity helps a record's reach, not its appeal.** People who know and love an unreleased song from gigs are especially likely to hear it in its opening weeks and to talk about it (more immediate listeners, more word of mouth). New audiences judge the recording without its live history. A live favourite can still disappoint on record, but starts ahead of an unheard song. This makes road-testing songs vs saving them for an album a real decision. Ticket T78.
- **Folk weaker on real ratings: investigate, don't necessarily rebalance.** Fewer enormous hits is fine for folk. Compare fan retention, album reception and acclaim, catalogue longevity, live attendance relative to audience size, and the share of sustainable careers. Only if folk is poor on all of them is something wrong.
- **Albums:** ChatGPT wants the full tuned album report before answering its five questions, and cares most about whether careers produce meaningfully different **discographies**. Surprise favourites: a non-single becoming a fan favourite is reasonably common; a neglected album track becoming the band's biggest commercial hit is much rarer.
- **No exclusions for real-world controversy.** A private fantasy simulation is not an endorsement. Rammstein, Arcade Fire, Michael Jackson, Marilyn Manson and the other left-outs go back into the artist list. Instead, the player gets an **editable exclusion list in the career settings** (empty by default). Ticket T77.
- **Bones Garage:** an easter egg, as a very small independent Israeli artist: a tiny chance to appear on an Israeli festival lineup or to open for the player's band. Its songs stay out of the world catalogue (Yaniv may want to play them).
- **Obscure artists stay in.** Unidentified library artists are resolved from their song titles and album metadata, never dropped for being hard to identify: the obscure ones are often the people most fun to meet in the game.
- **Artist attributes must not collapse into fame.** Six separate things: commercial stature (reach), artistic reputation (critics and musicians), scene credibility (per scene), musical affinities, geographic strength (where they are known), and artistic openness (a game tendency toward unexpected encounters). Added `acclaim`, `known_in` and `openness` to the rating columns, and a `support` role (opens for the band). ChatGPT reviews the guide and batch 1 before the rest are rated.
- **Priority once the laptop arrives:** usability and actual play over new systems. The question now is whether playing it feels as rewarding as reading the CareerSim reports.

### Live and recorded resonance: one song, different contexts (ChatGPT via Yaniv, 2026-12-16)
- **A great song is a great song.** Live and recorded resonance were designed as too separate. Most of what makes a song connect carries across; differences come mainly from **context**: audience make-up, familiarity, venue atmosphere, promotion and exposure, repeated listening, musical character, performance and recording quality.
- **Three things that were conflated:** song appeal (how much people connect with it), live suitability (how it works in one performance setting), recorded discovery (how well it reaches listeners outside a concert). A live favourite failing commercially should usually be a discovery failure, not people disliking the recording.
- **Proposal:** around 80% shared resonance and 20% context-specific (illustrative), i.e. a correlation of 0.75-0.85 instead of 0.5. **Test only, change nothing yet.** Don't weaken the live-favourite signal just to make surprises: a song that goes down exceptionally over thirty gigs is a real discovery about your music.
- **A good song failing commercially should happen quite regularly; a good song becoming a bad record should be unusual.**

### Artist ratings, second look (ChatGPT via Yaniv, 2026-12-16)
- **Roles aren't rated any more.** Rated as "could plausibly", every artist got nearly every role, so they told nothing apart. Event chances come from the existing numbers (T80): recommends = affinity and openness; invites you as support = their stature, compatibility, relationship; cites you = your reputation and their openness; covers = song attachment, compatibility, openness; curates = credibility, stature, affinity; supports you = relative stature, relationship. Occasional artist-specific limits stay possible; no more hand-rated behaviour columns for 424 artists.
- **Acclaim is a measurement, not a compliment.** Stricter anchors: 0 limited broader recognition (Dirty Honey, Vaudeville Smash), 1 respected but not especially celebrated (Royal Blood, The Sheepdogs, Joe Bonamassa), 2 substantial recognition or influence (Suede, The National, The Breeders), 3 exceptional standing or historic influence (Bowie, Dylan, Television, Kate Bush, Fugazi). No forced uniform spread, but 3 stays prestigious. Acclaim isn't scene credibility: a specialist trusted in one community can be 0 or 1.
- **known_in = distinctive geographic strength:** where an artist is disproportionately popular (Pulp gb, The Tragically Hip ca, Rammstein de, The Chills nz, Aviv Guedj il; The Beatles worldwide), not everywhere they tour. Germany in 118 of 424 was the sign it was read too loosely.
- **Artist geography never sets a country's touring difficulty.** The list reflects Yaniv's taste, not the industry; country demand comes from the audience and scene model. Geography decides where an artist's endorsements, support slots and events count most.
- **Re-rate acclaim and known_in only,** with a small correction CSV (artist_key, acclaim, known_in); everything else stays until further validation. The rating guide now states these distinctions before the list grows.

### Album questions answered (ChatGPT via Yaniv, 2026-12-16; design recommendations, frequencies provisional, before reading the full report)
- **Atmospheric publication: add one,** broader than shoegaze: atmosphere, immersion, texture, emotional subtlety, sonic exploration (shoegaze, dream pop, slowcore, post-rock, ambient, atmospheric metal; the kind of magazine that champions Slowdive, Low, Mogwai, Talk Talk, DIIV, Deafheaven). **Audit the 18 for other gaps:** melodic, charming guitar pop that isn't groundbreaking; raw, simple rock and roll; danceable, groove-led alternative; traditional songwriting without experimental ambitions. Not every publication prizes originality or ambition; every legitimate direction should have potential champions (which doesn't mean good reviews for every record). T81.
- **Surprise favourites: keep 31% provisionally.** Four levels, which should come out of listening and attachment, not separate dice: a non-single becomes a fan favourite (fairly common); an unexpected track becomes the album's most popular song (occasional, ~15-25% of albums); an overlooked track becomes a major hit later (uncommon); a neglected track becomes the band's signature song (rare, maybe never in a career). **Different favourites for different audiences:** the single has the most streams, track seven is the devoted fans' favourite, critics admire the closer, track three goes down best live. T82.
- **Reassessment leans up slightly, through selection, not a bonus:** records still discussed years later are mostly ones somebody still cares about; most others drop out of the conversation. Most albums never get a dramatic reassessment. Trajectories: slow-burning classic, enduring classic, product of its time, misunderstood experiment, overrated breakthrough, forgotten record, cult favourite, stable. Publications change their minds independently. An artistic reassessment needn't bring a commercial revival. T83.
- **"Two singles and little else" stays,** not only for weak albums (there's no objective quality). Three commercially similar, artistically different shapes, none treated as the right way to make an album: the singles vehicle (two hits, little interest elsewhere), the beloved album with hits (two standouts, attachment throughout), the album listener's album (no big single, steady interest across it). Measured as relative track popularity, not quality. T84.
- **Devotion measures the depth of the relationship, not the audience's size** (the most important of the five). Casual, established and devoted fans. Devotion grows from several good encounters (repeat gigs, attachment to several songs, successive releases, exploring the catalogue, years of interest), with no fixed checklist: one extraordinary album can do it, so can years of shows. One great single makes thousands of fans but few devoted. CareerSim tracks total fans, devoted fans, devoted share and one-year retention, which also judges folk and prog fairly. Devoted fans bring steadier ticket demand, catalogue discovery, interest in deep cuts, stronger opening weeks and patience during quiet spells, but aren't blindly loyal: attached to the early records, they can dislike a new direction. T85.
- **Artists who meet your band match your style (Yaniv, 2026-12-16).** Who you open for, who supports you, who collaborates with you all fit the band's genre, sound and feel. A leftfield artist (covering you, praising you) can happen, but rarely, and the text makes the surprise explicit ("an unlikely fan: ..."), never presents it as natural. This depends on accurate scene and branch data per artist, so measured genre tags beat ChatGPT's memory.
- **Artist data from real sources, ChatGPT only as fallback (proposed, 2026-12-16):** the 12-16 fix reply turned known_in into nationality (354 of 424 one country) and raised acclaim 3s (107 to 131); first-pass credibility is inflated too (Coldplay folk 3). Not imported. Proposal: stature from Last.fm listeners and Deezer fans, known_in from Last.fm per-country charts, scenes and branches from Last.fm/MusicBrainz tags; acclaim dropped or kept as light flavour. Needs Yaniv's own Last.fm API key.
- **Artist data, applied (Yaniv, 2026-12-16): "it doesn't really matter that much as long as it's not crazy off".** Stature stays ChatGPT's (it knows older audiences, which scrobblers and streamers under-count: Last.fm put Cults near Aretha Franklin), moved one step only where Last.fm listeners and Deezer fans both say 2+ steps off (none did; never down for acts before 1995). Genres: the average of ChatGPT's and Last.fm tags' scene affinities, branches from the tags (Grey and Men An Tol excluded: Last.fm matched other bands); seven main scenes moved to the strongest genre (Weezer, Garbage, Cults, Hatchie to indie; Fleetwood Mac to rock; Big Star to pop; Angine de Poitrine to prog). Acclaim and known_in from ChatGPT's second pass. Home countries aren't crucial: get the game right in London and New York first.
- **Yaniv's genre calls (2026-12-16):** Big Star are indie; Weezer are more rock; **power pop is more indie than pop** (the Last.fm tag now counts 60% indie). **Moved (Yaniv, 2026-12-16): power pop is now a branch of the indie scene in scenes.json** (indie 10 branches, pop 7). Song fits shift; the next overnight CareerSim run checks pop and indie.

### The game's voice (Yaniv, 2026-12-16)
- **Not too formal: lighthearted, a bit amusing and rock and roll.** The band's mate down the pub or a cheeky music paper, never a press release. Not every line is a joke: bad nights can be funny ("more people were on their phones than watching you"), good nights can swagger, sad records still get a straight line. The existing rules stay (plain spoken British English, the banned words, no em dashes, no digits in templates). Applies to all game text: gig reports, inbox, reviews, album news, events. T86.
- **"vibe" is fine** in game text (Yaniv, 2026-12-16): off the banned list.
- **Famous song references (Yaniv, 2026-12-16):** event names, achievement names and other text can nod to famous rock songs and lyrics (a first tour called "Born to Run", a van breakdown called "Highway to Hell"). Titles freely; lyrics only as a short wink of a few words, never a quoted passage. **Use them a lot and anywhere** (Yaniv: "can even be a lot more than this... in the description, in the inbox, in text, in achievements, wherever"), as long as each line still reads fine to someone who misses the reference.

### Devotion, grilling round 1 (Yaniv + ChatGPT, 2026-12-16; design refinements, not calibrated rules)
- **Three tiers: casual, established, devoted.** Old devoted fans don't all map to the new top tier (it was easier to reach); some belong in established.
- **Climbing rewards meaningful encounters, not repetition.** Diminishing returns from the same material (ten gigs of one setlist count for less than discovering several records, shows and parts of the catalogue). A live-only band can still build devoted fans through gigs alone.
- **Attachment, engagement and anticipation are separate.** Inactivity lowers engagement, not affection. Each tier has engaged and dormant fans (lost fans have moved on). Dormant fans reactivate when the band returns, so comebacks and reunion tours mean something. Activity only re-engages the fans who notice it (a London gig doesn't refresh Chicago). **Never punish taking time over an album:** eighteen months between releases is normal; ten years for a masterpiece is a legitimate choice. Fans are not subscribers.
- **Devoted attachment is effectively permanent**, with only very modest attrition over many years. Targets: after 6 months little changes for anyone; at 2 years some casual fans move on, established mostly remain, devoted loyal; at 5 years many casual gone, established increasingly dormant, devoted loyal and excited by a return; at 10 years most casual gone, some established reactivatable, a substantial majority of devoted still attached.
- **Anticipation builds during an absence, but only from legacy:** how attached fans are to the catalogue, how many devoted fans, whether the old records still matter, real demand for new material. Absence alone never makes it (no "one decent album then wait ten years" exploit). Size isn't the decider: a small cult band can have a huge comeback. A comeback announcement can surge catalogue listening, coverage and ticket demand; whether the new record satisfies them is separate.
- **Instant devotion from a record depends on each audience's response**, not a fixed 15% for "exceptional" albums: an experimental record with 800 listeners can make 120 devoted; a huge hit converts a much smaller share. CareerSim calibrates.
- **What each tier does** (casual, established, devoted: gigs sometimes, often, almost always and travelling; first weeks of a release a few, most, nearly all; deep cuts rarely, some, yes; patience low, medium, high; word of mouth). Attendance is relative to opportunity (nobody comes to every show when you play their city twice a month). Word of mouth: frequent isn't effective; devotion never overrides musical compatibility.
- **Eras aren't exclusive.** Record the era each fan discovered you in, but attachment to several eras grows through later releases. Early fans aren't automatically resistant to change; some love artists who evolve; some later fans decide the debut is their favourite.
- **Balance: preserve the broad shape, not exact numbers.** Keep early pacing, sensible attendance and growth, rare exceptional breakthroughs (retune if the first sell-out goes from 15 gigs to 35, not to 17). Allowed to change: long-term composition, retention, catalogue listening, comebacks, differences between strategies.
- **No universal success threshold.** Report absolute and relative devotion with retention and growth (a mainstream band can have the most devoted fans at the lowest share). New CareerSim strategies: live-only band, one-hit wonder, album-oriented cult artist, frequent singles artist (does activity farm devotion?), reinventing artist, hiatus of 2, 5 and 10 years (one-hit wonder vs cult artist vs established band with several beloved albums). The optimal strategy must not be "release constantly or your fans vanish".
- **The player sees** rough numbers, a rough visual split (casual following, regular listeners, devoted) and words that say *why* fans are attached ("many found you through your second album, but the early songs are the ones regular gig-goers love"). No exact percentages or scores.

### Devotion, grilling round 2 (Yaniv + ChatGPT, 2026-12-16)
- **No save migration:** still developing; CareerSim retunes the new tiers from scratch.
- **Six counts per scene and place:** casual, established, devoted, each engaged or dormant. Devoted dormant fans are extremely persistent (most still reachable after ten years). **Alienated is not dormant:** fans who heard the new direction and didn't connect (today's lapsed pool) need music closer to what they loved; dormant fans only need to hear you're back. Lost fans have moved on. Anticipation is calculated, not stored.
- **Meaningful encounters:** discovering an excellent unfamiliar song builds new attachment; hearing a beloved song again reinforces it; an exceptional performance strengthens attachment to the band; only an identical set every week gives diminishing returns. Novelty stops grinding, it isn't the main driver: signature songs that stay in the set for decades are good, and the game must not push constant song swaps.
- **Re-engagement follows reach**, and passive catalogue listening keeps fans engaged: a band with no new activity can still have an active audience.
- **Announcements at any point in a career** (an album, or a tour: "first tour in eight years" can be the comeback). The effect depends on the band: an unknown debut very little; an established band normal excitement; a beloved band after five years substantial reactivation; a cult band after ten years intense interest in its niche; a forgotten band little. **Ordinary anticipation** (looking forward to the next record) vs **pent-up anticipation** (years of unmet demand for a beloved artist: accumulates slowly, has a ceiling, mostly consumed by the comeback). An announcement is tied to a specific project, can't be repeated for more exposure, and its effect expires if nothing comes.
- **Devoted fans are attached to the artist, not just one era.** Devotion brings patience and curiosity, not a liking bonus. Casual, established, devoted: give an unfamiliar direction a chance (low, moderate, high), return to a challenging album (rarely, sometimes, often), stay a fan despite disliking an album (unlikely, likely, very likely), anticipate the next album after a disappointment (low, moderate, high), appreciate several eras (less likely, likely, very likely), trust the band's choices (low, moderate, high). A devoted fan can think the seventh album is terrible and still call you their favourite band. **Devoted fans are the most resilient to change, not the most vulnerable.**
- **Era attachment:** discovery era recorded; attachment to further eras grows through releases. Towards a new direction a fan is **unfamiliar** (hasn't heard it), **receptive** (likes it, attaches to the new era) or **alienated** (heard it, didn't connect). Only alienation drives style attrition. Disliking a release lowers attachment to that release, not necessarily to the band. Era attachment mostly shapes listening habits and which songs they want live. Sustained dissatisfaction over several releases can erode devotion; one divisive album rarely does. Overlapping era counts never inflate unique fans, ticket buyers or listeners.
- **Earned artistic freedom:** the deeper the relationship with the audience, the more room for creative risks without starting over. Later idea, not built yet: a band that has reinvented itself often may get fans who expect change (Bowie, PJ Harvey, Radiohead).
- **Word of mouth:** devotion raises how much fans talk; compatibility decides whether it converts. A little cross-scene discovery stays possible (less likely to succeed, never impossible).
- **Ten-year comeback test, four bands:** one moderately successful single (mostly forgotten); a small, deeply loved cult discography (strong niche revival); several commercially successful but weakly attached singles (recognition, uncertain demand); several beloved albums and a big devoted following (a major comeback). Past commercial success isn't the same as lasting demand: a comeback rewards the relationship, not the years away.
- **Keep it simple:** no more machinery than the six-count model.

### The band's streaming page (Yaniv, 2026-12-16)
- **Idea:** see the band's page on a streaming service in the game: most successful songs, streaming numbers, monthly listeners and so on. **The real Spotify name is fine (Yaniv: "we can have the real spotify brand nobody cares")**; the logo file stays out of the repo since the fork is public. Built from what the Sim already tracks (recordings' weekly and total listens, popularity, peak, fans by scene). Not designed yet; ticket T96.

### Booking, studio-first and packed rooms (Yaniv + ChatGPT, 2026-12-16)
- **Measure careers properly.** "First sell-out" counted the first full room of any size by gig number: meaningless. CareerSim now reports months to the first sell-out per room size (up to 150, 400, 1,000, 2,500, 5,000), crowd milestones (first gig played to 50, 100, 250, 500, 1,000, 5,000 people, whatever the room), listens and singles, and effort (gigs, singles, EPs and albums), per approach. Gig counts are effort, not success: which room, how well it fits the band, the songs and the style all change what a gig is worth.
- **Career rhythms to support:** weekly gigs, monthly gigs, studio first, album-oriented, intensive touring (S5), long quiet periods (FANS). Weekly gigs can grow a local following fastest, but must never be a prerequisite for success. CareerSim runs gig patterns (weekly, monthly, studio first) against every approach.
- **No mandatory live ladder.** Live reputation and ticket demand are different things: a band with no live history but many record fans can sell out its first show; a promoter should see both.
- **Diagnostic result:** the audience model was fine (500 record fans give demand of about 300 to 450 at a first gig; venues accept them); the CareerSim player booked the biggest room that accepts, about twice its draw, and played half-full rooms forever. Booking styles: conservative (rooms it expects to sell out), balanced (about three-quarters full), ambitious (the biggest that accepts); all three are legitimate and each should have advantages.
- **A full room must be worth something** (spec PACKED-rooms, T97-T98): atmosphere, conversion, turned-away demand, sell-out buzz and promoters, against the exposure of a bigger half-empty room. Early careers should include small sell-outs.
- **Player effort is a balancing consideration** (career success per hour of play), reported but never shown in the game.

### CareerSim part 1 reviewed (ChatGPT + Yaniv, 2026-12-16)
- **Keep** the three tiers and dormancy. **Accept** the lower gig attendance provisionally (fandom and ticket demand are related more realistically now). **Don't retune devotion** until part 2 (monthly gigs and albums); what matters is differentiation between career approaches (one enormous single vs four beloved albums), not only scenes. Look into why punk attendance drops most despite its live commitment.
- **Studio first:** no fundamental changes needed. Event idea: a studio-first band with real demand gets inbox news about the anticipation around its first-ever live show.
- **CareerSim benchmarks use balanced booking** from now on.
- **Packed rooms:** a continuous occupancy effect, not a sell-out bonus (98% full feels like 100%), moderated by venue type (a seated theatre isn't a sweaty punk club), and no large artificial bonus. A packed room improves participation, atmosphere, song attachment and sing-alongs, the chance of coming back, word of mouth and promoter confidence; a bigger room brings exposure with a poorer atmosphere and more financial risk.
- **Live favourite head start:** extend it to familiar non-fans, never an appeal bonus. People can know a song without being fans (heard it at a gig or festival, recognise it later, look it up, send it to a friend). Keep song familiarity among non-fans who heard it live; when the record comes out some become immediate listeners. Especially valuable for support slots and festivals (S5). T99. The 80% live-favourite result is fine.
- **Frequent singles** dominate raw listening; that's fine only if album careers win on other things (devoted fans, sustained catalogue listening, ticket demand, money, reputation, effort). Compare before retuning.
- **Continue the 0.8 correlation test.** No broad growth or release changes from part 1 alone. Lesson: tell the simulated player's behaviour apart from the simulation's.
- **Progress is the norm, stardom is exceptional (Yaniv: "what you see as a wonderful underground band might be very frustrating to the player who can't crack 300 capacity clubs").** A game, not a statistically accurate simulation of musicians' hardship. A reasonably engaged player almost always progresses; commercial success comes through sustained effort and sensible decisions; exceptional success (big hits, arenas, festival headlines) is genuinely uncertain; legendary status might take several careers. Feel by venue size: 50-150 humble beginnings; 200-400 first real achievements; 500-1,000 an established local act, attainable for most; 1,500-2,500 significant success through sustained effort; 3,000-5,000 a major milestone; 10,000-20,000 exceptional; stadiums extraordinary. Difficulty comes from interesting decisions (where to tour, what to record, limited resources, albums, new audiences, artistic risks), not grinding. **The underground career is a choice,** never forced by a genre's limited commercial appeal: obscure post-punk or experimental folk must not be hard mode for building a real career (genre may still shape the very top: see "What separates stardom"). The band is the whole save (unlike Football Manager, you can't take a bigger club), so a permanent ceiling makes players quit: err generous on progression, demanding on exceptional achievement. **Balance by player time, not simulated years:** first hour, the band and first growth; 5 hours, milestones, early recordings, better venues; 15 hours, an identity, a catalogue, real opportunities; 30 hours, an established career with interesting decisions; 50+ hours, international success, big festivals, a legacy (illustrative; calibrate after playing). Don't reduce growth because most committed bands reach 2,500 rooms.

### What separates stardom from a mid-sized career (Yaniv + ChatGPT, 2026-12-16)
- **Musical choices decide who might love your band; career choices decide how many of them you can reach; exceptional resonance decides whether that becomes something extraordinary.** A metal band, an experimental rock band, a singer-songwriter or a pop act can all become enormous without converging on one kind of music.
- **Accessibility helps, but isn't the ceiling.** Broad appeal (ABBA) and depth of appeal (Metallica, Pink Floyd, Radiohead, Springsteen, The Cure) are different routes to huge. The best strategy must never be abandoning your songs for poppier ones.
- **Breakthroughs are systems reinforcing each other,** not accumulation: a record connects unusually strongly, word of mouth accelerates, radio and bigger festivals and journalists follow, and the next release reaches many times the audience. Today's ingredients exist separately; how they reinforce at scale isn't designed yet.
- **The player can actively pursue stardom** (accessible singles, promotion, renowned producers, labels, international touring, supporting big acts, festivals, ambitious albums, following a breakthrough up well). These raise the odds, never buy success, and each has a limitation.
- **Labels are an accelerator, not a ladder** (S6): independent artist, established independent label, major label campaign, established international star whose releases are events. An independent band can reach the top too.
- **Public prominence is separate from fandom,** derived from awareness, attachment and reputation rather than a new arbitrary score: mainstream coverage, album announcements as news, headliner status, famous collaborators, attention for a brand-new song. Success changes the nature of the career.
- **Luck matters most at the top:** a local following, a national act and international success come mostly from decisions and sustained growth; superstardom adds extraordinary resonance and good circumstances; legendary status needs lasting impact. Luck is many chances across a career, never one hidden roll. A ceiling is never fixed in year five.
- **Genre shapes the very top, not the middle (Yaniv, 2026-12-16: "if we've had an experimental folk band being the biggest in the world, it's a bit weird").** Scene world sizes (pop 1,000,000; rock 600,000; indie 500,000; folk 300,000; punk and metal 200,000) stay: they make superstardom likelier for broad genres, which is realistic. What they must not do is block a substantial career: any genre can reach theatres (1,500 to 2,500) through sustained effort (part 1: folk sold out 2,500 rooms in 40 to 70% of careers, so they don't). A niche band goes bigger by crossing over (appealing beyond its scene, like Fleet Foxes or Bon Iver), not by changing genre. **Postpone balancing the top end** until S5 (touring, festivals), S6 (labels, producers, campaigns, media), prominence and cross-scene reach exist.
- **Next benchmark:** the same repertoire and performances under different investment (promotion levels now; industry support and touring ambition later), to check pursuing a major career gives real agency.

### Growth is the default; resistance, not ceilings (ChatGPT via Yaniv, 2026-12-16)
- **Growth is the default trajectory of an actively managed band,** not an exceptional outcome. The challenge is how far, how fast, and what kind of career.
- **Soft ceilings, never hard ones:** saturating one audience should push expansion (new cities and countries, adjacent scenes, an acclaimed catalogue, better promotion and distribution, festivals and support tours, a resonant song in the same style), never end progression. There is almost always something meaningful to pursue.
- **Genre shapes the route and the odds, not whether success is possible.** Tendencies, not fixed bonuses: pop discovers fast but attaches less; indie crosses scenes and gets critics; metal has international communities and devoted gig-goers but little mainstream radio; folk attaches deeply and lasts but is discovered slowly; prog has dedicated album listeners; punk has live culture and credibility but a smaller mainstream; classic rock is broad and strong live but crowded. A prog band reaches arenas by establishing itself in many more markets, not by turning pop. This sits with Yaniv's ruling: broad genres reach superstardom far more often; a niche genre at the very top is rare and needs much more (markets, crossover, a breakthrough record).
- **Musical choices still have consequences,** mainly in speed of growth, cost of reaching new listeners, chance of a big breakthrough, breadth of audience and how much international expansion is needed, not an arbitrary maximum of fans.
- **Diminishing returns are local, not global:** London saturates after enough gigs; Berlin, Stockholm, Chicago are still open (S5). Exhausting one promotional channel isn't exhausting the career (a better label, a big festival, an international campaign).
- **Success creates opportunities, not just bigger numbers** (not rigid unlocks, rising likelihoods): local band (first reviews, support gigs, independent radio), established local (regional touring, specialist festivals, label interest), national (international distribution, bigger producers, major support tours), international (big campaigns, prestigious festivals), major (headlining offers, media, ambitious projects), superstar (stadiums, cultural events, huge comeback anticipation).
- **CareerSim reading:** small-venue success nearly universal for engaged players; club career normal; theatres attainable through sustained effort; international success through deliberate expansion; arenas challenging but pursuable; global superstardom exceptional; **permanent stagnation despite sensible decisions is a design problem.** Many bands reaching 2,500 rooms is not a concern. Look for careers where growth stops while the player keeps playing sensibly, and ask what options it had (unexplored audiences, investment, a great new record).
- **World sizes are a placeholder (Yaniv, 2026-12-16: "is 1 million the top limit? sounds pretty low number of fans").** Today's worldwide scene sizes add up to about 3.4 million people; the biggest real bands have tens of millions of fans. They were sized for the London-only stage and mostly cap the very top. They become per-region and much larger with S5 (T100), keeping the genre proportions. A x10 CareerSim run checks where the small world caps careers now.

### Early career and money (ChatGPT + Yaniv, 2026-12-16, after part 2's first four scenes)
- **Fix the early career before balancing stardom.** Every major approach (weekly gigs, monthly gigs, studio first, album-oriented) needs a viable, enjoyable early loop.
- **Early milestones, gameplay targets for a competent active band (agreed by Yaniv):** first encouraging crowd in the first 1-3 gigs; first packed small pub by gig 5-12; first 150-capacity sell-out by gig 10-20; first 400-capacity sell-out by gig 20-40; a 1,000-capacity sell-out is a real early-to-mid-career achievement. Today the first small sell-out takes about 20 months of weekly gigs (roughly 87 gigs). Packed rooms alone won't fix a gap that size.
- **Live only: modest is fine (Yaniv: "I still don't think gigging only is too viable. At some point you ought to release something").** Gigs alone build a local following and fill small rooms; growing beyond that needs records. A live-only band stalling around clubs is acceptable; hopeless early on is not (the early milestones above apply to it). A good show still has consequences beyond the people in the room: people talk and bring friends next time.
- **Studio first: early releases lean local through how they're found** (local radio, friends, local press near home; specialist publications and organic streams broad; viral anywhere), not a hard-coded higher London share: finding your biggest audience in Berlin before playing a show is a great story.
- **Money hasn't been designed (Yaniv: "did we even design the money system yet?" No).** Today: £500 to start, income only from gig fees minus costs (a small pub nets about £20) and the odd event fee; a single costs £400 to record plus £100-600 to promote. Monthly gigging can never afford a record. Needs its own design pass before any more economic balancing: income (gigs, records, merch, day jobs, later labels and royalties), costs, and cheap recording options early (home recording, a basic studio, professional, premium with a producer; the expensive option isn't automatically the better record, some styles suit raw recordings).
- **Measure progress by effort:** reports at checkpoints of songs played manually (20, 50, 100, 250) per approach: fans, money, repertoire, biggest crowd, releases, opportunities. In-game months matter for the story; songs played are the player's actual investment.
- **Defer** upper commercial ceilings and superstardom until touring and the music industry exist.

### Money, grilling round 1 (Yaniv + ChatGPT, 2026-12-16; all figures provisional until CareerSim tests the whole economy)
- **Money buys opportunities and artistic freedom, not success.** Early on, hard choices about what you can afford; later, a successful band can fund an experimental double album without worrying whether it sells. Never a win condition; being broke means fewer options, never game over. **Financial independence** (the catalogue earning enough to fund the next album without a gig) is a quiet milestone.
- **Day jobs:** a modest steady income from the start (about £40 a week), whatever the band does. Fast-forwarding years to save up is a legitimate story, not an exploit to police: no personal expenses, job management or energy. "Go full-time" waits for a time or energy system.
- **Income sources now, automated:** gigs (immediate, by attendance), merch (by fan attachment: devoted fans spend most), streaming (small, recurring), direct record sales (stronger, from committed listeners), syncs and licensing (windfalls), day jobs (safety net), catalogue (long-term income from past successes: a beloved album can fund the band for years). A cult band with 5,000 devoted fans can be financially healthy. No merch inventory or vinyl pressings. Labels, advances and publishing wait for S6.
- **Recording: three levels now, resources not aesthetics.** Home (about £30 a song: limited resources, can be intimate and immediate, cheap experimentation), basic studio (about £150: reliable, fits most material), professional (about £500: more technical capability, consistency and possibilities); premium production with producers in S6. Recording resources are separate from production aesthetic (raw, intimate, polished, atmospheric, expansive, experimental): a pro studio can make a raw punk record, a home recording can be sophisticated. Expensive production never automatically removes rawness or adds polish. Complex arrangements may benefit more from better facilities. The effect on reception is modest: the player plays existing recordings in YARG, so production can't transform a song's identity.
- **Gig pay by venue deal, not a size cutoff:** guaranteed fees, door splits, or a small guarantee plus a percentage, by venue. A packed club pays well; a half-full big room can lose money. Support slots and festivals (S5) get their own economics (supporting a famous act: little money, great exposure).
- **No debt, but committed costs are real:** a booking, session or tour reserves its unavoidable costs when confirmed, so losses can't vanish at a zero floor; the player sees money available after commitments. No bankruptcy, nothing the band can't recover from. Later, label tour support, advances and financing offers allow bigger risks.
- **What the player sees:** exact money, money available after commitments, a **monthly** summary by default (gig income, merch, streaming, direct sales, day jobs; recording, promotion, travel; net), upcoming commitments, a transaction history; estimated costs and possible returns shown when deciding (booking, campaigns).
- **Balance targets:** monthly gigging plus day jobs affords a real records career (first year about £2,800 available before spending, so a basic-studio ten-track album at £1,500 plus earlier singles and some promotion). Also possible: a studio-first band funding a cheap debut album without gigs; a live band saving for a professional record; an independent artist funding records from catalogue income; a band reinvesting everything in promotion and growth; a successful band taking years off without micromanaging money.
- **Promotion should give agency over exposure** (the music decides what happens when people listen): different investments do different things (local promotion, specialist publicity, radio campaign, international promotion of a chosen market, album campaign, a major commercial campaign), e.g. £5,000 promoting a single in Germany because a small following is already there.
- **Idea, not decided (Yaniv, 2026-12-16: "not sure about this"): recording demands.** Some songs cost more to record (strings, horns, orchestration, heavy layering, complex production), separate from musical complexity: a hard guitar instrumental can be cheap to record, a simple ballad with an orchestra expensive. ChatGPT's shape: an optional 1-5 song field (1 minimal, like Pink Moon or Nebraska; 2 a standard band, like Blitzkrieg Bop; 3 extra instruments and overdubs; 4 extensive layering or specialist instruments, like Paranoid Android; 5 large ensembles or orchestration, like Bohemian Rhapsody), multiplying the recording cost moderately (about 0.7x to 2.5x of a standard song). No studio locks; ambitious arrangements on thin resources risk small shortcomings (a producer helps later, S6). Default 2 when unrated; filled in gradually with future rating batches, never blocking the first playable. Money then buys artistic ambition: your own Pet Sounds after years of cheap guitar records. Ticket T126.

### Money, grilling round 2 (Yaniv + ChatGPT, 2026-12-16; numbers illustrative)
- **Recording demands is in** (T126 moves from idea to the money build): an optional 1-5 song attribute, default 2 when unrated, never derived from complexity, dynamics or musicianship (a jazz trio can be cheap to record, a pop ballad with strings and backing vocals expensive). Higher demands cost more; better facilities help demanding recordings more; no song is locked by studio; the reception effect stays modest. **Studio level is chosen per song,** so one album can be mostly cheap with a big budget for the closing track.
- **Booking shows three money estimates:** maximum possible loss, expected earnings, sold-out earnings. The player never has to work out ticket prices, percentages or venue costs.
- **Commitments:** the maximum unavoidable expense is reserved when confirmed; cancelling releases it minus any real cancellation charge. Reserved isn't spent.
- **Record income:** direct sales are strongest in a release's first weeks but continue for good (a fan found in year seven buys three old albums); a beloved record converts more listeners into buyers than one people merely stream. Distinct shapes of success: a huge single (big streaming money), a beloved cult album (strong sales for its listeners), an enduring classic (reliable catalogue income for years), a forgotten hit (strong at first, little after).
- **Merch** stays automatic, no inventory (album designs, tour merch, anniversary editions maybe later).
- **Promotion: channels, objectives and scale are separate dimensions.** Channels: local promotion, specialist publicity, radio, general publicity (international with S5). Objective: e.g. an album campaign. Scale: the budget, which grows with the band (a successful independent band can put £50,000 behind an album). Presets are fine first, built on channels that can later be combined. Promotion raises exposure, never appeal; bigger budgets have diminishing returns in the same audience; channels reach different audiences; specialist promotion can beat mainstream for some records.
- **The ledger links every entry to its gig, tour, release or project,** so an album's lifetime finances (recording, promotion, streaming, sales, licensing, net, months to profit) can be shown later.
- **Quiet money milestones:** first profitable single, first profitable album, self-financing catalogue (rolling twelve months of catalogue income covers a standard basic album), recording independence (it covers professional recording), full-time viability (music income well above the day jobs).
- **Calibration across the career:** emerging bands can always make affordable recordings; established local bands regularly afford studio recording and modest promotion; successful cult bands fund ambitious albums and occasional international tours; major independents fund big campaigns without a label; international stars are limited by ambition, not money. An established band with thousands of fans never agonises over £150 for a song.
- **Left for S6:** labels, recording budgets from labels, producers, ownership and royalties.
- **Principle:** money gives the player control over the scale of their ambition, not just a way to pay for the next recording.

### UI review of the mock (ChatGPT via Yaniv, 2026-12-16)
- Full review in band-career/UI_REVIEW-2026-12-16.md. Keep the design, no redesign: **less dashboard, more personal music history.** Priorities for the screens: controller usability (predictable green/red, count presses for repeated tasks, saved setlists), TV readability (contrast, bigger secondary text, visible focus), artwork and band identity (square covers you import or generate, never the songs' real artwork), scalability to year 20, special presentation for milestones, the public-facing world (Spotify, charts, posters, publications).
- **Game text says what happened, never what to do** (two best-song lines that did were replaced). A silent, rapt crowd for an intimate song is as good a reaction as a wild one: best-song and night lines should match the song's character (T135).
- **Spotify page numbers:** monthly listeners are unique listeners over the last 28 days; Popular is current popularity.
- **A band you aren't playing doesn't age:** putting a save aside in real life is never an in-game hiatus.

### CareerSim part 2 reviewed (ChatGPT via Yaniv, 2026-12-16)
- **The early-career loop is broken; the career paths are starting to work.** Fix the step from unknown band to established local act (plus the economy), not growth across the board: an unknown band's first 150 fans are a different problem from an established band's next 10,000. **Diagnose the first ten gigs first** (per gig: attendance, new faces, existing fans, new fans converted, fans won between shows, expected next crowd) to find whether the bottleneck is discovery, conversion, attendance or local reputation. Targets: an enthusiastic crowd in the first few gigs, a recognisable live favourite within 5-10, first small sell-out 10-20, first 400 sell-out 20-40, a 1,000 show a real later achievement.
- **Albums are working: don't nerf them.** Albums-only reaches 2,500 rooms in 80% of careers without a single. Check whether the EP route's lead is just more output (compare tracks recorded and songs played).
- **Live only: fix the beginning, keep its natural limits** (fewer discovery channels, no artificial caps): unknown band, popular local band (sells out pubs, live favourites, regulars), established club act, growth slows, release music to open new channels. It stalls today before becoming a popular local band.
- **Monthly gigging and studio first: retest after the economy** (and local discovery for studio first). New studio-first benchmarks: two home singles; three promoted singles; a debut EP; a full debut album; one exceptional single (which can occasionally mean a first-ever gig at a substantial venue).
- **Booking styles should each have advantages, not converge:** conservative (atmosphere, reliable income, attachment per person, return demand, frequent sell-outs) vs ambitious (exposure, financial risk, more new listeners, faster progress when it works). Compare profitability, attachment, promoter relationships and risk once venue deals exist.
- **CareerSim reporting shows distributions, not just medians:** the worst and best tenth of careers on one strategy, when trajectories diverge, how many break through, grow steadily without a hit, or recover from a failed album; plus the unexpectedly good and bad saves with what happened. Plus effort.
- **Investment test isolates ambition** (same songs, accuracy, audience, seeds; low vs high promotion and recording). **x10 world: local growth and global potential must be separable** (a bigger world means longer progression and bigger breakthroughs, not a busier first pub gig).
- Change one thing at a time so CareerSim can tell which helped. No broad mid-career or top-end changes yet. Goal: the first ten gigs are interesting, the first album is consequential, the fiftieth gig opens possibilities the tenth didn't.

### First twenty gigs (ChatGPT via Yaniv, 2026-12-15)
- **A new band's good playing counts double, fading out** (Yaniv, 2026-12-17: "it should not be an instant superstar, but ... at least some of a better start"; "I don't want to double all the way"). A positive execution x2 for the band's first 6 gigs, fading in a straight line to nothing by gig 12; mistakes never count extra (reception.execution.newBandBoost 1.0, newBandFullGigs 6, newBandEndGigs 12). This replaces the earlier ruling that an early lift should come only from small rooms. Measured: Kennel Street's real set at a first gig 0.7 new fans before both changes, 3.7 after; five indie songs 4.0 -> 11.7. Over 60 gigs (pacing, 10 seeds, 97%): fans at gig 60 indie 1,532 -> 1,573, punk 1,329 -> 1,342, folk 1,195 -> 1,380; first sell-out indie gig 10 -> 7, folk 36 -> 25. A faster start, about the same place after a year.
- **Gig reports say when good playing met the wrong crowd** (12-17): a flat or worse night with most of the set played well gets a line naming the crowd's scene ("Nothing wrong with the playing. These weren't songs for the punk crowd."). Fit itself stays hidden.
- **A new band's first 4 gigs are 20-minute sets** (Yaniv, 2026-12-17; tiers.newBandSlotMinutes 20, tiers.newBandGigs 4, counted in date order with gigs already booked; special gigs keep their own length). Why: a band starts with 4-6 songs, about 17-21 minutes, so a 30-minute first slot was nearly always a short set. A real new band with five full-combo songs won 1 fan in its first month. Songs that don't suit the crowd still do badly.
- **Approved order:** local word of mouth and friends; temporary enthusiasm of newly won fans; investigate venue-independent demand and the reaction scale; an early conversion lift only if those aren't enough. Fix missing audience behaviour before adding early-game bonuses.
- **Two kinds of word of mouth:** friends that fans bring, and people who have never seen the band and get curious. Keenness is counted in weeks, not gigs. A band's own demand travels with it between suitable venues; regulars supplement it.
- **Familiarity helps but is never required:** strangers can be blown away. Any early lift should come from the intimacy of small rooms, not a hidden bonus for young bands.
- **Illustrative crowds:** gig 1: 25, 3: 35, 5: 50, 8: 70 (first packed pub), 12: 110, 16: 150 (a meaningful sell-out), 20: 180-220.
- **Built (T136, T137)** and measured in reports/early-career-2026-12-15.md. No conversion lift added. The two brakes on word of mouth (regulars talk less; talk needs a record to travel beyond the live circle) are Claude's, to keep gig-only careers from running away; not yet reviewed.

### Seven scenes (ChatGPT via Yaniv, 2026-12-16)
- **Every scene should have an enjoyable beginning.** Scenes may differ in how far they can go, not in how hard it is to fill the first pub. Choosing prog is an artistic identity, not the highest difficulty.
- **Attendance fatigue is approved,** separate from setlist fatigue and from disappointment: it lowers the urge to buy a ticket, never the love. Rolling two months, nearby venues only, newly won fans exempt for a while, launches and special shows overcome some of it, devoted fans resist but don't come weekly, gaps restore it. (Built: launches. Other "special shows" not yet.)
- **Word of mouth without records:** smooth diminishing returns, no threshold (it already is a smooth curve).
- **No early conversion bonus.** The conversion curve was investigated and left alone: venues and the new-song penalty were the causes.
- **Five-year simulations wait for the economy.** Short matched-band tests first.
- **Flops (Yaniv, 2026-12-16):** the rule stays: a song can flop because of the crowd, a hidden per-career draw, or being unknown, however well it is played.
- Measured in reports/seven-scenes-2026-12-16.md.

### Records and money reviewed (ChatGPT via Yaniv, 2026-12-16)
- **Hits: fix how often, not how big.** An exceptional song may become enormous; those are the game's best stories. Not wanted: huge hits as routine, more releases as a guaranteed lottery win, promotion giving lasting popularity to songs nobody likes, one hit making every later money decision irrelevant. Don't flatten extraordinary careers to fix average ones.
- **Money never blocks an audience already earned.** A band that can fill a 3,000 hall but can't front GBP 18,400 gets a promoter: promoter-backed gig (low risk, smaller share) or self-promoted (real risk, more to earn). A simple version now, the full promoter system later.
- **Catalogue income is a main reward of a big discography.** An album earning more in year two is fine in a growing career, suspicious during total inactivity, a bug if it happens almost always. Check all three.
- **Merch stays fairly generous:** it rewards niche bands with devoted fans.
- **Six money careers to simulate:** DIY punk band (do cheap recordings and gigs sustain it?); ambitious prog band (can it gradually afford elaborate productions?); indie cult favourite (does catalogue income fund the next albums?); studio-first artist (can it establish itself without constant gigs?); breakthrough pop artist (can it reinvest into something much bigger?); established band with a failed album (does the catalogue carry it through?).
- **Principle:** keep exceptional success, meaningful money decisions and several routes up; don't balance every career to the same middle.

## Hits reviewed, the size of success (Yaniv + ChatGPT, 2026-12-16)
- **Hit frequency is right for now:** 1-2 songs per 100 past 500k a week, million-play weeks still possible, unpromoted punk and prog songs can become cult favourites (reports/hits-2026-12-16.md, T140, T141). Leave the remaining balance settings alone and move on to the economy; more isolated tuning risks becoming counterproductive.
- **Songs and albums feed each other honestly:** single -> album, album track -> single, and fans replaying favourites all make plays; none may keep creating new unique listeners or multiply word of mouth (T141). A big play count in a small scene is not wrong in itself: repeat listening is normal.
- **Ordinary singles should add up** even when none is a hit (a known song at gigs, listeners outside London, catalogue income, help for the next release, closer fans). Check it in T133, don't tune it now.
- **Watch later, don't change now:** the fixed 60% word of mouth beyond the band's circle (womBeyond). Very accessible songs should ideally cross it more easily than niche ones; revisit once promotion, radio and labels interact with it.
- **Size of success is its own question, separate from how often.** Indie doesn't mean a small career: local following, cult, established indie, major alternative, international breakthrough, global star are all possible trajectories in one scene. Arcade Fire remarkable, Radiohead possible, a rare outcome truly extraordinary, not just slightly above average.
- **The world gets much bigger when it goes international (S5),** not before. Today's ~500k indie world caps careers; the 10x (or larger) world test comes with international audiences.
- **CareerSim reports size too** (diagnostics, not targets): lifetime plays per song and album, catalogue after 5/10/20 years, yearly listeners at the peak, albums past 10M/100M/1B, where careers end on the ladder.
- **Simulate a lot:** every system gets GigSim runs showing how careers actually play out, especially how money, fans, gigs and records feed each other; heavy runs overnight, one at a time.

## S6 the music industry, grilling round 1 (Yaniv + ChatGPT, 2026-12-16)
Questions: specs/S6-industry-questions.md. **Spirit of S6:** this is where the player decides what kind of career they want, not just a source of money: "not just what's best for your career, but what feels right for your band."
- **Q1 What labels give:** money, reach and doors (better odds, never guarantees), **plus credibility and an established audience and identity.** Every label has its own name and identity: musical tastes and specialities, reputation per scene, geographical strengths, an artist roster, promotional resources, appetite for artistic risk. A respected small indie can give scene credibility with little money. Choosing between two indies should be interesting beyond the advance.
- **Q2 Independent / indie / major:** different shapes, not a ladder, **with variation inside each kind**: a supportive major can give more freedom than a struggling small label. **The bigger and better-selling the band, the more freedom a label gives.** Relationships change across a career (independent, major breakthrough, back to independence).
- **Q3 Who spends label money:** the player, from an **agreed project budget** (e.g. GBP 50,000 for an album), choosing between producer, studio, videos, radio, a longer session; the label's expectations are part of the deal knowingly accepted. **Job 2 (money): record who paid each cost; no contract accounting yet.**
- **Q4 Funding without a label:** yes, **crowdfunding especially**: it gives devoted fans a purpose; 3,000 loyal fans can fund more than 30,000 casual listeners. Pre-orders follow real demand and are never a repeatable source of free money before delivering. A campaign can be a career moment in itself.
- **Q5 Producers:** individual personalities, not levels. Philosophies: raw and immediate, meticulous, atmospheric, song-focused, experimental, intimate; plus **self-produced**. Fit beats prestige: a famous producer who clashes with the band's vision can add less than a cheap one who gets the material. Producers change reception and history only, never the audio or the chart. Studio levels stay three, a producer sits beside them.
- **Q6 The team:** yes but lightweight, characters in the story, not contract management. Manager: long-term, a share of relevant income. Booking agent: commission on the gigs they arrange. Publicist: hired per release or campaign. (A manager who believed early and stayed into the stadium years is the kind of detail wanted.)
- **Q7 Studios and distribution:** named studios for immersion; specialities and reputation later, never a second production system. Distribution mostly behind the scenes: its consequences matter, its paperwork doesn't.
- **New: label pages,** like clubs in Football Manager: current artists, musical direction, recent releases, reputation, relationship with the band. A player can admire a cult label for years; its offer can mean more than a richer major deal.
- **Real labels too (Yaniv):** real labels (Matador, Sub Pop, 4AD, ...; and the majors: Sony, Universal, Warner and their imprints) alongside made-up ones.
- **Label requests are THE central label mechanic (Yaniv + ChatGPT; replaces round 2's draft Q11):** the relationship is an ongoing negotiation between artistic ambition and commercial expectation. Depending on the label's personality, the contract and recent success, a label asks: a more accessible lead single (often a **specific song from the repertoire**), a shorter punchier album, a proven live favourite on the record, a return to the debut's sound, a particular producer, a delivery date, another single instead of vanishing into the studio, or (an ambitious indie) something more distinctive or experimental. The player chooses: **obey** (full backing), **compromise** (e.g. your single first, theirs second), or **defy**. After defying, the label may back you anyway, cut money or promotion, delay commitments, renegotiate, decline its option, or drop you; or you leave yourself (possibly with contractual consequences); or you part by agreement. One disagreement never wrecks a healthy relationship.
- **Neither side is always right:** obeying can give your biggest hit or a regretted flop; defying can fail or become the defining masterpiece. Labels have informed opinions (their taste, your numbers), never access to the simulation's future.
- **Four relationship factors:** trust (in your artistic judgement), commercial confidence (will investing pay off), artistic alignment (does your direction still suit them), leverage (your bargaining power from success; tiny for an unknown band, large after three hit albums).
- **Labels can defend you:** fund another record after a loved flop; sign you to become more experimental. This gives labels character.
- **History remembers it:** "the record that ended their first label deal", "the breakthrough their label opposed".

## S6 the music industry, grilling round 2 (Yaniv + ChatGPT, 2026-12-16)
**Guiding principle: signing a label introduces a new relationship into the band's story, not a higher level of the game.**
- **Q8 Real and made-up labels follow the same rules.** Any label can drop artists, withdraw support, interfere, mishandle a release, offer bad contracts, neglect smaller artists, replace supportive executives with colder ones, struggle or collapse, fall out with artists. These are fictional developments in the save, not claims about real companies. Bad behaviour emerges from circumstances, personalities and relationships, never as assigned villains. **This overrides S4's real-names rule for labels in this personal game;** revisit only if the game is ever released publicly.
- **Q9 25-40 labels, real and made-up,** each with musical identity, regional strengths, money, cultural credibility, risk tolerance; two similar-size labels feel meaningfully different. Real artists appear on a real label's roster only where the history is real.
- **Q10 Advances** are recouped from the band's share of the relevant record income, per contract; never from unrelated earnings unless agreed. Unrecouped is never personal debt. **Recouping is a career milestone.**
- **Q11** see "Label requests" above (round 1): accept, compromise, refuse; isolated disagreements don't do serious damage.
- **Q12 Contracts:** one-album deals with renewal options common, especially early; longer commitments for better terms or more investment. No contract traps the band or forces unwanted releases. Exit conditions clear before signing.
- **Q13 Rights:** labels keep their agreed share of recordings made under them; independent recordings untouched; no extra penalty for leaving. Reversion can be negotiated at signing, later, or come as a rare event.
- **Q14 Deals** come from live shows, releases, critics, audience growth, recommendations and musical fit; the band can approach labels it wants. Some labels take chances on unknowns. Interest grows over time.
- **Q15 Crowdfunding:** one campaign per recording project, mainly established and devoted fans; money reserved for that project. Short of the target: top it up, shrink the budget, or cancel and refund. Long delays hurt goodwill, never end a career.
- **Q16 Label opinions** are informed but imperfect: their taste and commercial philosophy, songs they've actually heard, observed live and record reception, the band's audience and history, critics, expected audiences, some uncertainty. Never hidden song values or future results. Labels genuinely disagree: a mainstream label picks the biggest chorus, an adventurous indie the seven-minute closer.
- **Negotiation (new), lightweight:** budget, royalty share, creative freedom, rights, length. The label accepts, counters or withdraws; leverage and competing offers decide.

## S6 the music industry, grilling round 3 (Yaniv + ChatGPT, 2026-12-16)
- **Q17 Real and made-up producers and studios,** with philosophies, reputations, fees and availability; ordinary professional disagreements with real producers are fine in a save. **Musicians who produce count too** (e.g. one of the band's heroes producing its record). Famous producers get easier to reach as the career grows; **self-producing stays a genuinely viable choice at every stage.**
- **Q18 Producer fit is a real benefit, not cosmetic:** a producer who understands the music improves its chances of connecting with its intended audience; a poor choice can hurt (raw punk: urgency; shoegaze: atmosphere; intimate folk: emotion; prog: complex arrangements; pop: accessibility and impact; experimental indie: unconventional ideas). Fit is NOT just matching the current genre: hiring a different approach to reinvent the sound is legitimate. Three separate factors: **performance** (how you played), **recording resources** (enough for what the songs need), **producer contribution** (how well they realise your direction). A great producer is a noticeable advantage, never a guarantee. Producers change reception and history, never audio or chart.
- **Producer history:** relationships are part of the band's story (three albums together, someone different for the experimental fourth, the reunion). **Producers are artistic collaborators, not stat bonuses.**
- **Q19 Team cuts** (provisional): manager ~15-20% of relevant income, booking agent ~10% of gigs they book, publicist a fee per campaign. Commissions only on genuine band income, never recording budgets, reimbursements or pass-through money. Every hire has a tangible benefit; hiring everyone is not automatically best.
- **Q20 Booking agents:** better deals, larger venues, international support slots, introductions to regional promoters; **geographic and musical specialities** (great in European indie, less use breaking America). **Promoter-backed gigs stay available without an agent.** (Job 2: the band's share is one adjustable number so agents slot in later.)
- **Q21 Syncs and licensing:** fees scaled to the production; an optional publisher pitches the catalogue for a cut; can revive obscure catalogue tracks. Adverts don't automatically cost credibility: audiences react differently and the kind of placement matters (a fitting film can lift a song's reputation; a lucrative advert can divide longtime fans; some won't care). The player always accepts or refuses.
- **Count talk once (T142):** yes, before job 2, as long as it removes duplicate discovery and fan conversion and doesn't limit genuine word of mouth.

## S6 spec approved in principle (Yaniv + ChatGPT, 2026-12-16)
specs/S6-industry.md (T150-T167) goes on the roadmap with these answers to its open questions:
1. **Project budgets are recouped too,** negotiable in the contract; one transparent outstanding balance; no expense counted twice.
2. **The manager takes a cut of the advance,** only from money actually available to the band, never a restricted project budget; never commission twice on the same income.
3. **Made-up labels:** placeholder made-up artists for now; eventually made-up labels can also sign real artists in the alternate universe.
4. **Crowdfunding while signed:** yes, for independently financed projects only (side projects, experiments the label won't fund).
5. **Separate cap for industry characters,** with active vs historical: a producer or manager not worked with for ten years stays in the history and may return.
6. **Telling the producer your intention** (optional, sensible default "let the material speak"): preserve our sound, capture our live energy, more accessible, more atmospheric, explore a new direction, let the material speak for itself. An artistic decision, not attribute matching.
- **Simultaneous label offers** are grouped into one decision to compare, with its own screen.

## Living music world, grilling round 1 (Yaniv + ChatGPT, 2026-12-16)
Questions: specs/LIVING-WORLD-questions.md. **Principle: the player isn't the only artist who can have an interesting career.** Other artists have surprise breakthroughs, failed reinventions, comebacks, collaborations, changes of stature: the band you shared a tiny stage with in Year 2 headlines Glastonbury in Year 7.
- **Q1 Detail levels control detail, not existence.** All artists: persistent popularity, career status, discography, major milestones (look up Pavement in Year 8 and see what happened since Year 1). Spotlight artists: detailed release runs, reviews, news. Artists connected to the band: richer relationships and shared history.
- **Q2 Real artists follow the same rules as labels:** succeed, decline, reinvent, split, reunite, as fiction in the save. They may release their actual songs that aren't in the library; the only restriction is never linking a real artist to a song the band adopted as its own.
- **Q3 Charts:** global singles and albums weekly, scene singles and albums weekly, country charts weekly once geography exists, year-end charts, permanent historical records. Every song keeps its peak, weeks on chart, weeks at number one, forever in the discography.
- **Q4 Competition without stealing fans:** another great album never makes fewer people like yours. Competition is natural through chart positions, festival slots, awards, press attention, radio, competing shows the same night in the same city (Radiohead out the same day: less press, same liking). Direct competition for listeners stays an optional rule.
- **Q5 A permanent Music World section:** charts, news, artists, labels, new releases, festivals, year-end lists and awards. Explore it for twenty minutes or ignore it; what matters to the career surfaces on Home.
- **Q6 The world exists with history:** a hidden warm-up year fills the charts, and established artists start with real stature, history and older catalogue (Bowie never feels newly generated). World statistical records start in Year 1, kept apart from artists' backgrounds.
- **Q7 Artists must keep releasing (biggest concern).** Priority: real songs outside the library; real album titles and track groupings where possible; standalone singles when album data is thin; rediscoveries, compilations, reissues; new made-up artists with made-up releases. Avoid inventing albums named after singles. Grow the world catalogue (titles and album groupings are cheap to gather; no rating needed).
- **Q8 Best-of-year lists and awards, yes:** distinct publications and awards with their own identities; none is objective quality (the hit album wins nothing, the experimental fourth wins a prestigious prize). Real award names are fine in this private universe.
- **Q9 100x world, but not 100x results.** The headroom exists, but reach grows geographically: local, national, international cult, international mainstream, global. A London band can be unknown in Japan, then catch on there after a release. The local share of listeners emerges from actual geographic reach, not a fixed 15%.
- **Q10 Beyond your scene:** a general audience exists. Prominence opens it, and so can an unusually accessible song spreading organically or virally from an unknown band. Mainstream success never requires dropping your identity: a challenging band can get huge making challenging music.
- **Q11 Monthly listeners** = unique people across the whole catalogue over a rolling period, never a sum of per-song listeners. Shown with career streams, largest audience, highest-charting album, strongest market, popular songs. Lifetime achievements stay visible when listeners fall: a legendary band silent for seven years never looks insignificant.

## World discographies and the per-save world (Yaniv + ChatGPT, 2026-12-16)
- **Alternate discographies from real songs, grounded in reality** (the same thing the band does with its own songs). Real artists release only real songs outside the library. Album titles: (1) the artist's real album title where practical (e.g. Wowee Zowee from its available songs; if the library owns nearly all of an album, use something else), (2) a song title from the new tracklist, (3) a short distinctive lyric phrase from one of its songs, (4) occasionally self-titled. **No invented titles unrelated to the music.** Tracklists and singles are generated per save (an obscure song can become the artist's defining hit); release dates, reception and history are simulated; artwork existing where fitting or generated. A title track is slightly likelier to be a single, never automatically.
- **Research per song, not per album:** each world song carries artist, title, original album and release kind (album, single, B-side, EP, non-album) and 1-3 title candidates; the sim picks the title from the songs actually on the record. Lyric candidates must sound like album titles, fit the artist, be distinctive, really appear in the song, and not be a famous album title by someone else; instrumentals give their song title.
- **Artists that run out of songs** use B-sides, EP tracks and obscure recordings first, then become catalogue artists: tour, headline, reunite, retire. New made-up artists gradually fill the world.
- **Master database vs the active world:** a timeless universe (all eras at once), but each save loads only part of it. Illustrative sizes: master artist database 1,000-2,000+; active real artists per save 150-250; prominent at the start 20-40; spotlight about 40 a year; made-up newcomers generated over time. The roster is seeded at career creation with spread across genres, countries and fame. Artists enter and leave over the years (retire, go inactive, reunite, return, new real artists join, made-up newcomers rise), so Year 15 can look very different from Year 1. Real stature shapes a starting reputation and potential, never the whole fictional career: Radiohead can be huge in one save, near a breakthrough in another, absent in a third. Every new band meets different artists at festivals, on labels and in charts.

## Living music world, grilling round 2 (Yaniv + ChatGPT, 2026-12-16)
**Principle: the career ladder describes the simulation's outcomes; it never controls them.** No hidden cap on what an indie band may reach, no secret roll for "allowed to become Radiohead". The question is which artistic and strategic decisions, with exceptional songs and good fortune, get a band there.
- **Q12 Grow the world catalogue:** yes: real songs outside the library, original albums and track groupings, singles, EPs, B-sides, and short lyric phrases as title candidates (see "World discographies"). Only a subset of the master artist database loads per save.
- **Q13 One chart yardstick:** other artists don't get the band's audience model, but their results are in comparable weekly numbers; **charts emerge from the actual weekly results of all releases**, never assigned positions, so old songs can re-enter.
- **Q14 Other artists' careers:** a yearly step for general direction, **plus immediate reactions to big releases and events** (a worldwide hit in February changes things in February).
- **Q15 Success targets (replaces the draft table; diagnostics, never quotas):** for a capable player actively pursuing major commercial success over about ten years: established national act 80-95%; internationally established 60-80%; major international breakthrough 40-60%; global star 20-40%; one of the biggest bands in the world 10-20%. 0.2% was far too rare for a personal game played a handful of times. Ambition, investment and decisions must clearly shift the odds: great songs, the right singles, fitting producers, a devoted audience, a supportive major, reinvesting success into bigger campaigns. Luck decides when and how the breakthrough comes, not whether it's allowed. The top is reachable through sustained success over several albums, not only one lottery hit. A band deliberately making inaccessible experimental records has lower odds at the very top, not zero. Coldplay is difficult, not practically impossible; a moderately successful international band is attainable for most players who pursue it. **CareerSim measures the ladder at years 1, 3, 5, 10 and 20, per strategy.**
- **Q16 Geography before S5:** rough regions first; the home-market advantage stays meaningful; the architecture allows choosing another home city later; the fixed 15% London share goes.
- **Q17 Viral jumps, three different things:** a sudden hit (a big, temporary audience), a breakthrough (a real share of it becomes fans), a transformation (long-term stature changes). Most viral hits aren't permanent; some change everything.
- **Q18 After the peak, no fixed percentage:** a viral hit can collapse, a cult record keep nearly all its audience, a classic grow bigger twenty years on. Longevity emerges from attachment, rediscovery, cultural relevance and new generations finding the band.
- **CareerSim's question changes (Yaniv + ChatGPT, 12-16):** not "what share of bands become global stars?" but "how much more successful is a strategically excellent player than an average or careless one, and can each reach the ambition it pursues?" Every check compares player quality (excellent / average / careless) and ambition (global stardom, critically acclaimed cult band, ...). See SPIRIT 8.

## Living music world, grilling round 3, final (Yaniv + ChatGPT, 2026-12-16)
- **Q19 The whole player library is protected by default.** No song is ever reserved for another artist in a normal save. How much eligible material an artist has guides its role (flexible, not thresholds): 50+ songs fully active, several album cycles; 20-49 active, drifting toward catalogue activity; 5-19 occasional EPs, singles, comebacks; 0-4 mainly touring, legacy, dormant, or absent from that save. Legacy artists (The Beatles) can still headline, make news and influence others; their catalogue activity never establishes ownership of a song the band adopted or reserved.
- **Shared catalogue: an optional save setting, a deliberate challenge.** Other artists may gradually claim unadopted library songs as they release them (nothing reserved at creation). Declaring a song part of the repertoire protects it; hearing that another artist is about to release one you were considering is a real decision. Adopted songs are always protected in both modes.
- **Master artist database:** built independently of the library, but not a pure Last.fm popularity list either: historically important acts, niche cult artists and different generations must be represented. Lyric title candidates wait until the full discographies are ready.
- **Q20 Geography makes different careers:** arenas in Britain and clubs in America, enormous in Japan, strong in Europe only, a legend at home and obscure abroad. It creates strategy (a profitable home arena tour, or losing money to build North America). Differences emerge from taste, exposure, promotion, touring and breakthroughs, never from assigned limits; a national star can go global by pursuing it.
- **World map (Yaniv's idea), a major part of the Audience screen, not only the tour planner:** colour-coded by country, with views for monthly listeners, market penetration (relative to the country's size), growth, and live demand. Selecting a country shows listeners and trend, local stature, biggest song, first performance there, estimated demand per city, and why (e.g. strong press there). **A historical map** shows the following year by year, so the spread from London outward becomes part of the band's history. (Extends T124.)

## Word of mouth slowdown switched off (Yaniv + ChatGPT, 2026-12-16)
- **womBeyond = 1.0** (was 0.6). It was introduced for a problem mostly caused by counting listeners twice; with T141 and T142 in, it only punished songs for succeeding. The 1.5 songs per 100 past 500k a week is an observation, **not a target**: a player pursuing commercial success well should beat it clearly.
- **No more hit-frequency tuning** until the economy, the industry (S6) and international audiences (S5) are in; they bring the natural resistance.
- **Folk and metal (important, for T133, leave alone until then):** fewer mainstream hits is fine; records doing much less for their own audience is not (typical album x1.09). A successful metal album must be able to transform a metal band's career even with modest streams. Investigate: audience penetration (do good records reach a comparable share of their intended audience?), devotion (do loyalty, catalogue, merch and concert demand make up for smaller numbers?), international reach (small local scenes add up across countries, metal above all). Never boost their streams just to equalise; **making excellent records is a powerful career strategy in every genre.**

## Tickets and what money is for (Yaniv + ChatGPT, 2026-12-16)
- **The venue gives capacity, facilities and credibility, not an audience.** Pubs: regulars, curious newcomers and fans. Small music clubs: scene regulars, people discovering music, ticket buyers. Established venues: mostly ticket buyers. Theatres and arenas: almost entirely the artist's own demand. Regulars are never a guaranteed weekly audience for the same band.
- **Nobody headlines the same city every week.** Tiredness follows how many local fans came lately, how big a share of the following that was, and whether there's a reason to return (album launch, reunion, anniversary). Different cities each week is fine. Playing often is rewarded; selling out one city forever is a simulation bug. (T144.)
- **No rent, salaries or living costs, ever ("this is not the Sims").** The money shown is the band's fund for its career. A band that only gigs and saves up is fine. Never invent drains to keep a band poor.
- **Ambition costs money, and grows with the career:** the first recording, then an international campaign, then a huge world tour. Established bands need things worth buying: studios, producers, promotion, videos, publicists, tours, live production and crew, physical and deluxe releases, self-promoted concerts, big artistic projects (iconic studio, double album, concert film, box set, a loss-making tour to build a country).
- **Promotion is the biggest expense,** scaled by reach. Illustrative: local single GBP 250, specialist indie press 1,500, national album campaign 10,000, North America 30,000, worldwide launch 100,000+. Makes labels attractive.
- **Show promotion (Yaniv):** spending on a show brings more people, above all newcomers who aren't regulars or fans yet. Part of T131.
- **Tours cost money (Yaniv):** transport, accommodation, crew, production, bundled into one tour cost with a stripped-down or elaborate choice; no managing individual staff (S5).
- **Equipment and rehearsal rooms:** optional, lightly. Home rehearsal is always free; no durability or repairs. Nothing here touches YARG scoring.
- **Gigging alone has a natural limit (Yaniv):** a band can gig forever, spend nothing and pile up money, but without records or spending its income and reach level off. Growth past that comes from recording and investing. (The gigs-only plateau after T144 is intended.)
- **The economic loop (Yaniv + ChatGPT):** play shows -> local following -> money -> recordings and promotion -> new listeners -> bigger shows or new markets -> bigger ambitions. Stopping at gigs is a fine local career that slows down. Promotion buys exposure, not fans; GBP 50 should matter to an unknown band while an established one needs far more; an exceptional record can still break out with no promotion at all. T131 approved, then the full economy simulations (T133).

## Pacing releases, and touring as part of the album cycle (Yaniv + ChatGPT, 2026-12-16)
- **Releasing more music must not automatically mean more success.** No production line of albums; a meaningful discography. But no hard limit (never "one album a year"): exceptionally prolific artists stay possible. Natural tendencies, not quality modifiers.
- **Four things pace it:** (1) making a record takes calendar time (rehearsing, recording, artwork, organising the release), even when its sessions are simulated; (2) the audience's attention is limited, so records close together compete and each needs time for its own life; (3) campaigns need breathing room, the same people tire of them, and a growing single deserves months; (4) anticipation has value: after a year of touring, the second album should feel like an event.
- **Rough shape by gap:** 1 month = heavy competition; 3-6 = some overlap, a fertile period is possible; 12-18 = each album has its time; 2-4 years = more anticipation if interest lasted; 5+ = comeback excitement, less visibility meanwhile.
- **Touring is a major part of the album cycle and takes time (S5).** A typical cycle: develop songs (months 1-3), record (4-5), singles and promotion (6-7), album (8), tour it (9-15), next record (16-18). Not mandatory stages: overlap, skip the tour or release more often. The real choice: record again, or spend six months making the most of this album?
- **What touring gives:** a longer life for the album, more catalogue listening, new markets, closer fans, and sometimes an overlooked album track turned into a hit.
- **CareerSim after S5:** real tour schedules and travel days, so a band can't record and gig without calendar conflicts. Much of the pacing problem may solve itself then; don't add a stopgap first.
- **Benchmarks:** an album every month, six months, year and two years; singles then an album (then with a supporting tour, once tours exist). Singles get a fair test: the same album, day and budget with no singles, with two on the same money, and with two on extra money. Singles needn't always win, but need a clear purpose.
- **Playing every song and simulating mastered ones must stay equally good careers** (T133: about the same after five years; roughly 500 songs played by hand instead of 3,300).
- **Shared attention comes first after T133 (T146),** before any other release balancing: discovering the artist is different from discovering a song; a new release doesn't get a whole new public; publications, radio and word of mouth are shared too; an extraordinary song can still break through. Prolific must not become bad: frequent = more material and experiments; paced = more attention per release; touring = stronger live following and catalogue; infrequent = anticipation and concentrated investment. Supporting a good record should beat replacing it at once.

## Touring, second grilling (Yaniv + ChatGPT, 2026-12-16; adds to "Touring and festivals, round 1" and wins where they differ)
- **Order:** geography, bookings, travel and costs now (T100, T105, T106); then shared attention (T146); then touring's effect on listeners and releases.
- **First version:** home city, away gigs, the player's own tours, the tour summary. Festivals and support tours second.
- **A tour normally promotes something.** Creating one asks what: a new album or EP, a successful single, an older album's anniversary, the catalogue, or a comeback or reunion. It shapes promotion, what the crowd expects and what people discover afterwards. Playing the whole album is never required; playing its songs keeps it alive. Every album's history then has its singles, reviews, tour, performances and legacy.
- **Tours have an identity:** a name, the release, artwork, and a permanent page in the band's history (dates, cities and countries, total attendance, setlists, earnings, notable nights, where it grew the audience). "North American Tour, 18 dates, our first attempt to break America." A chapter of the band's autobiography, not a fan machine.
- **Simulated nights:** up to half of a tour's nights to start with, then adjusted after Yaniv has really played a couple of tours. Always played: opening night, closing night, live debuts and particularly important gigs. The player picks the others. First visits to a city don't need playing. Simulated nights use mastered songs already played live, with no penalty against the player's usual level. Neither homework nor a game of pressing Continue.
- **Production, one choice per tour:** in the van (affordable, intimate), with a crew (larger professional touring), full production (ambitious headline tours). It justifies bigger shows, higher ticket prices and some excitement; it never raises demand by itself and never saves a bad set. A stripped-down theatre tour can be wanted more than an arena spectacle.
- **Tour promotion:** one budget, editable per city. The suggested split follows the tour's objective: fill the shows, develop new markets, or promote the record. Not automatically towards the least-known cities: consolidating a growing market is often better.
- **Promoters abroad** carry a show's risk when they have a reason to believe in the band (listeners nearby, a good last show, press). Travel is still the band's. Estimated costs are shown before committing. Losing money on 300 people in a new country can be a brilliant decision.
- **Making a record takes time by what it needs:** new recordings and their demands, not a fixed length. Songs already recorded (earlier singles) save time. EPs and home recordings stay quick. The band can tour while a finished record waits for its date.
- **What touring does for a record:** people who hear a song live look it up, local radio and press notice the band in town, and the record keeps more of the public's attention. Never a flat multiplier.
- **France is its own region.**

## Setlist variety and extra nights (Yaniv + ChatGPT, 2026-12-16)
- **Devoted fans care what you play; casual listeners don't.** Casual: the hits. Established: hits, album tracks, new material. Devoted: deep cuts, B-sides, forgotten favourites, unexpected returns.
- **The same set only matters to people who have already seen it.** Playing one set all round a tour is fine (nearly everyone sees it for the first time). Playing it again in the same city or venue slowly lowers devoted fans' excitement and how often they come back. They never love the band less for it. Strongest on repeated nights at one venue.
- **Rewarded:** a song not played for years, a loved B-side, songs from an overlooked album, a different encore, an unexpected live debut, going back to a neglected era. A good reason to master more than the hits.
- **Extra nights:** when a show sells out, the promoter may offer another date. Risky: selling out in hours isn't the same as selling the last ticket that afternoon. The second crowd is people who missed out, newly interested listeners, devoted fans coming twice, and whoever promotion brings. The offer shows the estimated crowd and the money at stake.
- **"Two nights, two setlists"** can be announced, which gives devoted fans a reason to buy both.

## Support and co-headline tours (Yaniv + ChatGPT, 2026-12-16; adds to S5 "Support tours")
- **Three kinds of tour:** your own (your fans, 60-120 minutes, your risk, full control), support (mostly another band's fans, 20-45 minutes, little risk and little money, discovery), co-headline (both followings, 45-75 minutes each, shared costs and risk).
- **Support offers range from one gig to a whole tour.** Offers come from musical fit, reputation, connections and personal relationships; the player can also ask an artist or a promoter. A short set is a real choice: the easy songs that win strangers, or the ones that say who you are.
- **A support crowd didn't come for you (Yaniv).** Many arrive late, talk or queue at the bar; they're harder to win over than strangers at your own show, and unfamiliar or difficult songs lose them faster. A big crowd is a chance, not a pile of new fans: most leave liking only the headliner, a close musical fit helps a lot, and a truly great set is remembered.
- **Co-headline tours** suit bands at a similar level: shared production and travel, and places neither would fill alone. Who closes can alternate, follow each band's strong cities, or be the same length all the way. **Overlap matters:** two bands with the same fans don't double the crowd; a fitting band with different fans introduces each to the other's.
- **The player can take a support act too.** An unknown band you took on the road may become much bigger than you.
- **Shared tours stay in both bands' histories** and are remembered: support someone early, invite them to share a bill ten years later.
- Built in the second touring stage, with festivals (needs the artist roster; relationships deepen with the living world).

## Touring, second grilling, round 2 (Yaniv + ChatGPT, 2026-12-16)
- **On a simulated night** ordinary things happen (sell-outs, new fans, money, a song going down well). The truly memorable nights, and a song's big breakthrough on stage, only happen when the player plays.
- **Whole-show simulation is for tours of four or more dates.** Single gigs and home shows keep the two-song minimum. Real residencies could qualify later.
- **Nights that must be played:** opening, closing, live debuts, the first show in a new country, and a real step up in venue size (200 to 220 is not one; placeholder: half as big again as the biggest so far, or the next venue tier). They're marked in the planner, with the playing time the tour asks for.
- **Touring the catalogue** has no penalty, just less excitement, press and promoter interest than a new release. **A comeback is absence from the stage,** not from the studio: a band that tours constantly without new records isn't coming back, and one that hasn't played for years is, even if it released records meanwhile.
- **Tour posters:** made from the album cover, name and dates, or the player's own image. Catalogue tours use band artwork. Support and co-headline tours show the other artists with the right billing.
- **Changing a booked tour:** dates can be added (gaps, extra nights, more at the end), limited by free venues, demand, travel and money. Dropping a date costs a fee and goodwill in that city, less with more notice.

## Festivals (Yaniv, 2026-12-16; adds to "Touring and festivals, round 1")
- **Festivals are a major part of touring** and join the first touring version: trying for a slot, playing the set to a moving crowd, the lineup poster, the festival's history with the band. Big invitations, last-minute slots and backstage stories come with events (S4).
- **They match the real ones:** roughly their real dates, so mostly summer, and each with its own identity.
- **Two ways in:** the festival offers a slot, or the band tries for one itself. Any festival can be tried, not only small ones (replaces the spec's 15,000-a-day limit); the bigger it is next to the band, the lower the odds, and a "no" means not until next year's edition.
- **Festivals are part of tours, above all summer tours (Yaniv).** A summer tour is built around its festival dates, with the band's own shows on the days between. The planner suggests festivals along the route (by date, distance and fit) and cities to play between two of them, and shows which slots are confirmed, waiting for an answer or only hoped for. A tour can be booked while answers are still out.
- **Tour planning is the player's own, on a screen, free.** Later (S6) a good booking agent or manager can draft a whole tour to change or approve; optional, and planning by hand is never worse (Yaniv).

## Where fans live (Yaniv + ChatGPT, 2026-12-16)
- **The home city is left out when its region's fans are spread over cities.** Fans counted in a region's pool all live outside the band's home city, so a city's share of that pool is its gig-goers over the region's gig-goers without the home city. The rule is for whichever home city the band has, never a London exception. Home shows are untouched.
- **Geography follows where a scene is strong, not population alone.** A punk band may be big in Manchester and Berlin; another band gets a completely different map. (Regions' listeners and cities' gig-goers are already per scene, and each band has its own pull per region; the numbers are estimates to improve.)
- **Living in a city and coming to a show there are different numbers.** People from surrounding towns travel to a show without becoming that city's fans for good.
- **The choice geography should give:** go abroad where a small following is promising, or build the cities near home.
- Note for T103 (not decided): how many fans the home region's pool gets is still worked out from the whole region's listeners, home city included, so that pool may be too big. T103 places listeners properly and should settle it.
- **A band's own pull per region is a head start, never a ceiling.** A band may take off in Germany for no clear reason, and the player can still build America with steady touring and promotion. T103 must keep it that way (with a test: the same touring and promotion in a weak region overtakes an untouched strong one).

## Real artists from the wider world (Yaniv + ChatGPT, 2026-12-16)
- **2,500 well-chosen, believable artists** (Yaniv), not an exhaustive database; it can grow later and must not delay the playable game. Filter cheaply first, look up details only for the ones that may be picked.
- **Who to pick:** recognizable major artists in every scene; established mid-sized acts; historically influential artists whose streaming numbers undersell them; different generations, subgenres and countries; smaller acts of today who could become the player's peers. Being in Yaniv's library doesn't matter.

## Version 4: great songs and great sets (Yaniv, 2026-12-17, after the first playtest)

Guiding principle, Yaniv's words: "rewarding musical intelligence, not optimization of hidden formulas. I want to build a set using the same instincts I'd use if I were actually playing a concert, and have the game respond convincingly."

- **Epic songs:** crowds' reference lists get epic branches where they belong (indie "epics & slow builds", rock "epics & long jams"), not in every scene. A prog epic and an orchestral indie epic are different things.
- **Epicness becomes its own attribute.** No universal "standout" bonus: extreme attributes must not make a song better for everybody.
- **Set order is a real part of the strategy:** a well-built set can beat slightly stronger songs played in a poor order, but can't rescue songs the crowd fundamentally dislikes. Several ways to build a great set: momentum (enthusiasm carries over), contrast (a change refreshes attention), continuity (similar songs can belong together), the opener (who the band is, grab attention), the closer (a huge climax or a beautiful quiet ending), familiarity (loved songs anchor adventurous ones). No automatic penalty for two slow songs in a row, and five loud ones in a row can wear people out.
- **The setlist shows each song's character in words** ("Raw, scrappy, energetic", "Bittersweet, climactic guitar solo"): the band knows its songs. Never numbers or how a crowd would take it.
- **Solos:** a performance lift for the player's own instrument only, weighted by the solo's length, notes and difficulty; short solos barely count. Other instruments' solos are part of the song's character.
- **Encores:** yes, and special: only at fitting venues and own shows, only when the crowd is enthusiastic, never guaranteed; the player chooses whether to go back on and which song, not one already played that night.
- **Big rock endings:** a small lift. **Star power:** no part in the career.
- **A song's fame in real life counts for nothing** (Yaniv, 19 Dec): the game is an alternate reality where different songs become hits. A song's standing comes from its own qualities and what happens to it in the save, never from how well known it really is.

## Overplaying a city, after the 8-year road simulations (Yaniv, 2026-12-21)
- **Two different brakes:** audience fatigue (people want to see the same band less often) and promoter confidence (a promoter knows a band can't keep filling the same big room, and is reluctant to book it again soon). Both soft tendencies, never hard limits.
- **Sustainable frequency in one city, by room size:** 50-150 weekly or fortnightly; 200-500 every few weeks; 500-1,500 every few months; 1,500-5,000 a few times a year; 5,000+ once or twice a year.
- **Big shows tire every fan, devoted ones too;** only a new EP or album (not a single) makes a big show an event again.
- **No artificial expenses** to drain the band's money (repeats "this is not the Sims").
- **The goal:** not just less money, but economically sensible decisions that resemble what real musicians do. Exhausting London should push a band to other cities; an album should be a reason to come back.
- **Watch in the simulations:** records against touring income (recording spend looked low, about GBP 10k in eight years); career diversity (some bands rich from records rather than the road); failure (a badly planned European tour can hurt); geography (does an exhausted home city send the band elsewhere); release cycles (does an album reopen exhausted markets).

## Risk on the road, records that can beat it, and sim bands with personalities (Yaniv, 2026-12-21)
- **Big bands play their home city as part of big tours,** not a big room every week. Promoter confidence divides the band's whole demand by how recently it filled rooms that size in that city, so only overwhelming demand brings it back soon.
- **Touring carries real financial risk, but not by inflating costs.** First look at what makes it safe: promoters guaranteeing too much, attendance forecasts too reliable, online popularity turning too easily into tickets abroad, support tours paying too well, merch too predictable. A British band's first American tour can lose thousands of pounds while winning hundreds of fans.
- **Three kinds of tour:** investment (losing money on purpose to build a market), established market (fairly predictable profit), ambitious (could pay very well, risky if demand was overestimated). The player gets enough information to make an educated gamble, never random losses.
- **Records can beat touring.** Several viable archetypes: road warriors (touring, merch, loyal live crowds); cult indie band (acclaimed albums, dedicated fans, catalogue); breakthrough act (one huge single or album); critics' favourite (prestige, longevity, modest sales); mainstream act (mass exposure, record sales, big concerts); slow burners (catalogue discovery, reputation growing over decades).
- **Artistic quality and commercial success stay separate.** A great album can sell poorly, grow a cult and be the band's best earner five years on; an ordinary but very catchy single can pay for the next album.
- **No eras (Yaniv, 12-21):** the world is timeless, not set in any year, so the economics of recorded music don't change over a career. (An idea of money moving from CDs to downloads to streaming from 2001 was dropped: 2001 is only where the internal calendar counts from; the player sees Year 1, Year 2.)
- **Recording budgets:** bigger bands have reasons to spend more in the studio, depending on genre and prestige.
- **Sim bands with personalities:** touring obsessive, studio perfectionist, commercially ambitious, artistically adventurous, financially cautious, irregular part-time, balanced. Different release frequencies, recording budgets, touring ambitions and promotion. Balance the game across different philosophies of being a musician, not against one optimal strategy.

## Recording budgets: a worthwhile choice, not the optimal one (Yaniv + ChatGPT, 2026-12-21; refines T173)
- **Budget per project, not per song:** singles choose their own budget; an EP or album has one budget and one production approach for the whole record (same producer, rooms, engineering, sound). Existing recordings can go on it as they are, or be re-recorded in the album sessions.
- **Three separate scores:** song quality (the composition), performance (how well the band played), production (how well the recording serves the music). Studio money mainly affects production, with diminishing returns and some uncertainty. A superb home recording can beat a mediocre expensive one; a home studio can make a masterpiece.
- **Budget, quality and aesthetic are three different things.** Spending more is not "more polish": a band can pay a lot for a convincing raw, natural sound.
- **Bigger budgets give possibilities, not better results:** more consistent quality, a full band playing together in a room, engineers, producers and extra musicians, room for ambitious arrangements, a faster process.
- **What a record gains from them comes from the songs and the band's identity:** raw, intimate, stripped-back little; garage, punk, lo-fi indie low to moderate; melodic pop and power pop moderate to high; atmospheric, layered, dynamic high; complex, epic, progressive very high. Songs matter more than genre, taken over the whole record.
- **Rising expectations, by identity:** as the band grows, critics and fans (later labels) expect the record the band is known for. A lo-fi punk band is never punished for sounding like itself; a band known for expansive, atmospheric albums can disappoint with a thin one.
- **Studios and, later, producers bring more than sound:** press interest, radio chances, industry contacts, label confidence, more ambitious options. Never guaranteed success.
- **The goal:** a band with GBP 500k recording everything at home should have had real reasons not to, but never be forced. Putting GBP 30,000 into an ambitious second album should feel like an exciting risk, not waste. Daytrip's question is whether its debut is a scrappy, charming independent record or a fully realised statement, not which song gets the better studio.
- **Sims:** wealthy bands get different attitudes to production; some stay fiercely DIY all career, others spend heavily on records.

## One timeless world (Yaniv, 2026-12-21; replaces "World setting per save")
- **No starting modes.** One coherent fictional music universe where artists and songs from every decade coexist. No "Today", no real start year, no all-time fantasy option.
- **The calendar gives the player's own band a history:** anniversaries, release cycles, career eras, changing relationships. It doesn't reproduce real music history.
- **Recording technology and music economics stay broadly the same all career** (no CDs-to-downloads-to-streaming). Internal consistency matters more than historical authenticity.

## Touring risk, built (Yaniv, 2026-12-21; T170)
- **An honest forecast with a range,** unbiased in the middle; wide where the band is unknown, narrow where it has history.
- **Uncertainty is partly shared across a tour and partly per city:** if demand in America was overestimated, several dates underperform together; a whole tour can also surprise upwards.
- **No ceiling on a first visit.** What decides the uncertainty is casual listeners against established local demand, not whether the band has been before. Dedicated fans, local radio success and very popular records there narrow it; a real American breakthrough can sell thousands of tickets first time.
- **Production per tour has artistic sides, not just costs:** DIY van tour (low costs, intimacy, flexibility); professional crew (consistency, reliability, better sound); full production (atmosphere, spectacle, a stronger night for the crowd). Never merely a mandatory expense at bigger rooms.

## Achievements belong to kinds of career (Yaniv, 2026-12-21)

No save is meant to earn every achievement. Many belong to one way of being a band (the touring band, the home-recording band, the band that never leaves its city), and earning them all would take several very different careers. RoadSim's achievement table shows which kinds of career earn which; an achievement nobody can earn in any kind of career is a bug or a missing fact, one that only some careers earn is the design.

## Fans live somewhere, and a campaign chooses where (Yaniv, 2026-12-21)

The map of where your fans are shows every fan, not only those met at gigs: records and promotion win fans in places the band has never played, scattered by where the scene's listeners live. A promotion campaign is either domestic (its fans mostly at home) or multinational (dearer, its fans spread over the countries it reaches); the player chooses. Built so far: record fans placed by each city's share of the scene's listeners (T171). To build with T174: the save keeps record fans per country, and each campaign's reach decides where its fans land.

## Pace of a career: calibration targets, not unlock conditions (Yaniv, 2026-12-21)

For a good, ambitious, actively gigging band. Nothing is locked behind these; RoadSim is tuned towards them.

| Milestone | Typical timing |
|---|---|
| 100 fans | first 3-6 months |
| 1,000 fans | end of year 1 |
| first gig abroad | years 1-2 |
| first American gig | years 2-4 |
| 10,000 fans | years 2-3 |
| major festival appearance | years 2-4 |
| major festival main stage | years 3-5 |
| major festival headliner | years 5-8+ |

- Festival prestige matters: headlining a small regional festival in year two is fine; headlining a major one that early needs an extraordinary breakthrough.
- International opportunities differ: a support slot in Amsterdam is a far smaller step than an American tour.
- Progression is nonlinear: eighteen months to the first 1,000 fans, then 10,000 more after a breakthrough album, is a good career.
- Don't slow fan conversion across the board (records already win few fans for their listens): find which source makes early growth too fast (gigs, festivals, releases, word of mouth) and fix that.
- The early game has plenty of progress; the distance from promising local band to internationally established act must feel substantial.

## Many shapes of career; breakthroughs grow out of exposure (Yaniv, 2026-12-21)

Balance career progression, don't prescribe a trajectory. Possible shapes, none of them scripted: an instant breakthrough (a debut single takes off before ten gigs), a slow build (two albums and years of touring), a second-album breakthrough, a live phenomenon (word of mouth because the band is exceptional on stage), a delayed discovery (an old song finds a far bigger audience). The ingredient: exposure breeds exposure. A single that does well draws radio, press, playlists and word of mouth, which expose it to more people again, so growth can turn explosive on its own, a small chance at any point, never a random "breakthrough year" handed out. A great debut in the first six months may make a band internationally successful that year; a merely competent band doesn't get that automatically. RoadSim reports the 10th, 50th and 90th percentile of each milestone's timing, not one schedule.

## Who comes to a gig, and reliable progress with unpredictable breakthroughs (Yaniv, 2026-12-21)

- The suspicious number is the crowd, not the conversion: 8 fans from 40 people is fine; 600 people a week makes any conversion explosive.
- Three kinds of attendance: own headline shows draw small crowds at first (friends, local awareness, existing fans); support slots put
  the band in front of hundreds of strangers, a smaller share of whom become fans; festivals give big exposure, but the band competes
  for attention. A good support slot is genuinely valuable early on.
- T176: an ordinary decent record with some promotion still builds an audience steadily; the cascade is what turns steady growth into
  exceptional growth, never the only way a release pays off. Reliable progress, unpredictable breakthroughs.

## Real acts' fame: real at the start, then the save's own (Yaniv, 2026-12-21)

- Each real act gets a fame rating (0-100, worldwide, plus Britain and the US) from its real-world standing. It is only where the act starts in a save, and a gentle pull after: the world is an alternative one and goes its own way.
- From then on an act's popularity moves with its own career in that save (releases, breaks, comebacks, splits). A world ranking ("number three in the world") shows the save's live order, not the real one.
- Each new save shakes the starting fame a little, so two saves don't begin with the same top ten, but a small cult act never starts as the biggest band in the world.

## Balancing against a player, and variety over slowness (Yaniv + ChatGPT, 2026-12-26)

- **The player personality is the main balancing benchmark** (paced like Daytrip's first year); the other seven test other strategies and extremes. Daytrip's first year (about 1,265 fans) is good progress: the early game must not get much slower than that.
- **Hours of play, not calendar realism.** Yaniv plays several saves and won't spend thirty hours on each before something exciting happens. A median band need not take five to eight years to headline a major festival. Be conservative about slowing progression overall; adjust after the next real playtest.
- **The problem is sameness, not speed.** Some bands succeeding within two years is fine; nearly all of them following the same path is not. Three saves should feel different and all be rewarding: one builds a loyal following gradually, one has a massive debut single and tours America within a year, one is a brilliant live act whose records struggle at first.
- Keep: the first gigs intimate and modest; the first successful single noticeably changes your prospects; support offers abroad can come in year one if things go well; a genuinely successful debut can transform the band within months; major festivals and big headline shows reachable early in an exceptional career.
- **T176 has three outcomes, not two:** an ordinary release (gradual discovery, steady fans), a successful one (real momentum, stronger sales, better offers) and a breakthrough (accelerating popularity that can transform a career). Not every commercially successful song is a viral phenomenon.
- **New fans versus deeper fans.** Someone who found the band through a record and then comes to a gig deepens their attachment; they are not counted as a new fan again. A great gig can do both (checked 12-26: gigs already count new fans only from people who weren't fans, and promote casual fans to established).
- **Festivals are exceptional opportunities, not routine growth.** Ten thousand people in a field didn't come to see the band; how many become fans depends on musical fit, the performance, the stage, competing acts and familiarity.
- **Reviews:** nearly universal raves worry Yaniv more than mixed commercial fortunes. A verdict should weigh song quality, album cohesion and sequencing, recording and production, fit with the critic's taste, and originality and ambition. Five stars should feel special without being artificially rare for a truly outstanding album.

## Festivals: a break early on, standard later (Yaniv, 2026-12-27)

- Early in a career a festival invitation should feel like an advantage and a break, not something every band gets on schedule.
- From a certain level, most tours and summers are full of festivals: that's standard and fine (RoadSim 12-26: about eight sets a year once established).

## Long promotion, at home or abroad (T174, 2026-12-28)

- A campaign runs up to six months or as a standing monthly budget (stops by itself when the money runs out, never debt). Long is the convenient choice, never the cheaper one: after its first month a campaign tires its own audience.
- Every campaign is domestic or multinational. Domestic fans live at home and national publicity at home runs out of country; multinational reaches fewer people a pound with the world to reach. Word of mouth stays where the following is; playlists and videos reach anywhere.
- Promotion value, measured: modest promotion roughly pays its way; heavy promotion buys fans at a falling rate and doesn't pay back. Kept on purpose (labels, later, are what make big campaigns affordable).
