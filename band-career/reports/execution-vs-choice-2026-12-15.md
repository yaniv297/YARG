# Execution vs musical choice (2026-12-15)

Question from the vision side: after the 12-15b tuning pass, does 93% vs 97% accuracy decide a career, and has execution become more influential than song choice? A player should feel comfortable choosing ambitious, difficult material.

Short answer: yes. Today four points of accuracy (93 to 97) are worth more than choosing the best songs for the venue over middling ones. A perfect player with songs the crowd barely cares for does as well as a 93% player with the perfect set. The fix proposed below is a smooth, flatter execution curve plus a little more weight on strong fit, which keeps the 97% pacing approved in 12-15b and makes the ambitious band win most of the time.

Nothing in the real tree was changed. All prototypes ran in a scratch copy (`/private/tmp/claude-501/s/702978758508/scratchpad/yc`, with an `exp` command added to its GigSim and a few experiment knobs in its Sim copy).

## How it was measured

- GigSim pacing band, policy climb (moves up a tier only after a sell-out), 40 gigs, 20 seeds unless noted. Medians.
- GigSim adds +/-2 points per song, so "93%" means 91 to 95% song by song, "97%" means 95 to 99%, "FC" means every song full-combo.
- **Song choice, same repertoire**: the band adopts its scene's 120 best-fitting songs. Each night it plays either the best songs for that venue's crowd, or starts 40 songs down that list (middling), or 80 down (poor). Mean venue fit of what was actually played: best about 0.47 to 0.49, middling 0.20 to 0.25, poor about 0.0 to 0.08.
- A first attempt that ranked pools by the band's nominal scene (ranks 1-40 vs 41-80) gave a misleading result: in rock, pop, punk and folk the "middling" band did as well or better, because those songs suit other scenes and the band simply booked venues whose crowds liked them. What matters is fit to the crowd in front of you, so the same-repertoire design above is the one reported.

## 1. Effect sizes today

Fans after 40 gigs (median), best songs for the venue at each accuracy, then middling and poor sets:

| Scene | best 88 | 90 | 93 | 95 | 97 | FC | middling 93 | middling 97 | middling FC | poor 97 | poor FC |
|---|---|---|---|---|---|---|---|---|---|---|---|
| indie | 70 | 109 | 153 | 321 | 660 | 1487 | 81 | 207 | 740 | 88 | 212 |
| rock | 75 | 123 | 168 | 432 | 691 | 1658 | 50 | 131 | 337 | 59 | 124 |
| punk | 62 | 99 | 139 | 286 | 519 | 1418 | 71 | 178 | 500 | 65 | 141 |
| folk | 77 | 114 | 156 | 301 | 712 | 1505 | 65 | 153 | 460 | 63 | 141 |
| metal | 60 | 99 | 139 | 269 | 439 | 1255 | 46 | 119 | 302 | 25 | 63 |
| prog | 65 | 104 | 149 | 313 | 581 | 1431 | 29 | 72 | 163 | 13 | 37 |

Mean gig reaction over gigs 1 to 20 (all scenes alike): best set 0.19 at 93%, 0.29 at 97%; middling set at 97% 0.12 to 0.22. First sell-out with the best set: at 93% only 7 to 9 of 20 seeds within 40 gigs; at 97% gig 22 to 27, 20 of 20.

What stands out:
- 93% to 97% multiplies fans at 40 gigs by **3.4 to 4.6**. 97% to FC multiplies them again by 2.1 to 2.9. Each step is bigger than the one before, because the conversion curve is steepest exactly where great nights sit (r 0.3 to 0.4).
- **Song choice at a fixed accuracy** (best vs middling at 97%) is worth 2.4x to 9x. Large, but the accuracy steps are larger.
- **A middling set at FC beats the best set at 97% in indie** (740 vs 660), and a **poor set at FC matches the best set at 90 to 93%** in every scene except metal and prog.

## 2. How many accuracy points is musical choice worth?

Per song, the reaction is `0.6 x saturate(fit) + resonance + execution + ...`. Two things set the balance:
- The fit term saturates early (knee 0.45). Fit 0.75 gives 0.25, fit 0.5 gives 0.22, fit 0.25 gives 0.14. So the difference between a good song and a great song for this crowd is only about 0.03 to 0.06.
- Execution is a step function: 88% gives -0.05, 90 to 94% +0.03, 95%+ +0.12, FC +0.20. 93 to 97 is a 0.09 jump; 89.9 to 95.0 is 0.17.

Measured, best vs middling set:

| Scene | reaction gap (best vs middling, both 97%) | the same gap in accuracy points (reaction) | the same gap in accuracy points (fans at 40) |
|---|---|---|---|
| indie | 0.07 | about 3 | about 3.5 |
| rock | 0.11 | about 4 | about 6.5 |
| punk | 0.09 | about 3.5 | about 3.5 |
| folk | 0.09 | about 3.5 | about 4 |

So picking clearly better songs for the crowd (venue fit 0.47 against 0.22) is worth about 3 to 4 accuracy points. The 93 vs 97 gap alone is 4. **Execution is now at least as large as musical choice, and above 95% it is larger.**

On a single song, a hard song that fits perfectly (fit 0.75) played at 90% reacts at 0.28; an easy song with fit 0.4 played at 97% reacts at 0.31. Choosing ambitious material only pays if you can play it at 95% or better.

## 3. Ambitious material

### Difficulty data available

- **In the Sim: none.** The 22 attributes include `technical_musicianship` and `complexity`, but `attributes.json` says outright that technical musicianship is "not how hard it is in a rhythm game". They describe the music, not the chart. A proxy built from them (technical x2 + complexity + energy) puts most metal and prog songs in the hard third, which is plausible, but it did not identify the distinctive alternative band below as hard, so it is not usable for rules.
- **In YARG: yes.** `SongEntry[instrument].Intensity` (YARG.Core `PartValues.Intensity`, sbyte, -1 = no rating, else tier 0 to 6) per instrument, from CON `rank` values through YARG's `*DiffMap` thresholds or from song.ini `diff_guitar` etc. There is also `BandDifficulty`. The song sort and search already use them.
- **The career already records what was played on**: `CareerGameplayMonitor` writes `Instrument` and `Difficulty` (Easy to Expert+) into every `AttemptResultRow`. They are not passed into `RawSlotResult`, so the Sim never sees them.
- **Side finding:** because the Sim ignores the difficulty level, a full combo on Easy earns the full FC bonus (+0.20). Any difficulty adjustment should close that.
- The songs themselves are not on this Mac (the YARG song cache here is from 2024 and tiny), so the real intensity spread of the 252-song library could not be checked.

### What hard songs cost today

Proxy-hard songs among a scene's 40 best: played at 90% while the rest are at 97%, fans at 40 gigs drop by 13% (indie), 17% (rock), 1 to 5% (punk, folk: few hard songs), 25% (metal), 45% (prog). Metal and prog are the genres whose best-fitting songs are the hard ones, so they pay this cost all the time.

### The vision test: Band A vs Band B

- **Band A**, safe conventional rock: 13 rock songs with rock fit 0.25 to 0.55, technical and complexity 4.5 or less, experimentalism 4 or less (Suede "She", Twisted Sister, Good Charlotte "The Anthem", Springsteen "Candy's Room"...). Mean rock fit 0.36. Played at **98%**.
- **Band B**, distinctive alternative rock: the 25 most technical and experimental songs with indie fit 0.4 or more (Radiohead "Climbing Up the Walls", Pixies, The National, Dismemberment Plan "The City", Franz Ferdinand, Joy Division...). Mean indie fit 0.66. Played at **91%**.
- 40 seeds, same seed for both bands, policy climb. "B wins" = B has more fans than A.

| Tuning | B beats A, 40 gigs | 60 gigs | A fans @40 | B fans @40 |
|---|---|---|---|---|
| **today** | **10/40** | **15/40** | 238 | 163 |
| smooth curve, today's values (option 0) | 10/40 | 14/40 | 255 | 159 |
| smooth flatter curve only (option 1) | 24/40 | 27/40 | 140 | 171 |
| flatter curve + fit knee 0.55 | 29/40 | 32/40 | 161 | 272 |
| **flatter curve + fit knee 0.65 (recommended)** | **32/40** | **34/40** | 177 | 408 |
| fit knee 0.65 only, today's execution | 21/40 | 21/40 | 323 | 367 |
| execution counts half inside conversion (option 3) | 21/40 | 25/40 | 128 | 138 |
| execution counts 30% inside conversion | 28/40 | 30/40 | 100 | 136 |
| flatter curve + proxy difficulty (+/-2 points) | 24/40 | 26/40 | 118 | 141 |

Today the ambitious band wins a quarter of the time. With the recommendation it wins about four times in five, and A still wins sometimes.

## 4. Options

### Option 0: smooth today's tiers (no rebalance)

Join today's tier centres with straight lines: 85% -0.05, 92.5% +0.03, 97% +0.12. This removes the 94.9 vs 95.1 cliff and changes nothing else (B still wins 10/40). Necessary but not sufficient.

### Option 1: a smooth, flatter execution curve

Piecewise-linear in percent, no steps. Respectable 90 to 94% sits near zero, excellent 95 to 99% is clearly positive, rough playing costs, a fail stays damaging:

| Percent | Execution today | Proposed |
|---|---|---|
| 70% or less | -0.12 | **-0.15** |
| 80% | -0.05 | **-0.07** |
| 85% | -0.05 | -0.03 |
| 88% | -0.05 | -0.006 |
| 90% | +0.03 | **+0.01** |
| 93% | +0.03 | +0.034 |
| 95% | +0.12 | **+0.05** |
| 97% | +0.12 | +0.066 |
| 99% | +0.12 | +0.082 |
| 100% (no FC) | +0.12 | **+0.09** |
| Full combo | +0.20 | **+0.12 to +0.14** (a separate bonus, the one deliberate step: FC is an achievement) |
| Rough or slowed | -0.25 | -0.25 (unchanged) |

Bold rows are the curve's points; the rest are read off the lines. For `tuning.json`, as `[percent, execution]` pairs:

```
"executionCurve": [[0.70, -0.15], [0.80, -0.07], [0.90, 0.01], [0.95, 0.05], [1.00, 0.09]],
"fc": 0.12,
"roughOrSlowed": -0.25
```

(below 0.70 hold -0.15; FC replaces the curve value when the song was full-combo'd). Measured with FC 0.14; FC 0.12 was checked for indie and rock (with the knee change, an all-FC indie band then has 1.5x the fans of a 97% band at 40 gigs instead of 2.3x; rock still about 2.3x) and is the better fit for "exceptional, not decisive".

Effect alone: 93 to 97 is now worth 0.032 instead of 0.09. B wins 24/40. But everybody at 95%+ slows down: indie best set at 97% first sells out at gig 35 (15/20 seeds) instead of 23, which undoes the 12-15b pacing.

### Option 2 (recommended): Option 1 plus `reception.fitKnee` 0.45 to 0.65

The knee is why great songs barely beat good songs. Raising it lets strong fit keep counting: fit term at fit 0.75 goes 0.25 to 0.32, at 0.5 0.22 to 0.25, at 0.25 0.136 to 0.143. Negative fit is unchanged (it already counts in full). This moves the reward from playing better to choosing better, so the overall pace stays where 12-15b put it.

Fans after 40 gigs, best set for the venue unless marked:

| Scene | 88 | 90 | 93 | 95 | 97 | FC (0.14) | middling 97 | poor FC | first sell-out at 93 / 97 |
|---|---|---|---|---|---|---|---|---|---|
| indie | 177 | 240 | 332 | 407 | 584 | 1327 | 180 | 124 | 32 (19/20) / 24 (20/20) |
| rock | 206 | 274 | 392 | 492 | 643 | 1303 | 86 | 89 | 29 (20/20) / 23 (20/20) |
| punk | 158 | 183 | 289 | 372 | 517 | 1279 | 132 | 86 | 31 (19/20) / 26 (20/20) |
| folk | 176 | 233 | 338 | 464 | 594 | 1377 | 118 | 88 | 29 (19/20) / 25 (20/20) |
| metal | 148 | 174 | 271 | 331 | 394 | 1033 | 85 | 36 | 35 (16/20) / 29 (20/20) |
| prog | 170 | 207 | 317 | 449 | 520 | 1234 | 51 | 19 | 30 (18/20) / 24 (20/20) |

- 93 vs 97: 1.5x to 1.8x fans, first sell-out about 6 to 8 gigs later. Noticeable, not decisive.
- 97% pacing is close to today (indie 24 vs 23, fans 584 vs 660).
- Musical choice now outweighs accuracy: best set at 88% roughly equals a middling set at 97% in indie and beats it everywhere else. In reaction points the best vs middling gap equals about 9 or more accuracy points (today 3 to 4).
- A poor set, even full-combo'd, is below a best set at 88%.
- Hard songs at 90% cost 8% (indie), 9% (rock), 14% (metal), 19% (prog) instead of 13/17/25/45%.
- Band B beats Band A in 32/40 seeds (34/40 at 60 gigs).
- Scenarios, 20 seeds: same or better on every one. 7 (tiny venues forever) and 8 (eclectic vs focused) now PASS; 5, 11 and 12 still FLAG.

Watch: a 93% band now grows like a 97% band did before the 12-15b pass, so the mid-game is faster for average players (scenario 12 at 93%: 1234 fans after 50 gigs instead of 669). If that is too fast, the lever is the top of the conversion curve, not execution. A milder version is knee 0.55 (B wins 29/40; 97% indie first sell-out gig 29, fans at 40 about 400).

### Option 3: damp execution inside conversion only

Keep reactions and words as they are, but count execution at half weight in the reaction that converts fans. B wins 21/40, everybody slows (indie 97% first sell-out 35, 15/20), and the 95% cliff stays in what the player reads. Not recommended.

### Option 4: a modest difficulty adjustment (later, on top of Option 2)

Chart ratings are inconsistent, so keep it small and treat it as fairness, not the fix:
- Pass the played instrument's `Intensity` (0 to 6) and the difficulty level from `AttemptResultRow` into `RawSlotResult` / `SongPerformance`.
- Effective percent = percent + 0.5 points per intensity tier above 3, minus 0.5 per tier below (at most +/-1.5 points; unknown intensity = 0). On the Option 1 curve, 1.5 points is about 0.012 reaction: a 91% on a tier-6 chart reads like 92.5%.
- Below Expert, take points off (for example Hard -3, Medium -8, Easy -15), so an FC on Easy no longer earns the full FC bonus.
- The prototype could only use the attribute proxy (+/-2 points); it changed little and did not see Band B as hard, which is why the real YARG intensity is needed if this is built.

## Recommendation

Option 2: replace the execution tiers with the smooth curve above (FC 0.12, rough or slowed -0.25 unchanged) and raise `reception.fitKnee` from 0.45 to 0.65, keeping the 12-15b conversion curve. Accuracy keeps paying through mastery and a visible, smooth reception edge, while song choice becomes the bigger lever and the ambitious 91% band beats the safe 98% band in about four seeds out of five. Add Option 4 later as a small fairness touch once instrument intensity and difficulty level are passed into the Sim.

The curve needs a small code change in `Reception.ExecutionOf` (interpolate instead of thresholds) plus the new tuning field in `WorldData.cs` and `tuning.json`; the knee is a tuning value only. Both belong to whoever owns Rules/Reception now.
