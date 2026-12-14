---
id: S1
title: The first playable career
labels: [ready-for-agent]
status: agreed 2026-12-14 (grilling rounds 1–3, see DECISIONS.md)
companion: S1-rules.md (rules, formulas and data in detail; tickets point at its sections)
tickets: BOARD.md (T01–T25)
---

# S1: The first playable career

## Problem Statement

Yaniv has a library of about 6,000 Rock Band songs and plays YARG on guitar. Playing songs on their own is fun, but nothing connects one session to the next. Quickplay has no stakes, no memory and no story.

He wants to feel like a musician building a band's career, the way Football Manager feels like running a club. That means:
- choosing material;
- booking real rooms;
- deciding what to play and what to fake;
- watching crowds react;
- slowly filling bigger venues.

The real performances in YARG are the "matches". The game around them must never change how YARG plays or scores.

Two more constraints shape the problem:
- Once a song is mastered, he shouldn't have to play it again and again to use it. Repetition must not become a grind.
- He wants several bands, because "retiring a band is sad".

## Solution

A **Band Career** mode in Yaniv's fork of YARG, separate from Quickplay and from YARG's own career code:
- He creates a band in London and adopts songs from his library as the band's own material.
- He books real London venues days ahead and advances the calendar with Continue.
- On a gig day he builds a setlist that fits the venue's slot. Each song is either **played** for real in YARG or **simulated**; only mastered songs that have already been debuted live can be simulated.
- The played songs run back to back through YARG's normal setlist flow. When the set ends, the career turns the results into a gig report: attendance against capacity, the fee, new fans, and a reaction to each song in words.

Underneath, every song has 22 hidden musical attributes (rated offline by ChatGPT) and a hidden, save-specific resonance:
- Seven scenes (indie & alternative, rock, pop, punk, metal, folk & singer-songwriter, prog) have different tastes, so the same set lands differently in different rooms and differently in different saves.
- Fans grow from good shows. Bigger venues book the band on its potential draw.
- Returning to the same room too soon draws fewer people.
- The first sold-out show is an achievement.

A designer view explains every number, so the world can be tuned.

S1 ends before releases. The first single is S2.

## User Stories

**Bands and saves**
1. As a player, I want to create a band with a name, so that the career feels like mine.
2. As a player, I want to have several bands, each in its own save, so that trying something new never means ending a band I like.
3. As a player, I want starting a new band to leave my other bands untouched, so that no band is ever forced to retire.
4. As a player, I want to see my bands in a list with their latest date and status, so that I can pick which one to continue.
5. As a player, I want a band I haven't played for a while to come back with its fans intact, so that taking a break is never punished.
6. As a player, I want my career saved automatically after every action, so that I never lose progress or have to think about saving.

**Starting out**

7. As a player, I want to start in London, so that the world feels real.
8. As a player, I want to pick 4–6 starting songs from my own library through YARG's search, so that the band begins with material I actually want to play.
9. As a player, I want no genre choice at band creation, so that my band's identity comes from the songs I pick and the shows I play.
10. As a player, I want a handful of friends to come to my first shows, so that the first gig isn't played to an empty room.
10a. As a player, I want audiences who have never heard me to simply not know me (rather than dislike me), so that reaching new people through the venues I choose is what grows the band.

**Repertoire**

11. As a player, I want to add any song from my library to the repertoire at any time, without a limit, so that I'm free to explore.
12. As a player, I want songs never to leave the repertoire, so that I don't have to manage a roster.
13. As a player, I want to see my songs grouped as Mastered, Learning and New, so that I can see what's ready.
14. As a player, I want each song's mastery to grow from my real performances, so that playing well is rewarded.
15. As a player, I want a mastered song to stay mastered forever, so that mastery never becomes a chore.
16. As a player, I want the best human result in a slot to count, whatever instrument or difficulty, so that co-op and difficulty choices never cost me progress.
17. As a player, I want bots never to count, so that mastery means a human really played the song.
18. As a player, I want to rehearse songs if I feel like it, with no in-game time cost and no penalty for skipping it, so that rehearsal is a choice, not a duty.
19. As a player, I want rehearsal to build mastery but never count as a live debut, so that a song still has to face a real crowd once.
20. As a player, I want a song's detail to describe its place in my actual career ("A favourite among your longtime fans", "Relatively unknown outside your local scene", "An unexpected crossover hit"), so that I learn about my songs without hidden numbers or a table of scenes judging them.
21. As a player, I want a new song to show uncertainty rather than its hidden potential, so that discovering a hit is a surprise.
22. As a player, I want to hear a preview of a song from its detail, so that I can remember what it sounds like.

**Live: venues and booking**

23. As a player, I want a directory of real London venues with their capacity, the kind of audience they book, their fee and slot length, so that I can choose where to play.
24. As a player, I want each venue to show a booking outlook in words, so that I know which rooms are realistic now.
25. As a player, I want to request a booking and pick from the venue's free dates in its lead window, so that booking feels like arranging a real show.
26. As a player, I want the smallest rooms always to say yes to a free date, so that I can always find a gig.
27. As a player, I want bigger venues to judge my potential draw, not my raw fan count, so that devoted fans matter more than casual ones.
28. As a player, I want a "not yet" to come with a reason in words, so that I know what to work on.
29. As a player, I want to book several future gigs at once, so that I can plan ahead.
30. As a player, I want the game to stop me from booking two gigs on the same day, so that my calendar stays possible.
31. As a player, I want to cancel a booked gig before its day without losing money, knowing that venue won't book me for a few weeks, so that plans can change at a small social cost.
32. As a player, I want booking answers to show straight away and also land in my inbox, so that I have a record.

**Time**

33. As a player, I want Continue on the Start button, so that advancing time is one press.
34. As a player, I want Continue to stop on a gig day, or after a week if nothing is booked, so that I never skip a show.
35. As a player, I want a gig day to wait until I play or cancel the gig, so that a show is never missed by accident.
36. As a player, I want buzz to fade slowly when the band is quiet, while fans never disappear, so that a break costs at most a quieter first show back.
37. As a player, I want a header with the band, the date, my money and the week ahead, so that I always know where I stand.

**Gig preparation**

38. As a player, I want to build a setlist from my repertoire in two columns (the set, and the available material), so that it's quick to assemble.
39. As a player, I want to see the slot length against the set length and how much of it I'll really play, so that I can plan my evening.
40. As a player, I want the builder to block a set longer than the slot, so that I can't overrun.
41. As a player, I want a short set to be allowed but noticed by the crowd and the venue, so that set length is a real choice.
42. As a player, I want to choose PLAY or SIM for every eligible song, so that I decide which songs to perform tonight.
43. As a player, I want at least one song to be played for real, so that every gig involves real playing.
44. As a player, I want a song's first live outing marked LIVE DEBUT, so that I know it can't be simulated yet.
45. As a player, I want simulated songs to take their full time in the fictional set, so that simulating isn't a free way to pad a show.

**Playing the gig**

46. As a player, I want the played songs to run back to back in YARG in set order, with band setup once, so that a gig feels like one show.
47. As a player, I want the simulated songs between them to happen off-screen, so that I only play what I chose to play.
48. As a player, I want no-fail to be allowed, with a failed-then-continued song counted as rough, so that I can finish a show without hiding what happened.
49. As a player, I want a restarted song to count only its last attempt, so that a restart is a clean retry.
50. As a player, I want a skipped song to count as not performed, and the crowd to notice, so that skipping has a cost.
51. As a player, I want quitting a show to cut it short, with no fee and no gains, but with the songs I completed keeping their mastery and debut, so that real playing is never wasted and quitting is never profitable.
52. As a player, I want a crash to be handled like a quit the next time I open the career, so that nothing is lost or double-counted.
53. As a player, I want slowed-down plays to count as practice only, so that the career reflects real-speed performances.
54. As a player, I want every result recorded exactly once, so that the career can be trusted.

**The gig report**

55. As a player, I want a report with attendance against capacity, the fee and new fans, so that I can see the show's facts.
56. As a player, I want each song's crowd reaction in words, separate from how well I played it, so that I can tell a poor fit from a poor performance.
57. As a player, I want playing well to make a crowd somewhat more receptive and playing badly to cost a little, while the choice of song matters more, so that both my playing and my choices matter.
58. As a player, I want the same set to land differently at a punk room and a folk room, so that where I play matters.
59. As a player, I want a song to be a hit in one save and an overlooked album track in another, so that every career is its own story.
60. As a player, I want reloading a save never to reroll what a song is, so that discoveries stay true.
61. As a player, I want return visits to visibly fill a venue, so that I can feel the band growing.
62. As a player, I want playing the same room again too soon to draw fewer people, so that the best strategy isn't "the same club every week".
63. As a player, I want my first sold-out show to be called out in the report and the inbox, so that it feels like an achievement.
64. As a player, I want a bad gig to cost me (money from the gig's costs, buzz, some casual fans, the venue's keenness) while my devoted fans stay, so that bad shows matter without wiping out the band.
64a. As a player, I want every gig to have costs, so that a half-empty or cut-short show can lose money.
65. As a player, I want a simulated song never to go better than my best real performance of it, so that playing for real is always worth more.
66. As a player, I want an eclectic band to be judged fairly by different crowds, so that range is never punished just for being range.

**Inbox and Home**

67. As a player, I want Home to show my next commitment, the band's areas and a preview of my inbox, so that one glance tells me what's next.
68. As a player, I want an inbox with booking answers, gig summaries and milestones, so that the career has a running record.
69. As a player, I want mail never to block Continue, and nothing I need to live only in the inbox, so that the inbox stays optional.

**Controls and feel**

70. As a player on a guitar controller, I want to switch tabs with the d-pad (or Select) and keep the frets for the screen, so that I never need a keyboard.
71. As a player, I want the career screens to look like YARG's own menus, so that the mode feels native.

**Designer and tuning**

72. As the designer, I want a dev key that shows the hidden numbers behind every report line, so that I can see why a crowd reacted the way it did.
73. As the designer, I want a command-line gig simulator that runs sets against venues and seeds, so that I can tune numbers without playing.
74. As the designer, I want every balancing number in one tuning file, so that tuning never needs a code change.
75. As the designer, I want scenes, cities and venues to be data, so that adding a folk club, an electronic scene or a new city is just a new entry.
76. As the designer, I want song attributes extensible, so that adding an attribute later doesn't break existing data.

**Song data**

77. As the designer, I want ChatGPT to rate a sample of about 250 songs (hits, deep cuts and random picks across every genre) on the 19 attributes, from a guide with anchors and calibration songs, so that ratings are consistent.
78. As the designer, I want an importer that rejects malformed answers, flags calibration drift and low-confidence songs, and applies my overrides, so that bad data never reaches the game.
79. As a player, I want songs without ratings to stay playable with a sensible genre default, so that my whole library works from day one.
80. As a player, I want a song's career history to survive chart updates and differences between machines, so that re-charting a song never resets it.

## Implementation Decisions

**Modules**
- **Simulation (the core, a deep module).** A plain C# assembly with no Unity references, deterministic, holding every rule.
  - Its single public face is a `Career` facade:
    - **commands:** create band, adopt song, record rehearsal, request booking, cancel booking, continue, resolve gig;
    - **queries:** repertoire, venue directory with outlooks, bookings, inbox, song descriptions.
  - Each command takes the current career state, the world data and its inputs. It returns the new state plus a result: report, messages, breakdown.
  - It never touches files or the clock; the caller passes in "today".
  - Internal parts sit behind the facade and aren't public API: calendar, repertoire and mastery, performance rules, audience and attendance, booking, reception, resolution, words, randomness.
- **World data.** Five JSON files the simulation parses from strings: attributes, song attributes, scenes, one city (London) and tuning. Scenes and venues are data entries; every balancing number is a tuning key.
- **Song catalogue lookup.** Inside the simulation. Order: song key, then normalized artist and title, then the genre default (flagged untagged). An id of `0` counts as no id.
- **Career state.** Plain data owned by the simulation and serialized by it with Newtonsoft.Json (already shipped by YARG.Core). Versioned, so migrations are possible.
- **Store (game side).** One SQLite file per band. It holds the state document plus append-only history (gigs, slots, attempts, per-player results, messages). Each command's new state and history are written in one transaction; marking a gig processed is part of the same transaction.
- **YARG bridge (game side).** Already spiked:
  - the PLAY slots are fed into YARG's setlist in set order;
  - a monitor records fails as they happen;
  - one added end-of-song event in YARG's game manager records results;
  - unfinished attempts are recovered on the next open.
- **Screens (game side).** One list screen built by cloning YARG's History menu at runtime, plus a code-built kit (detail panel, cards, report page, header shell). Screens: Your bands, Create band, Home, Repertoire, Live, Setlist builder, Gig report, Inbox and the designer overlay.
- **YARG changes** stay at about 20 lines:
  - the end-of-song event;
  - the Game Modes entry;
  - a menu registration hook with screen ids, plus one entry in the list of menus YARG may return to after songs.
- **Tools.** A Python rating pipeline (batch generator, importer). A GigSim command-line tool that uses the simulation assembly.

**Key contracts**
- **Determinism.** Randomness is derived from the band seed and named parts (purpose, date, gig, slot, song). The same state and inputs always give the same result. Resonance is drawn from the seed per song, so songs added later are handled without storing anything.
- **Slot outcomes:** Performed, Rough, Practice, Skipped, Not reached, Simulated. The gig is either Completed or Cut short.
- **Positive rewards** (fee, fan gains, buzz gains, reputation gains) require "not cut short" *and* at least one Performed or Rough manual slot.
- **Mastery points** per counted play: FC 100, ≥98% 65, ≥95% 50, ≥90% 34, ≥80% 20, else 10, a fail 0. Mastered at 100.
- **Song reaction** = fit to the crowd's scene mix + familiarity + resonance + execution + new-material effect + noise, clamped to −1…+1. Shown only as words. Execution is moderate in both directions.
- **Attendance** = devoted and casual fans (reduced if the band played the city recently) + curious locals (driven by buzz and identity fit, reduced if the band played that venue within about a month), capped at capacity.
- **Gig money** = the venue's fixed fee (only when rewards are allowed) − the gig's costs by tier (always paid). A bad gig also lowers buzz, loses some casual fans and cools the venue; devoted fans stay.
- **Booking acceptance** = T1 always accepts; otherwise expected attendance ≥ a tier share of capacity.
- **Simulated slot performance** = the median of recent manual results with seeded jitter, never above the song's best.
- **Every result carries a breakdown** of its parts. The designer overlay and GigSim read it.

**Fixed decisions** (DECISIONS.md has the full list)
- Real cities and venues, starting in London.
- Seven scenes, all of them data.
- 22 hidden attributes, rated by ChatGPT.
- Inbox on Home, never blocking.
- Days, with Continue on Start.
- Tabs on Left/Right with Select as fallback.
- No new-material limit; rehearsal optional and free.
- Currency £ for London.
- A new band starts with friends and family only, and no scene fans.
- **Scenes are a world to explore, not judges:** compatibility is hidden and exists from the start; awareness exists only where people were really reached; attachment grows among those who know you (S1-rules §4.4).

## Testing Decisions

**What makes a good test here.**
- Tests drive the `Career` facade with commands and assert on what a player or designer could observe: the report, attendance, fees, fan counts, messages, outcomes, the breakdown, and whether a booking is accepted.
- They don't reach into internal parts or assert on formula internals. A tuning change should break only tests that assert on specific numbers, and those use a fixed test tuning file, not the live one.
- Every test pins its seed. Behaviour tests compare situations ("the punk room likes this set more than the folk room") rather than exact floats where they can.

**Seams (highest first; the fewer the better).**
1. **The `Career` facade:** the one automated seam for all game rules.
   - The tests use small fixture worlds: a couple of scenes, a few venues, a handful of songs with known attributes.
   - Scenario tests play whole careers through it: create, adopt, book, continue, resolve gig after gig.
   - The state's save/load round trip is tested here too.
   - This is where the S1 "done when" list becomes executable: the same set in two rooms, two seeds, reload without reroll, a sell-out after return visits, a bad gig losing money and casual fans, quitting, no-fail.
2. **The rating importer's command line:** run against fixture replies (good, bad header, unknown key, out of range, fenced paste, calibration drift, overrides).
3. **YARG integration:** not automated. Each game ticket ends with a short play checklist on Windows. `SPIKE.md` is the first one: restart, skip, quit, no-fail, crash and return to menu. The store's crash recovery is checked there by killing YARG mid-gig.

**Balance checks.** GigSim matrix runs (set × venue × seed) produce snapshot tables for the designer. They're not pass/fail tests; they're for watching how reactions spread across scenes.

**Prior art.**
- YARG.Core's own unit test project uses NUnit on .NET with fixture files copied next to the tests, and has golden-vector tests. Our test project mirrors its setup and compiles the simulation sources with C# 9, so the code stays Unity-compatible.
- The existing spike's `Mastery` and `SongKey` get the first tests.

**Where the tests run.** Wherever the .NET SDK exists. That's the new Windows laptop for now, since the SDK is not installed on this Mac. They can also run in Unity's Test Runner.

## Out of Scope

- Releases of any kind (the single is S2, then EP/album).
- Charts and promotion.
- Invitations and support slots.
- Festivals.
- Other cities and touring.
- The My Band tabs, a calendar grid screen and a separate finances screen beyond a header panel.
- Band members and personalities.
- Labels, producers and studios.
- Trends.
- Venue images.
- In-song crowd effects.
- Any change to YARG's gameplay, scoring, engines or Quickplay.
- Rating the full library (only the sample).
- Online features, distribution to other players and general-purpose tooling for other people's libraries.

## Further Notes

- **Roles:** Yaniv and ChatGPT own the vision; Claude owns the implementation. Vision questions go back through Yaniv.
- **Tracking:** all specs and tickets are local markdown files in `band-career/`. Never ClickUp, never GitHub issues.
- **Tuning:** every number is provisional; S1-rules.md lists the starting values.
- **Minor mechanics:** cancelling and buzz fading are minor; build them minimally.
- **Order:** the Mac-side work (world data, simulation, GigSim) comes before the laptop arrives. The screens follow on Windows.
- **Repo:** the fork is public. Whether to move to a private repo is decided before the first push.
- **Commits:** no commits until a personal git email is chosen.
