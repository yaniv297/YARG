# Player time to career milestones (2026-12-15)

The question: is the early career a sensible number of real songs and hours, neither a grind nor a skip? This report measures it. Nothing was retuned.

Command (new, `tools/GigSim/TimeCmd.cs`):

```
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll time                   # eager player, 93/97/FC, 7 scenes x 10 seeds
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll time --venues climb    # cautious player
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll time --detail --scenes indie --percents 0.97 --seed 1   # one career, gig by gig
```

Every knob of the player and the time model is a flag (`--manual`, `--rehearse`, `--start`, `--first-after`, `--every`, `--takes`, `--promo`, `--no-singles`, `--gig-overhead`, `--per-song`, `--evening`, `--years`, `--policy best|climb`). Re-run it after the release tuning and the Reception accuracy-curve change; nothing in it hard-codes today's numbers.

## How a career is played

The "realistic" policy, all through the public Career commands:

- **Start:** 6 songs, the band's top-fit songs for its scene (the same taste list the pacing and career commands use, 40 songs in all).
- **Rehearsal:** one session before every gig, 4 plays of songs still being learned, closest to mastery first. Two new songs are adopted whenever fewer than two are being learned. Once all 40 are mastered, rehearsal stops.
- **Gigs:** weekly, 3 booked ahead.
  - The **eager** player (main tables) asks the biggest venue first and plays the first that says yes.
  - The **cautious** player (`--venues climb`) only asks up to one tier above the best tier it has sold out.
- **Sets:** fill the slot with the songs that fit the venue best.
  - Songs that can't be simulated yet (not mastered or not debuted) are played.
  - The rest are simulated, except enough to make 3 songs played for real.
  - Early gigs are therefore played in full (6 songs); later gigs are 3 played plus 7 to 11 simulated.
- **Singles:**
  - **First single:** once 4 songs are mastered and the £400 session is affordable. In practice that is before gig 2 or 3.
  - **After that:** one every 91 days.
  - **Each single:** A-side and B-side are the two mastered unrecorded songs that went down best live. Each song gets one studio take played for real, plus a small campaign and a radio pitch when affordable.

**Time model (assumptions):**
- Each song played counts its real length from `sample_songs.csv` (225 of 252 songs have one; otherwise 4 min), plus 0.5 min of loading and results between songs.
- On top of that: 8 min per gig (booking, Continue, setlist, reading the report), 3 min per rehearsal session, 5 min per studio session.
- One **evening** = 2 hours of play.

**Milestones and the Sim fields behind them:**

| milestone | field |
|---|---|
| sell-out | `GigRecord.SoldOut` (demand over capacity). "Full house" (attendance = capacity) gave identical numbers in every run, so it is one row here. |
| 100 / 500 / 1000 fans | London fans (`SceneFans.Devoted + Casual`, all scenes). Fans won elsewhere by records are not counted. |
| gig at 200+ / 400+ capacity | capacity of a venue actually played. 400+ is the same as tier 3, because no London venue has exactly 400. |
| tier 4, tier 5 | first gig played at that tier. Tier 2 was within a gig of "200+" every time, so it is left out. |
| first single out | an A-side `Recording.IsOut(today)` |
| single caught on | `Recording.Popularity >= liveRelease.caughtOnPopularity` (40). This is the Sim's own threshold, `>=` not `>`. |
| first sung back | `CareerState.FirstSungBackDone` |

All the milestones asked for exist in the Sim, so none was skipped.

**What counts as "reached":** milestones are checked before and after every gig and after the studio. Release-driven ones can therefore read up to a week late in weeks, but never late in songs or hours. "Reached" is out of 70 careers (7 scenes x 10 seeds) within 3 in-game years.

## Eager player (biggest venue that says yes)

Median (min-max over the careers that got there). Songs is the total; the split is gig / rehearsal / studio.

### 93%

| milestone | reached | songs | gig / reh / studio | hours | evenings | gigs | weeks |
|---|---|---|---|---|---|---|---|
| sell-out | 67/70 | 337 (149-528) | 230 / 95 / 12 | 37.7 (13.1-73.9) | 18.8 | 75 | 78 |
| 100 fans | 70/70 | 168 (62-357) | 76 / 87 / 4 | 17.8 (5.7-54.6) | 8.9 | 24 | 25 |
| 500 fans | 66/70 | 279 (158-501) | 176 / 94 / 10 | 31.2 (13.9-75.8) | 15.6 | 57 | 61 |
| 1000 fans | 59/70 | 377 (189-557) | 269 / 94 / 14 | 41.8 (20.6-68.2) | 20.9 | 88 | 92 |
| gig at 200+ cap | 70/70 | 103 (10-309) | 46 / 55 / 2 | 11.1 (0.9-46.9) | 5.6 | 15 | 15 |
| gig at 400+ cap (tier 3) | 70/70 | 232 (121-529) | 136 / 94 / 6 | 25.0 (14.2-79.0) | 12.5 | 44 | 44 |
| tier 4 | 59/70 | 392 (213-551) | 289 / 94 / 16 | 43.0 (23.2-79.3) | 21.5 | 95 | 101 |
| tier 5 | 26/70 | 416 (260-536) | 306 / 94 / 17 | 44.7 (29.3-68.1) | 22.4 | 101 | 110 |
| first single out | 70/70 | 31 (27-31) | 13 / 16 / 2 | 3.0 (2.5-5.7) | 1.5 | 3 | 4 |
| single caught on | 70/70 | 124 (31-336) | 54 / 66 / 2 | 11.7 (2.5-51.5) | 5.9 | 17 | 18 |
| first sung back | 70/70 | 205 (83-494) | 105 / 93 / 6 | 22.2 (7.8-74.0) | 11.1 | 34 | 34 |

### 97%

| milestone | reached | songs | gig / reh / studio | hours | evenings | gigs | weeks |
|---|---|---|---|---|---|---|---|
| sell-out | 70/70 | 208 (101-392) | 126 / 74 / 8 | 22.7 (9.5-58.4) | 11.4 | 41 | 43 |
| 100 fans | 70/70 | 81 (45-199) | 37 / 42 / 2 | 8.9 (4.1-29.7) | 4.5 | 11 | 11 |
| 500 fans | 70/70 | 177 (118-354) | 97 / 74 / 6 | 18.8 (10.5-52.6) | 9.4 | 31 | 32 |
| 1000 fans | 70/70 | 214 (141-439) | 131 / 74 / 8 | 23.0 (12.5-65.8) | 11.5 | 43 | 45 |
| gig at 200+ cap | 70/70 | 35 (10-164) | 17 / 17 / 2 | 4.9 (0.9-24.5) | 2.5 | 5 | 5 |
| gig at 400+ cap (tier 3) | 70/70 | 153 (87-278) | 75 / 74 / 4 | 16.3 (10.0-41.1) | 8.1 | 24 | 24 |
| tier 4 | 70/70 | 235 (162-492) | 153 / 74 / 8 | 25.6 (15.1-74.1) | 12.8 | 50 | 52 |
| tier 5 | 63/70 | 319 (185-495) | 231 / 74 / 12 | 34.5 (20.8-73.8) | 17.3 | 76 | 84 |
| first single out | 70/70 | 21 (20-21) | 9 / 10 / 2 | 2.1 (1.7-4.2) | 1.0 | 2 | 3 |
| single caught on | 70/70 | 56 (21-184) | 23 / 30 / 2 | 5.6 (1.9-27.5) | 2.8 | 7 | 8 |
| first sung back | 70/70 | 139 (66-237) | 61 / 74 / 4 | 15.4 (6.2-35.1) | 7.7 | 19 | 19 |

### FC (every song full-combo'd)

| milestone | reached | songs | gig / reh / studio | hours | evenings | gigs | weeks |
|---|---|---|---|---|---|---|---|
| sell-out | 70/70 | 133 (67-207) | 89 / 38 / 6 | 15.1 (6.8-32.3) | 7.6 | 29 | 29 |
| 100 fans | 70/70 | 42 (24-98) | 24 / 16 / 2 | 4.9 (2.3-15.8) | 2.5 | 7 | 7 |
| 500 fans | 70/70 | 105 (54-163) | 63 / 38 / 4 | 11.8 (5.5-25.2) | 5.9 | 20 | 21 |
| 1000 fans | 70/70 | 133 (81-210) | 89 / 38 / 6 | 14.5 (8.3-32.5) | 7.3 | 28 | 30 |
| gig at 200+ cap | 70/70 | 27 (12-82) | 15 / 10 / 2 | 2.9 (1.1-13.5) | 1.4 | 4 | 4 |
| gig at 400+ cap (tier 3) | 70/70 | 94 (57-134) | 54 / 36 / 4 | 10.0 (5.8-21.0) | 5.0 | 17 | 17 |
| tier 4 | 70/70 | 147 (108-254) | 103 / 38 / 6 | 16.8 (11.2-39.2) | 8.4 | 33 | 36 |
| tier 5 | 70/70 | 207 (137-385) | 159 / 38 / 10 | 23.4 (14.4-50.0) | 11.7 | 52 | 58 |
| first single out | 70/70 | 14 (12-14) | 6 / 6 / 2 | 1.4 (1.1-2.9) | 0.7 | 1 | 2 |
| single caught on | 70/70 | 44 (14-102) | 24 / 18 / 2 | 5.1 (1.1-16.4) | 2.6 | 7 | 8 |
| first sung back | 70/70 | 89 (42-142) | 51 / 34 / 4 | 10.0 (4.1-22.1) | 5.0 | 16 | 16 |

### Per scene, 97%: median hours (songs)

| scene | sell-out | 100 fans | gig at 400+ | single caught on | first sung back |
|---|---|---|---|---|---|
| indie | 17.7 (180) | 4.8 (52) | 13.1 (138) | 1.9 (21) | 7.6 (80) |
| rock | 24.3 (213) | 9.0 (84) | 16.9 (155) | 6.5 (60) | 16.2 (149) |
| punk | 19.1 (200) | 6.4 (73) | 13.9 (153) | 5.1 (60) | 9.6 (110) |
| folk | 20.6 (201) | 12.1 (122) | 16.6 (164) | 13.8 (140) | 17.5 (173) |
| metal | 24.0 (211) | 8.2 (73) | 16.4 (143) | 3.1 (21) | 10.9 (98) |
| pop | 24.4 (221) | 10.5 (101) | 16.4 (154) | 7.9 (77) | 15.8 (149) |
| prog | 44.0 (296) | 22.6 (153) | 30.2 (207) | 8.6 (52) | 26.7 (181) |

At 93% the order is the same, with prog worst: 55 hours to its first sell-out, which 3 of 10 prog seeds never reach in 3 years. The 93% rock, metal and pop bands need 39 to 47 hours.

## Cautious player (one tier above its best sell-out)

Median hours (evenings) [gigs].

| milestone | 93% | 97% | FC |
|---|---|---|---|
| sell-out | 28.8 (14.4) [51], 67/70 | 18.2 (9.1) [28] | 11.3 (5.6) [19] |
| 100 fans | 23.2 (11.6) [36] | 13.2 (6.6) [17] | 6.4 (3.2) [10] |
| 500 fans | 37.4 (18.7) [76], 63/70 | 23.9 (12.0) [44] | 14.7 (7.3) [29] |
| gig at 400+ cap | 35.8 (17.9) [70], 63/70 | 23.1 (11.5) [41] | 14.8 (7.4) [28] |
| single caught on | 20.0 (10.0) [29] | 10.6 (5.3) [14] | 7.9 (3.9) [12] |
| first sung back | 23.9 (12.0) [38] | 15.9 (8.0) [23] | 11.5 (5.8) [20] |

The cautious band sells out its first pub sooner, after about 28 gigs at 97% against 41. But it grows its fan base more slowly, because pubs reach fewer new people.

## How the player's own habits change the hours (eager, 97%)

| variant | sell-out hours [gigs] | 100 fans hours | 400+ cap hours | first sung back hours |
|---|---|---|---|---|
| as above (3 played per gig, 4 rehearsal plays) | 22.7 [41] | 8.9 | 16.3 | 15.4 |
| only the 2-song minimum played | 19.9 [41] | 8.2 | 14.6 | 13.9 |
| 6 songs played per gig | 32.6 [41] | 11.3 | 21.2 | 19.4 |
| no rehearsal at all (learn at gigs) | 19.4 [43] | 6.4 | 11.7 | 9.2 |
| no singles | 23.7 [47] | 9.2 | 16.2 | never |
| singles without promotion | 23.2 [45] | 8.9 | 16.7 | 15.6 |
| `--policy best` (40 songs mastered up front, every song played, no singles; the pacing command's band) | 50.1 [43] | 13.6 | 25.9 | never |

Playing more songs yourself, or rehearsing, costs real time and buys no gigs. Both are as intended ("no reward for playing more"). But the default band spends roughly a third of its early songs in rehearsal: 74 of 208 songs to the first sell-out at 97%. Playing only the minimum, or skipping rehearsal and learning on stage, each gets there 12 to 15% faster in hours.

The pacing command's assumption (everything mastered before gig 1, whole sets played) would mean 50 hours to a first sell-out. It is a fine balance rig, but not a picture of a player's evening.

## Plain-English read

- **An indie band at 97%** reaches 100 fans after about 50 songs, about 5 hours, 2 to 3 evenings.
  - It sells out its first venue after about 180 songs, about 18 hours, roughly 9 evenings of play.
  - The first single is out on the first evening, and with the default promotion it is already over popularity 40 a week later.
  - A crowd first sings a song back after about 80 songs (4 evenings).
- **A typical band at 97%** (median over all scenes, eager):
  - first sell-out after about 210 songs, 23 hours, 11 evenings, around gig 41;
  - plays a 400-cap venue after 16 hours (8 evenings);
  - 1000 London fans after 23 hours.
  - The spread is wide: the luckiest seed sells out in under 5 evenings, the unluckiest needs 29.
- **At 93%** the same band needs about 340 songs, 38 hours, roughly 19 evenings for its first sell-out (gig 75). 3 of 70 never get one in three in-game years.
- **At FC level** the first sell-out comes after about 130 songs, 15 hours, under 8 evenings. Every FC band reaches tier 5 within three years.
- **Hours per gig:**
  - Early gigs cost about 40 to 55 minutes: a full set of new songs plus 4 rehearsal plays.
  - Once the repertoire is mastered a gig costs about 20 to 25 minutes, so later evenings hold 5 or 6 gigs.
  - That is why the later tiers come quickly in hours even though they take many gigs.

## Verdict

- **Grind at 93%.** The first real live milestone, a sell-out, takes about 19 evenings (eager) or 14 (cautious). Prog, rock, metal and pop take 20 to 27 evenings, against the 15-evening line. 100 fans at about 9 evenings and a 200-cap gig at about 6 are tolerable; the sell-out is what drags. The coming accuracy-curve change is the right place to fix this.
- **On the slow edge at 97%.** The median is fine: 11 evenings to a sell-out, 4 to 5 to 100 fans, 8 to a 400-cap venue. But prog (22 evenings) and the slow third of seeds (up to 29 evenings) are a grind. DECISIONS asks for a first small sell-out at gigs 8 to 15; the medians are gig 41 (eager) and gig 28 (cautious), about three times later. In hours it is closer to sensible, because later gigs are cheap.
- **Comfortable at FC**, and nowhere too fast for live play. The quickest 400-cap gig is 2.9 evenings (FC, best seed); the median is 5 evenings at FC and 8 at 97%. An eager band does play a 200-cap venue on its very first night in some seeds, but to a half-empty house, which reads as fine.
- **Too fast: singles catching on.**
  - The very first single passes popularity 40 within a week or two for indie, punk and metal, while the band has 30 to 60 London fans. The median is 2 to 3 hours of play at 97% for those scenes.
  - It happens without promotion too (median 9 hours overall).
  - "Caught on" arrives before "100 fans" and long before a sell-out, so the record side runs far ahead of the live side early on.
  - Nothing stops a first single on evening 1 either: the £500 starting funds pay for the £400 session and only 2 mastered songs are needed. DECISIONS wants the first single affordable early, so that part may be fine. The popularity jump is the part to look at.

## The 2-3 knobs that matter most

1. **Execution tiers in Reception** (`reception.execution`: p90 +0.03 against p95 +0.12). The step between 93% and 97% almost halves the gigs to a first sell-out (75 to 41) and to 100 fans (24 to 11). It is the biggest single lever on "is this a grind", and the coming accuracy-curve change sits right on it. A gentler curve between 90% and 95% would pull the 93% player out of the grind without speeding up FC.
2. **Fans and attendance won per early gig** (`resolution.convLocal` / `convCasual` and `attendance.localBase`, which set how fast a band fills a 150-cap pub). The first sell-out at gig 28 to 41 for a 97% band, against a DECISIONS target of 8 to 15, is a per-gig growth question, not a real-time one. Later gigs are already cheap in hours.
3. **Release popularity scale** (`ReleaseTuning.PopularityPerDecade` = 20 with `liveRelease.caughtOnPopularity` = 40, so about 100 people who care read as "caught on"). That bar is cleared by a debut single from a band with a few dozen fans. Either the scale or the threshold should move with the release tuning now under way.

A player-side lever, not a tuning knob: `resolution.minManualSlots` (2) already keeps late gigs short. The default band here played 3 songs a gig; the minimum saves about 3 hours to the first sell-out.

## Caveats

- Another agent is tuning `Listening.cs` and `ReleaseTuning.cs` right now. The two final runs above were made back to back on the same build. A run earlier in the session differed by up to 2 hours on some medians: the 97% sell-out moved from 24.5 to 22.7 hours. Single and popularity rows are the most likely to move. Re-run `time` after that work and after the Reception change.
- Only London fans count toward the fan milestones; fans won elsewhere by records are not included.
- NUnit tests: 227 passed, 0 failed, after this change (`dotnet test band-career/tests/BandCareer.Sim.Tests`).
