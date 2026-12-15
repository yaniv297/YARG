# CareerSim after the accuracy fix (2026-12-16)

This pass applies the approved accuracy fix, then looks at what Yaniv and ChatGPT asked after the 12-15 report:
- the single-choice experiment, which leads the report;
- the promotion benchmark;
- B-sides;
- the redemption story;
- scene audience tendencies;
- frequent singles, investigated only.

All runs use code defaults plus `tuning.json`, 7 scenes (rock and prog included), ~93% played unless stated.

**How the runs were pinned.** While this pass was running, another agent added 445 unrated songs to `rating/sample_songs.csv` (552 to 997 rows). Unrated songs get their genre's average attributes and would have entered every band's song lists. So every number here, before and after, uses the 552-song library as it was at the start of the pass:
- "before" is a frozen copy of the Sim as it was this morning;
- "after" is the final Sim.

Both run the same GigSim reporting code. The new songs need ratings before they mean anything to the Sim.

Commands (from `band-career/tools/GigSim`):

```
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll career --seeds 20             # 1,820 careers, 4 min 49 s alone on this Mac
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll time                          # 210 careers, ~20 s
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll choice --seeds 100            # new: 700 bands x 16 releases, ~20 s
```

The full career run used to be 5 scenes x 6 seeds (360 careers, 75 s). It is now 7 scenes x 13 strategies x 20 seeds.

## Headlines

- **Song choice barely matters on records today.** With ten mastered songs, releasing the best-fitting one beats a random one only 53% to 48% (above the band's median song). The live favourite is the only pick that clearly helps: 77%. The reason is the record side's fit saturation, not resonance spread.
- **Accuracy fix applied.** A 93% player now reaches a first sell-out in 15 evenings instead of 19. 97% and FC are about where they were. The 93% to 97% gap went from 65% more playing time to 26%.
- **B-sides: modest cut applied.** A B-side is the biggest record in 31% of careers (32% before). The main cause is numbers: every single puts out two songs, so chance is 50%. Exposure barely matters, because a B-side that people love grows on its own from any start.
- **Redemption story:** it now needs a debut below words.reactionFlat (-0.1, the "Poor" words or worse). That happens in 0.1% of careers (69.8% under the old rule). Only 1.5% of all live debuts go that badly.
- **Punk and metal:** devotion 1.3 and live commitment 1.15 are in scene data. Effects are below in section 6.
- **Frequent singles:** still about 1.5x quarterly's London fans and 6x the fans elsewhere. The gap is in the tail, not the typical single: frequent bands get 2.2 self-spreading records per career against 0.6. Options are in section 7.

## 1. The single-choice experiment

The question: "If I have ten mastered songs and choose one to release, how much does an intelligent musical choice improve my chances over a random one?"

**How it was run** (new command `choice`, `tools/GigSim/ChoiceCmd.cs`):
- **The bands:** 700 of them (7 scenes x 100 seeds). Each gets ten songs drawn at random from its scene's 40 best-fitting songs. It masters them and plays 16 weekly gigs, so every song has a live reaction.
- **The release:** from that one saved state, each of the ten songs is released on its own as an A-side. The state fixes the date, fans, history and budget. Every release gets the quarterly promotion (small campaign + radio pitch) and is followed for two years with no more gigs.
- **Equal terms:** every pick is compared from the same state, so "random" is simply the average of all ten.
- **The picks:** best fit to the band's scene; random; live favourite (best live reaction); most accessible (catchiness + accessibility); most unconventional (experimentalism + complexity); worst fit, for contrast.
- **Columns:** "x band" is the peak over the band's median song. "Best of ten" is how often the pick was the band's biggest (random = 10%).

### Today's records (record fit knee 0.45)

| pick | median peak | x band | above band median | best of ten | flop | breakthrough | median fans | mean fans |
|---|---|---|---|---|---|---|---|---|
| best fit | 1,844 | 1.01 | 53% | 11% | 12% | 7% | 33 | 219 |
| random | 1,660 | 1.00 | 48% | 10% | 15% | 7% | 24 | 439 |
| live favourite | 3,081 | 1.54 | 77% | 28% | 3% | 10% | 70 | 1,429 |
| most accessible | 1,689 | 1.00 | 50% | 12% | 12% | 7% | 27 | 343 |
| most unconventional | 1,693 | 1.00 | 49% | 10% | 13% | 7% | 27 | 458 |
| worst fit | 1,695 | 1.00 | 49% | 11% | 17% | 6% | 21 | 855 |

Rank correlation inside a band: fit vs peak 0.03, live reaction vs peak 0.38. The band's best song peaks at 4.3x its median song.

**What this says:**
- **Fit hardly matters for records.** Best fit is ahead in only one scene: metal (70% vs 47%). In rock and pop it is no better than random.
  - The record's appeal uses the same saturated fit term as gigs. With the old knee, every song in a band's top 40 is already near the ceiling (fit 0.4 and fit 0.7 differ by about 0.03 appeal).
  - What separates songs is the hidden recorded resonance, and nothing the player can see predicts it.
- **The live favourite works**, because live resonance is correlated with recorded resonance (0.5). The crowd's reaction is real evidence, which matches the vision: a strong live reception is evidence, never a guarantee.
  - It still flops 3% of the time. It is the band's best of ten only 28% of the time.
- **The mean fans column is upside down** (worst fit 855 vs best fit 219). Big wins come from a few huge records. The worst-fitting song for the home scene often fits a bigger scene better (pop, rock).

### What would make choice matter: recorded-resonance spread vs the record knee

All rows are the same 700 bands.

| variant | best fit above median | random above median | best fit vs random median peak | fit vs peak correlation | random median peak | random mean fans |
|---|---|---|---|---|---|---|
| today (knee 0.45) | 53% | 48% | 1.11x | 0.03 | 1,660 | 439 |
| resonance spread -20% | 54% | 48% | 1.09x | 0.04 | 1,638 | 183 |
| resonance spread -35% | 54% | 48% | 1.08x | 0.05 | 1,615 | 98 |
| record knee 0.65 (= live) | 64% | 50% | 1.39x | 0.18 | 2,646 | 870 |
| record knee 0.65, LikeMid 0.25 -> 0.29 | 64% | 48% | 1.31x | 0.19 | 1,809 | 450 |
| record knee 0.65, LikeMid 0.29, spread -20% | 66% | 49% | 1.28x | 0.23 | 1,798 | 204 |
| record knee 0.65, LikeMid 0.31 | 62% | 47% | 1.28x | 0.16 | 1,560 | 312 |

- **Less resonance spread does not help choice on its own.** It shrinks the big wins (random mean fans 439 to 98) but best fit stays at 54%, because fit still barely moves appeal.
- **The record knee is the lever.** Giving records the same 0.65 knee as gigs makes best fit win 64% of the time, and the fit-peak correlation goes from 0.03 to 0.18.
- **But the knee on its own also lifts every record.** The median peak rises 60% (random 1,660 to 2,646), and in the full career run exceptional careers go from 6% to 18% (frequent 61%).
- **Recentring liking puts the overall level back.** Moving LikeMid from 0.25 to 0.29 brings the random median peak back to 1,809, and keeps best fit at 64%.
  - Every pick keeps real uncertainty. Best fit is still the band's best of ten only 15% of the time, and flops 8%.
- In the 10-seed career check, knee 0.65 + LikeMid 0.29 gives the numbers in section 8.

**Recommendation (not applied, Yaniv's call):** give records the 0.65 knee with LikeMid 0.29. That is two numbers: `release.fitKnee` and `listening.likeMid`.
- A well-chosen song then beats the band's median about two times in three, against one in two for a random pick.
- The live favourite stays the strongest signal (76%).
- It is still not predictable: the best-fitting song is the band's best of ten only 15% of the time.
- The most accessible and the most unconventional picks also gain (58%), because both line up with fit in most scenes. Leave the resonance spread alone for now: -20% mainly trims the jackpots, it doesn't add choice. A -20% spread on top of the knee change is a reasonable later step if big wins still feel too lottery-like.

**What was applied:** records keep the old knee for now (`release.fitKnee` 0.45, a new field). The approved accuracy fix sets `reception.fitKnee` 0.65 for gigs only.
- Before this pass the two shared one number. Moving both would have tripled exceptional careers with no decision behind it.
- `release.resonanceSpread` (1.0 = as drawn) is also a new field, so the spread test can be repeated with `--set`.

## 2. Promotion benchmark

**Single releases, same saved state as section 1.** A big campaign, or no promotion at all, on the band's best-fitting song, a random middling one and its worst-fitting one:

| song | promotion | median peak | x band median | fans | flop | breakthrough | big vs none, peak |
|---|---|---|---|---|---|---|---|
| strong fit | big | 5,868 | 3.76 | 105 | 11% | 6% | 94x |
| strong fit | none | 70 | 0.04 | 0 | 49% | 7% | |
| random | big | 5,376 | 3.65 | 77 | 13% | 7% | 90x |
| random | none | 68 | 0.04 | 0 | 57% | 8% | |
| poor fit | big | 5,086 | 3.58 | 60 | 16% | 7% | 92x |
| poor fit | none | 62 | 0.04 | 0 | 62% | 6% | |

- **Early on, promotion decides how many people hear a record at all.** A band 16 gigs in has a couple of hundred fans, so with no campaign only they hear it. A big campaign is worth about 90x the peak, whichever song it is on.
- **Which song gets the campaign matters little today:** strong vs poor fit is 5,868 vs 5,086 peak, 105 vs 60 fans.
  - With the recommended record knee it is 7,327 vs 5,115 peak and 159 vs 64 fans.
  - A big campaign still flops 7 to 16% of the time.
- **Over five years:**

| strategy | A-sides | London fans | elsewhere | best single | total listens | outcome (obscure / modest / niche / major / exceptional) |
|---|---|---|---|---|---|---|
| live only | 0 | 5,565 | 0 | - | - | 0 / 13 / 33 / 54 / 0 |
| one big single | 1 | 5,639 | 342 | 10,155 | 0.25M | 0 / 7 / 32 / 61 / 0 |
| one big single a year (new) | 5 | 6,073 | 2,075 | 26,525 | 1.5M | 0 / 4 / 31 / 65 / 0 |
| quarterly | 17 | 6,851 | 5,457 | 40,852 | 4.3M | 0 / 4 / 27 / 65 / 4 |
| frequent | 59 | 10,508 | 34,561 | 208,388 | 29.7M | 0 / 0 / 12 / 53 / 35 |

- The yearly big single is the cheaper plan. Each single is two recordings (800) plus big campaign, video and pitch (1,200): about 10,000 over five years. Quarterly is 17 x (800 + 250) = about 17,900.
- It wins fewer fans than quarterly: 2,349 release fans against 6,182. 81% of them come from its top 3 records.
- None of its careers were exceptional. Spending on one song buys reach, not resonance; more records buy more chances.

## 3. Accuracy fix (Reception)

**What changed:**
- `Reception.ExecutionOf` now reads a smooth curve, `reception.execution.curve` = `[[0.70,-0.15],[0.80,-0.07],[0.90,0.01],[0.95,0.05],[1.00,0.09]]`. Straight lines join the points, and the value is held at -0.15 below 70%. The stepped `p95/p90/p80/below` fields are gone.
- **Full combo:** `fc` 0.12 is used instead of the curve's value. This is how the approved option was measured (reports/execution-vs-choice-2026-12-15.md): FC reads +0.12 against +0.09 for a perfect percent without one.
  - The tests check that an FC always beats any percent without one.
  - Adding 0.12 on top of the curve (0.21) would undo the fix, so it was not done that way.
- Rough or slowed stays -0.25.
- `reception.fitKnee` 0.45 -> 0.65, for gigs.
- `Piecewise.At` is the shared lookup for this curve and the conversion curve.

**Before and after, `time` command (eager player, 70 careers per accuracy).** Evenings are 2 hours of play; gigs are in brackets.

| milestone | 93% before | 93% after | 97% before | 97% after | FC before | FC after |
|---|---|---|---|---|---|---|
| first sell-out | 18.8 [75] | **14.9 [53]** | 11.4 [41] | 11.8 [43] | 7.6 [29] | 8.1 [31] |
| 100 London fans | 8.9 [24] | 6.3 [16] | 4.5 [11] | 4.6 [12] | 2.5 [7] | 2.7 [8] |
| 1,000 London fans | 20.9 [88], 59/70 | 17.1 [63], 68/70 | 11.5 [43] | 12.4 [47] | 7.3 [28] | 8.4 [34] |
| gig at tier 4 | 21.5 [95], 59/70 | 16.8 [64], 65/70 | 12.8 [50] | 13.1 [52] | 8.4 [33] | 9.2 [38] |
| gig at tier 5 | 22.4 [101], 26/70 | 22.1 [94], 44/70 | 17.3 [76], 63/70 | 18.9 [80], 59/70 | 11.7 [52] | 13.8 [65] |
| first sung back | 11.1 [34] | 8.8 [24] | 7.7 [19] | 7.4 [19] | 5.0 [16] | 5.1 [16] |
| single caught on | 5.9 [17] | 10.1 [30] | 2.8 [7] | 6.6 [17] | 2.6 [7] | 5.2 [16] |

- The 93% player is out of the grind. Its first sell-out moves from 75 to 53 gigs, and 67/70 to 70/70 careers get one.
- 93% vs 97% is now 26% more playing time to a first sell-out, against 65% before: noticeable, not decisive.
- 97% and FC are slightly slower (FC 7.6 to 8.1 evenings), as intended: the reward moved from playing better to choosing better.
- "Single caught on" moved later because `liveRelease.caughtOnPopularity` went from 40 to 60 (Yaniv-approved, set by the coordinator during this pass). That is not an effect of the accuracy fix.

**Before and after, CareerSim** (1,820 careers each, 93%). Fans are London / elsewhere medians at year 5. Live stature is the share of careers that sold out a tier-5 venue (5,000).

| strategy | London before | London after | elsewhere before | elsewhere after | sold out tier 5, before | after | buckets before | buckets after |
|---|---|---|---|---|---|---|---|---|
| live only | 3,310 | 5,565 | 0 | 0 | 25% | 54% | 3/35/37/25/0 | 0/13/33/54/0 |
| quarterly | 4,519 | 6,851 | 5,417 | 5,457 | 48% | 69% | 1/13/37/46/3 | 0/4/27/65/4 |
| frequent | 9,644 | 10,508 | 35,391 | 34,561 | 73% | 87% | 0/3/22/43/32 | 0/0/12/53/35 |
| livefav | 4,950 | 7,186 | 6,887 | 7,020 | 48% | 71% | 1/8/42/41/8 | 0/4/26/63/8 |
| underground | 751 | 744 | 961 | 851 | 0% | 0% | 19/33/34/13/2 | 19/31/39/10/1 |
| all releases | | | | | | | 2/16/39/37/6 | 2/7/29/57/6 |

- The gig side grows faster for a 93% band, as the 12-15 analysis warned: "a 93% band now grows like a 97% band did".
- The record side is unchanged: elsewhere fans are the same and exceptional careers stay at 6%.
- Most "major" careers are now major because they sold out a 5,000 venue. The 12-15 report (5 scenes, 6 seeds, older code) had live-only at 2,199 London.
- **Watch:** 54% of live-only bands sell out a tier-5 venue within five years. If that is too generous, the lever is the top of the conversion curve, not execution.

**Matched indie, quarterly vs live-only** (same seeds, London fans at year 5): quarterly is ahead in 20 of 20 seeds, median ratio 1.12 (7,704 vs 6,815). Before the fix the ratio was 1.23, because live-only grew more. In the other scenes:

| scene | rock | pop | punk | metal | folk | prog |
|---|---|---|---|---|---|---|
| ratio | 1.23 | 1.34 | 1.09 | 1.15 | 1.12 | 1.23 |


## 4. B-sides

**(a) Is 41% a numbers effect? Mostly, yes.**
- Every single puts out two records, so if exposure made no difference a B-side would be the biggest record half the time. CareerCmd picks the A-side by strategy and the B-side at random.
- Split by how many B-sides a band released (before the cut, 1,680 release careers):

| B-sides released | careers | biggest is a B-side | chance level |
|---|---|---|---|
| 1-3 | 140 | 17% | 50% |
| 4-8 | 141 | 17% | 50% |
| 9-14 | 288 | 40% | 50% |
| 15-20 | 971 | 32% | 50% |
| 41+ (frequent) | 139 | 45% | 50% |

- With few singles the A-side, chosen for fit, wins most of the time. With many singles the biggest record is whichever has the most resonance, and half of those are B-sides.
- The overall rate in this larger run was 32%, not 41%.

**(b) Resonance and word of mouth vs exposure.** A song people love spreads on its own (like x word of mouth x attachment above 1 in its best scene), and then exposure only changes how fast it grows, not whether. In a test run:
- B-side fan exposure cut 4x (BSideFollow 0.1, catalogue share 0.25): "Teenage Kicks" (B-side, punk seed 1) had 3 listeners in week 1 instead of 12 and still peaked at 185k in week 37 instead of 182k in week 32.
- 52% of the B-sides that became a career's biggest record spread on their own this way (50% before the cut).
- So no exposure cut can make B-side breakthroughs rare without touching appeal or resonance, which the brief rules out. Word of mouth in the Sim works on fractions of people, so even three listeners grow a chain without fail.
- A real small chain can die out: the first few people don't tell anyone. If Yaniv wants exposure to matter, the organic fix is to count newly engaged people as whole people while they are few (a seeded chance for the fraction). Then a song heard by five people can fizzle and one heard by 5,000 can't. Not built.

**Applied (modest):**
- `release.bSideFollow` 0.4 -> 0.25: B-sides reach fewer fans while fresh.
- New `release.bSideCatalogue` 0.5: fans exploring the back catalogue find B-sides half as often.
- Appeal, resonance, sparks, radio and live play are untouched. A B-side can still be promoted on its own later.
- Radio was checked: a B-side is never pitched, and unpitched songs need 200+ weekly listens to be considered. Campaigns go to the A-side only.

**Result:** a B-side is the career's biggest record in 31% of release careers (519 of 1,680), against 32% before.
- Bands with 4-8 B-sides: 13%. With 1-3: 21%. With 15-20: 29%.
- B-sides that outdid their own A-side: 4,584 of 29,218, against 5,702 before.
- The 5-12% target is reached only for bands with few singles.

Example: "Lips Like Sugar" (B-side, folk/quarterly seed 1) started at 9 listeners a week in year 1. It stayed small for years and peaked at 21k a week in week 248, after a spark, with 1,396 fans won.

## 5. The redemption story

**Where it lives:**
- No game text frames a sung-back song as redemption today. The inbox milestone, the gig lines and the first-play lines in LiveReleaseWordTemplates.cs only say the crowd knew it and sang along, so the plain milestone stays as is.
- Only CareerSim's story finder used the redemption framing. It counted any debut below Warm (0.3), which includes "polite" and "fine" first hearings.

**The new rule:** the debut must be below `words.reactionFlat` (-0.1). In the words that is the "Poor" band or worse ("fell flat", "left them cold", "got a cool response").
- The rest of the story is unchanged: released anyway, a hit (2x the band's usual peak, plus a top-3 record, a grower or a breakthrough), and sung back 8+ weeks after release.
- A comment in LiveReleaseWordTemplates.cs records the rule for any future redemption line.

**How often** (1,820-career final run):

| debut reaction below | share of release careers with the story |
|---|---|
| 0.3 (old rule, below Warm) | 69.8% |
| 0.1 (Flat or worse) | 5.2% |
| 0 | 0.5% |
| **-0.1 (Poor or worse, the rule)** | **0.1% (2 careers)** |

- Only 1.5% of all 54,063 live debuts go below -0.1, because bands mostly debut songs that suit the venue.
- The first sung-back song at all happens in 98% of release careers, so ordinary milestones stay common.
- Example: "Last Nite", prog/reinvention seed 2. It debuted at The Garage at -0.11, was released two years later and peaked at 133k a week. Two months on it was sung back at the Roundhouse, where 86% of the crowd knew it.
- If 0.1% feels too rare, "below 0" (0.5%) is the next step. It still excludes every polite or fine reception.

## 6. Scene audience tendencies

**Mapping the five tendencies onto what exists:**

| tendency | where it lives | per-scene field |
|---|---|---|
| conversion (listeners -> fans) | `resolution.conversionCurve` x `convLocal` at gigs; `release.fanConv` for records | none, unchanged |
| devotion (how attached fans get) | casual -> devoted at gigs (`convCasual` x conversion curve) | **`devotion`** in scenes.json: multiplies the casual-to-devoted step |
| retention (how long they stay) | listeners: `release.retainLow/High`, `coreRetain`; fans: only `resolution.badGigCasualLoss` | none |
| live commitment (coming to gigs) | `attendance.pDevoted` / `pCasual` | **`liveCommitment`**: multiplies both for that scene's fans (capped at 1) |
| stylistic tolerance (taking change) | nothing yet (S3 eras) | **`stylisticTolerance`**: data only, a comment, no behaviour |

- Values: punk and metal get devotion 1.3 and live commitment 1.15. Every other scene is 1.0, and conversion is unchanged.
- **Fans never leave in today's Sim.** The only loss is casual fans drifting after a bad gig, and the CareerSim bands never had one: drifted 0 in every scene, before and after. So "fans retained" is 100% everywhere, and a per-scene retention multiplier would do nothing yet. It belongs with S3, when fans can drift away from a change of sound.

**Punk and metal, tendencies off vs on** (same 20 seeds, 13 strategies, 260 careers per scene; off = `--set Scene.punk.Devotion=1,...`):

| | punk off | punk on | metal off | metal on |
|---|---|---|---|---|
| London fans (release strategies) | 6,282 | 6,420 (+2%) | 2,913 | 2,951 (+1%) |
| London fans, live only | 6,263 | 6,563 (+5%) | 2,543 | 2,551 (0%) |
| mean gig attendance | 1,314 | 1,441 (+10%) | 831 | 924 (+11%) |
| venue fill | 74% | 75% | 73% | 74% |
| devoted share of London fans | 89% | 91% | 90% | 91% |
| first sell-out gig (releases / live only) | 46 / 63 | 51 / 59 | 57 / 64 | 50 / 57 |
| fans retained | 100% | 100% | 100% | 100% |
| outcome (obscure / modest / niche / major / exceptional) | 3/4/33/57/4 | 3/4/26/63/4 | 3/16/63/17/0 | 3/9/71/16/1 |
| matched quarterly / live-only London | 1.08 | 1.09 | 1.15 | 1.15 |

- **The main effect is more people at the gigs:** attendance is up about 10%, as asked.
- **Fan numbers barely move** (+1 to 5%), because conversion is unchanged and nearly all fans are already devoted by year 5 (89 to 91% in every scene).
- First sell-outs come a little earlier in metal and for live-only punk.
  - Punk with releases is 5 gigs later. That is within seed noise: the same seeds take a different path once one gig goes differently.
- Records are untouched: elsewhere fans and best peaks are the same within noise.
- If Yaniv wants the scenes to feel more different, the next lever is `liveCommitment` (1.15 to 1.3). Devotion has little left to work on once fans are devoted.

## 7. Frequent singles (investigation only)

Frequent still beats quarterly clearly. London fans are 10,508 vs 6,851, elsewhere 34,561 vs 5,457, and 35% of frequent careers are exceptional against 4%.

**The attention sharing already works on the typical single:**
- Per frequent A-side the median fans won is 19, against 53 for a quarterly A-side.
- Radio is shared out too: a frequent band has 1.15 records on a station playlist at any time, against 0.54, while releasing 3.5 times as many.
- Top-3 records give 66% of a frequent band's release fans and 64% of a quarterly band's. The concentration is the same; frequent bands just have a bigger top 3.

**The gap is resonance in the tail.**
- A frequent band releases 118 records against 34. It gets 2.2 records per career that spread on their own (word of mouth above 1 in their best scene), against 0.6 for quarterly.
- 89% of frequent careers have at least one, against 46%. Those records give frequent bands 53% of their release fans, quarterly 27%.
- Each record's word of mouth runs among the scene's public independently of the band's other records. No listener's limited time for one band applies to the public, so three times the records means three times the draws of a song people love.
- The band's weekly listens show it: in year 5 frequent bands have 212k a week against 27k (7.8x), with 3.5x the records.

**Options measured with existing knobs** (10 seeds x 7 scenes, quarterly and frequent only, about 25 s per run; baseline = the 10-seed default run). "x" is frequent elsewhere fans over quarterly's.

| `--set` | quarterly London / elsewhere | frequent London / elsewhere | x | exceptional q / f | frequent self-spreading records | frequent A-side median fans |
|---|---|---|---|---|---|---|
| none (today) | 7,063 / 5,111 | 9,796 / 30,952 | 6.1 | 4% / 33% | 2.29 | 20 |
| `AttentionSplit=0` (no sharing at all) | 7,063 / 5,112 | 9,769 / 28,531 | 5.6 | 4% / 33% | 2.13 | 20 |
| `AttentionSplit=3,CatalogueSplit=3` (harder sharing) | 6,975 / 4,678 | 9,371 / 25,555 | 5.5 | 3% / 26% | 2.20 | 15 |
| `SparkCatalogue=4` (sparks shared sooner) | 7,058 / 4,630 | 10,048 / 29,139 | 6.3 | 6% / 29% | 2.23 | 19 |
| `ResonanceSpread=0.8` | 6,556 / 3,513 | 7,769 / 10,287 | 2.9 | 0% / 0% | 0.87 | 13 |
| radio stations busier (prototype knob, not in the Sim) | 6,968 / 4,932 | 9,756 / 30,323 | 6.1 | 1% / 33% | 2.21 | 19 |

- **Attention sharing is not where the gap comes from.** Turning it off entirely changes frequent's elsewhere fans by 8%. Making it harder costs 17%, and mostly shrinks the typical frequent single (median fans 20 to 15), which is the part that is already working.
- **Radio isn't it either.** Busier stations cut frequent's records on air from 1.14 to 0.85 and leave fans the same.
- **Resonance spread is the only lever that closes the gap** (6.1x to 2.9x), because it cuts how many records spread on their own (2.29 to 0.87). But it is a blunt, global change: no career is exceptional in either strategy, quarterly loses a third of its elsewhere fans, and section 1 shows it does not make song choice matter more.

**Organic options for Yaniv (none applied):**
1. **Harder attention sharing** (`AttentionSplit` 3, `CatalogueSplit` 3). Small and safe: frequent exceptional 33% to 26%, and quarterly is barely touched. It leans on the typical single, not the jackpots.
2. **A public that tires of one band.** In the real world, people who already took to two of a band's songs this year are less eager to pass on a third. Today each record's word of mouth runs on its own, so many records means many independent chances. A per-band "already heard enough from them" share in each scene would hit exactly the tail that makes frequent strong, and would leave quarterly alone. This is a new mechanic, so it was not built. It is the one that matches the cause.
3. **Whole-people word of mouth at small numbers** (from section 4). A record heard by a handful of people could fizzle instead of always growing. That makes reach matter, and it hits unpromoted frequent singles hardest. Also a new mechanic, not built.

The recommended record change (section 8) also narrows the gap a little (frequent exceptional 33% to 24%) as a side effect.

**Real player time** (TimeCmd model, 5 years, eager player):
- Frequent: a single every 4 weeks with no promotion, learning up to 130 songs.
- Quarterly: a single every 13 weeks with promotion, 40 songs.

| | songs played | gig / rehearsal / studio | hours | evenings |
|---|---|---|---|---|
| quarterly, 93% | 686 | 553 / 94 / 38 | 78 | 39 |
| frequent, 93% | 1,010 | 552 / 353 / 104 | 109 | 55 |
| quarterly, 97% | 635 | 523 / 74 / 38 | 72 | 36 |
| frequent, 97% | 888 | 531 / 254 / 104 | 97 | 48 |

- 117 songs is a lot of learning, but it adds only about 25 to 31 hours over five years: 3 evenings a year.
- Most of a career's time is gigs, and gigs are the same either way. Learning a song to mastery takes only 2 to 3 plays at these accuracies.
- So player time is not a brake on the frequent strategy as things stand. It would become one only if learning a song cost more real time (more plays to master, or studio takes per song), which is a gameplay question, not a Sim one.

## 8. Word of mouth sensitivity (kept at 1.55)

Word of mouth stays at 1.55. Each row is a 10-seed run over all 7 scenes and 13 strategies (910 careers, about 2.5 min each).

| `release.wom` | exceptional (all releases) | quarterly | frequent | median single peak | frequent elsewhere fans |
|---|---|---|---|---|---|
| 1.50 | 5% | 4% | 26% | 2,755 | 26,347 |
| **1.55 (kept)** | **5%** | **4%** | **33%** | **2,897** | **30,952** |
| 1.60 | 7% | 10% | 37% | 3,036 | 35,402 |

- **Exceptional careers at 1.50 / 1.55 / 1.60: 5% / 5% / 7%.**
- The steep part is between 1.55 and 1.60: quarterly exceptional careers go from 4% to 10% there. Frequent moves steadily the whole way (26%, 33%, 37%).
- 1.55 sits just below that step, which is why it was kept.

**The recommended record change, same 10 seeds** (`--set FitKnee=0.65,LikeMid=0.29`, not applied):
- exceptional 6% overall: quarterly 6%, frequent 24% (33% today);
- median single peak 3,357 (2,897 today);
- quarterly elsewhere fans 8,016 (5,111 today);
- frequent elsewhere fans 26,713 (30,952 today);
- a B-side is the biggest record in 27% of careers (31% today).

So it rewards picking songs that suit the band, without raising the jackpot rate. It also narrows the frequent vs quarterly gap a little.

## Tuning and loader

- **`tuning.json`:**
  - `reception.execution` is now `curve` / `fc` / `roughOrSlowed`, and `reception.fitKnee` is 0.65.
  - A full `"release"` section mirrors `ReleaseTuning.cs`, with every field (71), including the new `fitKnee` 0.45, `resonanceSpread` 1.0, `bSideFollow` 0.25 and `bSideCatalogue` 0.5.
- **`scenes.json`:** `devotion`, `liveCommitment` and `stylisticTolerance` on every scene, and the note explains them.
- **Loader:** `WorldLoader.Tuning` now deserializes with `ObjectCreationHandling.Replace`.
  - Before, Newtonsoft merged JSON dictionaries into the code defaults, so a scene left out of `release.worldSize` would have kept its code value.
  - Missing sections and fields still fall back to the code defaults.
- **New test `TuningJsonMirrorsTheCodeDefaults`:** the whole Tuning loaded from `tuning.json` must serialize identically to `new Tuning()`, so any future change made in only one place fails.

## Tests

| file | change |
|---|---|
| Reception | `ExecutionFollowsTheApprovedCurve`, `ExecutionCurveIsMonotonic`, `ExecutionHasNoJumps` (94.9% vs 95.0%, and no step anywhere on the curve), `FullComboBonusAppliesOnTopOfTheCurve` (an FC beats any percent without one, and stays modest), `NinetyThreeVersusNinetySevenIsNoticeableNotDecisive` |
| Foundation | live data checks updated for the new execution fields and knee; `TuningJsonMirrorsTheCodeDefaults`; `TheLoaderReplacesDictionariesAndCurvesInsteadOfMerging` |
| Records | `ABSideGetsLessEarlyExposureButTheSameAppeal` |
| Attendance | `SceneLiveCommitmentBringsMoreOfItsFansAndNoMoreLocals` |
| Gig resolution | `SceneDevotionMakesMoreCasualFansDevotedButConvertsNoMoreNewcomers` |

The old tier tests passed unchanged on the new curve; only the FC value in the live-data check pinned a tier.

**Final totals (2026-12-16 run):** Sim 272 passed, 0 failed. Save 33 passed, 0 failed.

## GigSim changes

- **`career`:**
  - New strategy `yearlybig` (one heavily promoted single a year).
  - The three separate measures (live stature, recording success, audience size).
  - Scene audience lines (attendance, fill, devoted share, fans won and lost at gigs) and the matched quarterly vs live-only table per scene.
  - Release diagnostics (band listens per week by year, records on air at once, self-spreading records).
  - B-side split by B-sides released, and the story rate by debut threshold.
  - `--set` now takes dotted paths (`Reception.FitKnee=0.65`, `Reception.Resonance.Large=0.3`) and scene data (`Scene.punk.Devotion=1.3`).
- **`choice`:** the single-choice experiment and the promotion benchmark.
- **`time --pool N`:** how many songs the realistic player learns over the career (default 40).
