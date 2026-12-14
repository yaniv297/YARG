# CareerSim: S2 release tuning pass (2026-12-15)

Five-year careers, 12 strategies x 5 scenes (indie, pop, punk, metal, folk) x 6 seeds = 360 careers, ~93% played. This run includes the gig-side retune (tuning.json, WorldData.cs), the new London venues, and live play of released songs (Career.Gig.cs). Command:

```
cd band-career/tools/GigSim && ~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll career --scenes indie,pop,punk,metal,folk --seeds 6 --years 5
```

It takes about 75 s (all careers run in parallel). `--set Wom=1.4,AttentionSplit=3` overrides any ReleaseTuning field for a tuning run without rebuilding; `--detail --seed N --scenes indie --strategies quarterly` prints one career.

## What changed (old -> new) and why

ReleaseTuning.cs (code defaults; tuning.json still has no "release" section, so mirror these):

| field | old | new | why |
|---|---|---|---|
| Wom | 1.8 | **1.55** | At 1.8 any song with appeal above ~0.43 spread to most of its scene (every band got a world-saturating hit; frequent bands 75% "exceptional"). At 1.55 a song needs appeal ~0.5+ to spread on its own, which is rare. Very sensitive: 1.5 gives almost no phenomena, 1.6 gives 7% of careers. |
| FollowPrevious | 0.15 | **removed** | Replaced by the attention share below. |
| AttentionWeeks | (new) | **4** | A new A-side's pull on the band's fans fades with age. |
| AttentionSplit | (new) | **2** | Fresh releases compete: pull is divided by (sum of fresh pulls)^2, so singles released close together each reach fewer fans. |
| CatalogueSplit | (new) | **6** | The 4%/week catalogue rate is shared once a band has more than 6 A-sides out. |
| SparkCatalogue | (new) | **8** | A band's spark chance is shared across its catalogue past 8 recordings, so 100 recordings are not 100 lottery tickets. Frequent singles had 30 sparks per career before, ~4 now (quarterly ~4). |
| RepeatConversion | (new) | **0.3** | Someone who already heard the band's other records without becoming a fan converts at 30% of the normal rate. The share of a record's listeners who are new to the band is estimated from the other records' audiences in the scene. |
| BSideFollow | 0.4 (hard-coded) | **0.4** (tunable) | Unchanged value, now in tuning. |
| WorldSize metal | 150,000 | **200,000** | Metal bands were the only scene where releases barely moved anything. Pop:prog is still 10:1. |

Listening.cs formula changes (all within the spec's rules; people not listens, only new listeners convert, promotion buys reach, sparks are exposure, no floor):
- The soft attention share (spec: "split across the band's recent releases, weighted toward the newest") now really splits: rank-based rates (newest 0.5 / previous 0.15 / older 0.04) became an age-fading, shared pull plus a shared catalogue rate.
- Spark chance shared across the catalogue (spec: "calibrated so that many cheap singles aren't a lottery").
- Fan conversion is deduplicated across the catalogue within the week: fans won this week count as fans for the band's other records immediately, and a scene can never gain more fans than it has people. Plus the RepeatConversion damping above.

CareerCmd.cs (reporting and the strategy driver):
- All careers run in parallel (strategies x scenes x seeds), `--set` overrides, `--flopplays`.
- B-sides are now counted. This matters: in the first run a B-side ("Last Nite", indie seed 2) won 16,000 of the band's 24,000 release fans and was invisible in the report.
- Bands adopt and master the next best library songs for their strategy when fewer than 4 unrecorded mastered songs are left (the "songs" column: recorded, and adopted new).
- New strategies: underground (rooms up to 400 only, no promotion, a single every 4 months), inconsistent (singles 6 weeks to 9 months apart, half promoted, 2 to 4 month gig breaks), reinvention (switches to another scene's songs halfway), followup (after a hit, chases it with the songs closest to it).
- Career outcome buckets, radio adds by year, where release fans come from, promoted flops, long-lived niche songs, stories (below), most exceptional and quietest careers.
- Shape definitions: flop is now "people who heard it came back fewer than 1.6 times on average over its life" (or well below the band's usual and gone by week 12), so a heavily promoted single can flop even though promotion keeps feeding it. Rediscovered now needs to beat its first run by half after going quiet. Cult needs a steady second year and no later revival.

Tests (ReleaseTests.cs): 4 new, no existing numbers changed. 227 passing.
- FansAreCountedOnceAcrossTheWholeCatalogue: tiny scenes, five heavily promoted singles: no scene ever has more fans than people, and fans gained equal fans won.
- AFanFromOneSingleIsANewListenerOfTheNextButNeverANewFan.
- SinglesReleasedCloseTogetherSplitTheFansAttention.
- ABandsSparkChanceIsSharedAcrossItsCatalogue.

## Final table

London fans at year 5 (median / 90th percentile), xLive = median of each career's London fans over the live-only band's (same scene and seed). "tier" = median biggest tier sold out (tier 3 = up to 1,000, 4 = up to 2,500, 5 = up to 5,000). Peaks are weekly listens of every released recording, B-sides included.

| strategy | A-sides | songs (new) | London med/p90 | xLive | elsewhere | tier | single peak median / best per career (max) | shapes % (flop, instant, grower, breakthrough, cult, rediscovered) |
|---|---|---|---|---|---|---|---|---|
| live | 0 | 0 | 2,199 / 5,322 | 1.0 | 0 | 3 | - | - |
| quarterly | 17.3 | 35 (0) | 4,016 / 9,348 | 1.7 | 5,748 | 4 | 2,679 / 68,149 (732,686) | 14, 11, 15, 3, 6, 5 |
| onebig | 1.0 | 2 (0) | 2,227 / 6,050 | 1.1 | 321 | 3 | 6,479 / 10,237 (289,551) | 7, 0, 23, 2, 3, 2 |
| frequent | 58.3 | 117 (81) | 8,435 / 14,848 | 3.7 | 32,612 | 5 | 2,220 / 249,846 (688,210) | 26, 25, 11, 2, 6, 6 |
| livefav | 17.3 | 35 (0) | 5,043 / 8,462 | 1.9 | 5,470 | 4 | 3,689 / 48,935 (605,567) | 14, 10, 16, 3, 5, 5 |
| untested | 17.1 | 34 (0) | 4,244 / 7,999 | 1.8 | 7,631 | 4 | 3,195 / 77,479 (682,315) | 14, 12, 14, 3, 5, 5 |
| niche | 17.0 | 34 (0) | 3,752 / 7,725 | 1.5 | 5,022 | 4 | 2,877 / 53,216 (502,752) | 14, 11, 15, 3, 5, 4 |
| crossover | 17.0 | 34 (0) | 4,798 / 9,942 | 1.8 | 5,784 | 4 | 3,053 / 75,805 (526,860) | 17, 13, 12, 4, 4, 6 |
| underground | 13.0 | 26 (0) | 732 / 3,847 | 0.4 | 724 | 2 | 425 / 19,281 (404,033) | 14, 14, 12, 8, 1, 9 |
| inconsistent | 10.8 | 22 (0) | 2,629 / 5,338 | 1.0 | 2,075 | 3 | 1,789 / 37,803 (243,606) | 13, 14, 16, 8, 3, 12 |
| reinvention | 17.2 | 34 (27) | 5,232 / 7,896 | 2.1 | 7,500 | 4 | 2,649 / 78,164 (763,352) | 19, 13, 15, 3, 3, 6 |
| followup | 17.1 | 34 (0) | 4,017 / 9,894 | 1.5 | 6,429 | 4 | 2,909 / 69,631 (709,810) | 16, 13, 15, 2, 5, 5 |

London fans by year (median): live 233 / 610 / 1,040 / 1,585 / 2,199; quarterly 303 / 905 / 1,688 / 3,088 / 4,016; frequent 285 / 1,117 / 3,153 / 6,036 / 8,435.

All 12,180 released recordings: peak p10 197, p25 635, median 2,517, p75 6,927, p90 15,779, p99 162,201. Half peak under 2,500; 5.1% over 25,000; 1.5% over 100,000. 8.7% got a spark (their median peak 10,186 vs 2,208 without).

## Career outcomes (% of careers)

Buckets: obscure = sold out nothing over 400 and no single over 5k a week; modest = sold out up to 1,000 or a 5k+ single; niche = sold out a 2,500 venue, a 25k+ single, or a single still 1k+ a week two years on; major = sold out a 5,000 venue, a 150k+ single or 40k+ fans; exceptional = a 500k+ single or 100k+ fans.

| | obscure | modest | niche | major | exceptional |
|---|---|---|---|---|---|
| live | 3 | 60 | 23 | 13 | 0 |
| quarterly | 0 | 13 | 40 | 40 | 7 |
| onebig | 0 | 50 | 30 | 20 | 0 |
| frequent | 0 | 3 | 17 | 70 | 10 |
| livefav | 0 | 7 | 43 | 43 | 7 |
| untested | 0 | 10 | 43 | 43 | 3 |
| niche | 0 | 13 | 50 | 33 | 3 |
| crossover | 0 | 13 | 43 | 40 | 3 |
| underground | 17 | 27 | 40 | 17 | 0 |
| inconsistent | 0 | 20 | 60 | 20 | 0 |
| reinvention | 0 | 7 | 40 | 50 | 3 |
| followup | 0 | 13 | 47 | 37 | 3 |
| all releases | 2 | 16 | 41 | 38 | 4 |

Per scene (release strategies): indie 0 / 5 / 39 / 56 / 0, pop 0 / 9 / 23 / 56 / 12, punk 3 / 32 / 52 / 14 / 0, metal 5 / 27 / 52 / 14 / 3, folk 0 / 8 / 41 / 48 / 3.

| scene | London (releases) | elsewhere | best peak per career | single peak | live-only London |
|---|---|---|---|---|---|
| indie | 5,314 | 4,876 | 27,994 | 3,132 | 5,322 |
| pop | 6,929 | 26,419 | 194,689 | 6,735 | 1,670 |
| punk | 2,549 | 3,060 | 21,441 | 1,580 | 2,057 |
| metal | 1,995 | 2,285 | 18,673 | 1,292 | 1,414 |
| folk | 4,866 | 8,620 | 82,389 | 2,620 | 2,534 |

Most exceptional careers: pop/frequent seed 6 (12,587 London + 59,777 elsewhere, "Simple Song" 688k), pop/niche seed 3 (B-side "Hold On Loosely" 503k), folk/quarterly seed 1 (B-side "Catch My Disease" 522k), and the seed-6 "Stayin' Alive" save in pop and metal. No career reached 100k fans. The quietest: underground metal and punk bands with 450 to 660 London fans and a best single of 1,000 to 4,500.

## Top singles and cases

Biggest: "Stayin' Alive" (B-side), metal/reinvention seed 6: 1,811 a week at week 12, then a spark and word of mouth carried it to 763,352 in week 39, 440,736 a week at week 52 and 74,923 two years on. Most of the top 10 are slow growers that peak between weeks 16 and 39. The same song tops several strategies in one seed because a song's hidden recorded resonance belongs to the save.

Heavily promoted flop: "Brass In Pocket", pop/onebig seed 5, big campaign and a video: heard by 43,274, peak 11,594 in week 3, 891 by week 12, 8 a week a year on, 0 fans won. Only 1 of the 30 big campaigns flopped (they all went on each band's best-fitting song); 12% of A-sides with a small campaign flopped, 22% of unpromoted ones.

Long-lived niche songs: "Animal Midnight", indie/livefav seed 3: peak 10,929, still 5,860 a week two years on, 1,063 fans. "In Dreams", pop/niche seed 1: peak 8,848, 5,038 a week two years on. "Angels" (B-side), pop/niche seed 3: 6,125 a week two years on.

Stories:
- "Doubted then sung back" (live debut below Warm, released anyway, became a hit at 2x the band's usual peak, crowd sang it back 8+ weeks after release) happened in 22 to 30 of 30 careers for every release strategy except onebig. Example: folk/quarterly seed 1, "Catch My Disease" (B-side) debuted at Omeara at 0.08 in year 1, was released in year 4, peaked at 521,791 a week in week 22, and was sung back at the Roundhouse a year later with everyone knowing it.
- "Live favourite, record flop" (2+ gigs at Warm or better before release, then a flop): 2 to 6 careers of 30 per strategy. Example: "Mrs. Robinson", folk/quarterly seed 1, averaged 0.41 over 159 gigs, then peaked at 12,901 and won no fans.

Radio (quarterly): about 1.5 pitched adds per career in year 1 (4 singles pitched to 7 stations), 5 in year 5; unpitched adds 0.2 in year 1, 2.6 in year 5. 63% of pitched singles get at least one station.

## What's still off

1. **Frequent singles still clearly beat quarterly**: 8,435 vs 4,016 London fans, 32,612 vs 5,748 elsewhere, 10% exceptional. Attention share, catalogue share, spark share and repeat conversion each helped (frequent was 10.5x live, now 3.7x) but did not close it. The cause is the hidden recorded resonance: 73 to 80% of a band's release fans come from its top 3 records, and frequent bands record 117 songs (81 adopted) vs 35, so they draw many more chances at an outlier. Options for the vision side: a band-level component in recorded resonance (a band's songs share its recorded sound, so more songs don't sample independent outliers), or making adopting and mastering new songs cost real time and money (CareerSim masters them for free, and funds are never short).
2. **B-sides are too often the big song**: a B-side is the career's biggest record in 136 of 330 release careers and outdoes its A-side 17% of the time. Choosing the A-side by fit has little edge because resonance dominates appeal among a band's best-fitting songs, and promotion is small next to word of mouth. Cutting BSideFollow to 0.2 barely changed it.
3. **Quarterly is 1.7x live-only London**, under the 2 to 4x guidance, because the gig side now grows live-only bands much faster (indie live-only 5,322 London, the same as releasing indie bands). Elsewhere fans are where releases show.
4. **Scenes are uneven**: pop bands are 12% exceptional and 56% major, punk and metal 14% major. Most exposure scales with scene size (radio reach, spark size, general promotion), so the same song reaches 5 to 10x more people in pop.
5. **Wom is a knife edge**: 1.5 to 1.6 moves exceptional careers from under 1% to 7%. Exceptional careers cluster in a few saves (seed 6) because they come from one song with a large hidden resonance.
6. **The "doubted then sung back" story is common**, not special: most debuts are below Warm (new songs start cold) and London fans hear every release, so half the crowd knowing a hit is easy. If it should be a rare milestone, the sung-back rule or the story's debut threshold needs a look.
7. **onebig is a non-strategy** over five years (one single, ~1.1x live-only): fine as a test that money doesn't buy success, but a "one big single a year" variant would say more about promotion.
8. Shapes: "instant" is high for frequent bands (25%) because their typical peak is low; "rediscovered" is 4 to 12% of records, a bit above "a few percent".
