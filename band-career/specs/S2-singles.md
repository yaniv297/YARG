---
id: S2
title: Singles - recording, releasing, and songs with lives of their own
labels: [ready-for-agent]
status: agreed 2026-12-15 (grilling rounds 1-4, see DECISIONS.md "S2 starts" onwards)
builds on: S1-first-playable.md, S1-rules.md
tickets: BOARD.md (T26-T36)
---

# S2: Singles

## Problem Statement

In S1 a band can only grow by playing gigs. That has a natural ceiling: the same London venues draw the same regulars, and a band that never releases anything can only get so big. That's true of real bands too.

Yaniv wants the part of a career that makes it feel like a career: recording songs, putting them out, and watching each one take on a life of its own. Some singles peak in week one and vanish. Some grow slowly for months. Some get picked up by a DJ out of nowhere. Some find a small loyal following that lasts for years. An old single can come back after a later hit. The player should see their band's story in its discography.

Two things must stay true:
- **Releasing is an artistic decision, not an optimisation.** Mastering a song, paying for a recording and promoting it never guarantee success. An expensive single can flop; a cheap one can become the biggest hit.
- **Nothing is scripted.** The shapes of a single's life come out of the rules, never from a song category.

Money stays simple for now (fixed placeholder prices). The economy is a later stage.

## Solution

A band can record any **mastered** song in a two-day studio session and release it as a **single**, with an optional B-side, on a date at least two weeks later. Live play isn't needed first:
- a **road-tested** single has live evidence behind it;
- a **previously unheard** single is a gamble on the band's own judgement.

After release, every Monday the Sim works out who heard each recording, who liked it, who came back to it, who told others, and who became a fan. The player sees, per song:
- weekly listens, total listens and new fans, on a permanent song page with its weekly history;
- a **popularity** rating that rises and falls with how many people know and care about the song;
- the reception in words.

The player can push a song at any time, including a B-side or an old release:
- **play it live** (often), which sends curious people from the crowd to look it up;
- run a **campaign** (small or big) for a few weeks of reach;
- **pitch it to radio**, where each scene's station decides for itself whether to play it;
- make a **music video**, a slower, longer kind of exposure.

Releases feed back into gigs: some listeners are in London, fans won from releases come to shows, and crowds who know a released song react to it as a song they know.

CareerSim, an extension of GigSim, plays five-year careers with different release strategies over many seeds, to balance the whole loop.

## User Stories

**Recording**
1. As a player, I want to record any mastered song, so that the songs I've worked on can become records.
2. As a player, I want to record a song I've never played live, so that I can save new material for a release.
3. As a player, I want to play a song for real in the studio, so that recording feels like making a record.
4. As a player, I want to record an already mastered song without playing it, so that recording is never a chore.
5. As a player, I want studio takes of an unmastered song to count toward mastery, so that I can learn a song in the studio.
6. As a player, I want a recording to take two days on the calendar, so that it fits into the band's schedule.
7. As a player, I want to keep booking and playing gigs while a release is being prepared, so that the career never freezes.
8. As a player, I want a better take to make a slightly better recording, so that playing well is worth something.
9. As a player, I want a slightly worse take never to ruin a single, so that one missed note doesn't decide a career.
10. As a player, I want to afford my first recording early, so that I don't need twenty gigs before I can release anything.

**Releasing**
11. As a player, I want to release a recording as a single with an optional B-side, so that I can try two songs at once.
12. As a player, I want to pick the release date, at least two weeks after recording, so that I can plan around gigs and promotion.
13. As a player, I want a release-week report in my inbox, so that I know how the single started.
14. As a player, I want every release kept in my discography forever, so that I can look back at the band's history.
15. As a player, I want one recording to stay one song even if it later appears on other releases, so that its history stays in one place.

**How songs live**
16. As a player, I want each single to follow its own course, so that releasing is exciting and not predictable.
17. As a player, I want a single to be able to flop no matter what I spent, so that my choices carry real risk.
18. As a player, I want a cheap, unpromoted single to sometimes become a hit, so that the world feels alive.
19. As a player, I want a song with a small loyal audience to keep being listened to for years, so that a cult favourite counts as a success.
20. As a player, I want word of mouth to carry a song that people love, so that quality spreads on its own.
21. As a player, I want word of mouth to stop when people run out of people to tell, so that nothing grows forever.
22. As a player, I want a song to occasionally be picked up out of nowhere (a playlist, a DJ, a blog), so that breakthroughs happen.
23. As a player, I want a pickup to bring attention, not guaranteed success, so that a song people don't connect with still fades.
24. As a player, I want a song to sometimes find an audience outside my usual scenes, so that the band can cross over.
25. As a player, I want new fans to discover my older singles, so that a hit lifts my whole catalogue.
26. As a player, I want some old singles to stay obscure, so that rediscovery means something when it happens.
27. As a player, I want a song that went down well live to have a better chance as a single, but no certainty, so that choosing a single is a judgement call.
28. As a player, I want releasing many singles quickly to split my fans' attention, so that quantity has a cost.
29. As a player, I want a B-side to sometimes become the song people love, so that the world can surprise me.
30. As a player, I want to promote a successful B-side on its own later, without recording it again.

**Pushing a song**
31. As a player, I want playing a released song live to bring new listeners, so that gigs and records feed each other.
32. As a player, I want playing the same song at the same venues to bring fewer and fewer new listeners, so that pushing a song has limits.
33. As a player, I want playing an old single live to revive it, so that live favourites keep records alive.
34. As a player, I want to run a small or big campaign for any song at any time, so that I can back a song I believe in.
35. As a player, I want a campaign to bring a song to new people who'd probably like it, not only my existing scenes, so that the song can find its natural audience.
36. As a player, I want to pitch songs to radio, so that I can try for airplay.
37. As a player, I want radio stations to choose for themselves, so that a pitch is a chance, not a purchase.
38. As a player, I want a station to sometimes play a song I never pitched, so that radio feels real.
39. As a player, I want to make a music video, so that a song gets slower, longer-lasting exposure.

**Popularity and feedback**
40. As a player, I want every song to have a popularity rating on its repertoire and discography pages, so that I can see which songs matter.
41. As a player, I want popularity to follow how many people know and care about the song, not count points, so that it can rise, level off, fade and return.
42. As a player, I want a song page with its weekly listens over time, so that I can watch its life.
43. As a player, I want the inbox to tell me when something happens to a song (a station adds or drops it, a pickup, a peak, a rediscovery, a crowd singing it back), so that I follow the story without reading numbers every week.
44. As a player, I want release texts to vary a lot, so that the career never reads like a template.

**Gigs**
45. As a player, I want fans won by a single to come to my London gigs, but only the share who live in London, so that a big single doesn't fill Brixton on its own.
46. As a player, I want to see how many fans I have elsewhere, so that touring later has something to build on.
47. As a player, I want crowds who know a released song to react to it as a song they know, so that a hit sounds like a hit live.
48. As a player, I want the first gig where a crowd sings back a released song to be marked, so that it feels like a milestone.
49. As a player, I want a previously unheard single that caught on to get a special first live performance, so that the gamble pays off on stage.

**Balancing (designer)**
50. As the designer, I want CareerSim to play five-year careers with different release strategies, so that the release system is balanced over real careers.
51. As the designer, I want CareerSim to show flops, cult favourites, instant hits, slow growers, breakthroughs and rediscoveries across seeds, so that I know the shapes emerge.
52. As the designer, I want every weekly number of a release to be explainable in the designer breakdown, so that tuning is possible.
53. As the designer, I want every new value in tuning.json, so that balancing never needs code changes.

## Implementation Decisions

Starting values below are placeholders for CareerSim to tune. Every one lives in `tuning.json` under a new `release` section, mirrored in the code defaults (unit tests use the code defaults).

### Data model
- **Song** stays the repertoire entry from S1 (song key, mastery, debut, live reputation).
- **Recording:** one per song per studio session. It holds the song key, the session date, performance quality, studio level and its weekly listening state per scene. A song normally has one recording; re-recording is out of scope.
- **Release:** a type (Single only in S2; EP, album and compilation later), a date, an A-side recording and an optional B-side recording. Listening state belongs to the **recording**, never the release, so a recording that later appears on an album keeps its history.
- **Promotion:** an action on a recording with a kind (campaign small/big, radio pitch, music video), a start date and its price. Several can be active on one recording.
- **Station:** one per scene in S2, named from the scene ("indie station"). State: its playlist (recording, added on, weeks on).
- **Fans** gain a location split: fans won from releases are 15% London (`release.londonShare`), the rest **elsewhere**. Fans won at gigs stay London. Elsewhere fans are counted per scene and shown, and don't come to London gigs.
- Scenes data gains a **world size** per scene (people who could ever hear a song in it). Pop is the largest, prog and metal the smallest, roughly 10:1, tuned in CareerSim.
- Save state additions are sparse, like song reputation: no listening entry means nobody in that scene has heard the recording.

### Recording
- A studio session takes 2 scheduled days on the calendar. Gigs, bookings and rehearsals carry on around it.
- The song must be **mastered** before the recording exists:
  - already mastered: the take can be simulated, using the simulated-slot rule (ability + jitter, capped at the best manual percent);
  - not mastered: the band plays takes for real; takes earn mastery points the same way rehearsal plays do; the recording is made once the song is mastered.
- **Performance quality** comes from the best take's percent, in the same tiers as gig execution, but with **smaller effects**: FC +0.04, ≥95% +0.02, ≥90% 0, ≥80% −0.02, below −0.04 (in appeal points, see below). An FC take must never be the difference between a flop and a hit.
- **Studio level** is fixed in S2 (0). Producer, budget, studio choice and how well the production suits the song come later.
- **Recorded resonance:** a second hidden, save-specific modifier per song, drawn from the seed like live resonance, correlated 0.5 with it (`release.resonanceCorrelation`), with the same spread (±0.06 / ±0.18 / ±0.35 at 70/25/5%). Songs that are great live can be weak on record, and the reverse.
- Price: £400 per single session, A-side and B-side included (`release.recordingCost`). Starting funds stay £500.

### The weekly listening model
Runs every Monday, per recording, per scene s. It separates **people** from **listens**:
- **Aware[s]:** unique people in s who have heard the recording. Never more than the scene's world size.
- **Engaged[s]:** aware people who liked it and still come back to it.
- **Attachment[s]:** how much the engaged care, which sets how often they come back and how slowly they drift away.

Each week:
1. **Exposure** adds up the week's contacts in s from every source: the band's following, campaigns, music video, radio, live play, word of mouth, catalogue exploration and sparks.
2. **New listeners** come only from people not yet aware: `new = (world − aware) × (1 − e^(−contacts / world))`. Contacts hitting people who already know the song are wasted. That's what stops repeat listens counting as fresh exposure.
3. **Appeal** of the recording in s: `wFit × Saturate(Fit(song, s), FitKnee) + recordedResonance + performanceQuality + studioLevel + noise`. The Fit is the same scene taste model as gigs (later the attribute weights may differ between live and recorded listening; not in S2).
4. **Liking share** of the new listeners rises with appeal (a smooth S-curve, `release.likeCurve`). Those who like it join Engaged; the others listened once.
5. **Returning listens:** each engaged person listens a few times a week, more with higher attachment.
6. **Weekly listens** = new listeners + returning listens. This is the number the player sees.
7. **Drift:** engaged people drift away weekly, slower with higher attachment. A small core of strongly attached listeners drifts very slowly. That leaves residual interest for a well-loved song and almost nothing for a song nobody loved. There is no floor.
8. **Word of mouth** contacts for next week come only from **this week's newly engaged** people (fresh enthusiasm), times a share rate that rises with appeal. If each week's new fans of the song bring in more new listeners than drop away, the song grows (a slow grower) until it runs out of people to reach.
9. **New fans:** a share of the newly engaged become casual fans of the band in s (by appeal), split London / elsewhere. Each person converts at most once, because only new listeners can convert.
10. **Song reputation:** London fans who hear the recording become "knowing" in the S1 sense, and their attachment moves with the recording's appeal, so the gig familiarity rules from S1-rules §4.7 apply.

Exposure sources:
- **Following:** the band's fans in s, split across the band's recent releases, weighted toward the newest (the soft attention share). A new single takes some listening from older ones, with no outright penalty.
- **Campaign (small £150 / big £600):** reach that fades over about 4 weeks. Split in hidden proportions:
  - the existing following;
  - **compatible** new listeners: spread over scenes by the song's own fit;
  - **general** exposure: spread over scenes by world size.
- **Music video (£500):** less reach in week one than a big campaign but a fade measured in months; mostly general exposure.
- **Radio:** each station, each Monday, decides whether to add each candidate recording, and whether to drop songs it plays.
  - The add chance rises with the song's fit to the station's scene, its recorded resonance and its current momentum (recent listens, band buzz).
  - A **pitch (£100)** raises the add chance a lot, at every station. Unpitched songs can be added, rarely.
  - Drop chance rises the longer a song has been on and when its listens fall.
  - Each week on a playlist gives contacts in that station's scene.
- **Live play:** when a released recording's song is played at a gig, crowd members not yet aware of it become contacts in their scene, more when the song went down well. Repeat crowds at the same venues are mostly already aware, so the returns shrink on their own. Engaged listeners in the crowd gain attachment.
- **Catalogue exploration:** every new fan the band wins (from any source) produces some contacts for each of the band's older recordings in their scene. An old single that people love will be rediscovered after a hit; one nobody loves stays obscure.
- **Sparks:** a rare, seeded weekly chance per recording of a burst of contacts in one scene (a playlist, a DJ, a radio show, a blog).
  - The chance rises with appeal and momentum, but any song can get one.
  - The scene can be one the band isn't known in, which is how a crossover can start.
  - Each spark makes the next one for the same recording much less likely (`release.sparkRepeatFactor`), and the base rate is calibrated over five-year careers so that many cheap singles aren't a lottery.
  - The spark gives exposure only; what follows depends on appeal.

### Popularity
- Every song has a **popularity** rating (0–100, also in words), shown on the repertoire and discography pages.
- It's computed each week from the people who currently care about the song: engaged listeners (weighted by attachment) plus London fans who know it and like it live, on a log scale against the scene world sizes.
- It is **not** a points total. It rises when more people care, levels off, fades as listeners drift, and can come back. Live play, airplay, streams and promotion raise it only through the people they reach.

### Gigs
- Release fans in London add to attendance like any fans.
- Released songs carry recognition for locals too: the share of the scene's London audience who are aware of the recording. That shrinks the new-material penalty and lets the familiarity term work for locals who like the song.
- The first gig where a released song gets a strong reaction from a crowd that mostly knows it gets a "sung back" line and an inbox milestone. A previously unheard single that has caught on gets a special first-performance line.

### Words and inbox
- Release-week report, then messages only for events:
  - a station adds or drops a song;
  - a spark;
  - a peak;
  - rising or falling past set points;
  - a video catching on;
  - catalogue rediscovery;
  - the first sung-back gig.
- Weekly numbers live on the song page, not in the inbox.
- Many templates per event, with no AI wording, no "landed"/"land" and no "the room" (the Words tests enforce it).

### Designer breakdown
- Each recording's weekly update produces a breakdown: contacts per source per scene, new listeners, liking share, returning listens, drift, word of mouth, new fans, sparks and radio decisions.

### CareerSim
- A new `career` command in the GigSim tool. It plays a band for five years: gigs on a schedule, plus a release strategy.
- Strategies:
  - live only;
  - a single every 3 months;
  - one heavily promoted single;
  - frequent singles with little promotion;
  - releasing a live favourite;
  - releasing an untested song;
  - niche singles;
  - accessible crossover singles.
- Per strategy, across many seeds and scenes, it reports:
  - fans over time (London and elsewhere);
  - the biggest songs;
  - how often each single shape occurred (flop, cult favourite, instant hit, slow grower, breakthrough, catalogue rediscovery);
  - averages and the exceptional careers.
- The shapes are measured from weekly listens by fixed definitions in CareerSim, for reporting only. The game never labels a song with a shape.

## Testing Decisions

- Tests check behaviour through the `Career` facade, like S1: commands in, state and messages out. No tests of private formulas.
- Prior art: the S1 suites in `band-career/tests/BandCareer.Sim.Tests` (Resolution, Audience, Taste, Words).
- Key tests:
  - a song can't be recorded until mastered; studio takes earn mastery; a mastered song records without playing;
  - an FC take beats a 90% take by only a little;
  - the same save and choices give the same release history; a different seed gives a different one;
  - repeat listens never produce new fans; total aware never exceeds world size;
  - a well-loved song keeps residual listens; an unloved one fades to almost nothing;
  - promotion raises reach but not liking: a big campaign for a poor-appeal song still flops;
  - a pitched song is far likelier to be added than an unpitched one, and an unpitched one is sometimes added;
  - repeat sparks for one recording get rarer;
  - only the London share of release fans comes to gigs;
  - live play of a released song brings fewer new listeners at a venue the band keeps returning to;
  - a hit raises listens of older recordings that people liked, not of ones nobody liked;
  - popularity rises and falls with engaged listeners, not with the number of actions.
- CareerSim is the balancing test, like GigSim for S1. Its shape counts across seeds go into a report for the vision side.

## Out of Scope

- Records screens and the song page UI. These are built on the laptop from this spec (T36).
- Money beyond fixed prices: financing a recording, budgets, video budgets, royalties, income from listens.
- EPs, albums, compilations, tracklists and sequencing (S3; the data model is ready for them).
- Producers, studio choice, labels and creative control, critics and reviews, commercial vs artistic reputation, follow-up album reception.
- Charts.
- Per-city listeners, touring, festivals, support slots and showcases.
- Re-recording a song.
- Different attribute weights for live and recorded listening.

## Further Notes

- The listening model is deliberately the same shape as the S1 audience model: only people actually reached exist, and only new people can convert.
- Releases are a fresh exposure source, the lever that lifts the gigs-only ceiling. The S1 growth numbers stay as they are.
- Every placeholder number here is expected to change after the first CareerSim runs.
