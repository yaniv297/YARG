# Single choice on 997 rated songs (2026-12-16)

A follow-up to careersim-2026-12-16-accuracy.md, asked for in DECISIONS.md ("Single choice: first reaction to the balancing results"). The decision is whether to change the record side to `release.fitKnee` 0.65 + `release.likeMid` 0.29 ("the recommendation"; likeMid lives in the `release` section). Nothing was changed in the repo: this is measurement only.

## Answer: approve the knee

On the real 997-song library the recommendation does what it was meant to:
- **Choosing well matters.** The best-fitting song beats the band's median song 64% of the time, against 49% for a random pick (56% vs 48% today). It flops half as often (8% vs 15%).
- **It stays unpredictable.** The best-fitting song is the band's best of ten only 14% of the time.
- **All three approaches stay valid.** The order is: informed 80%, then best fit 64%, then commercial 57%, then the artistic gamble 55%, then random 49%. The gamble is no longer worse than random in the upper tail.
- **Careers barely move.** Exceptional careers go from 6% to 7%, and the median single peak from 2,813 to 3,441.

One thing to know before approving: **the live favourite's lead comes entirely from the live/recorded resonance correlation.** The Sim gives a record no head start from crowds who already know the song live (section 2). That is a design gap, not a tuning problem.

## How it was run

- **Pinned copy.** The Sim, GigSim, data and the 997-song library were copied at commit 6f679d0 to the scratchpad (`pin997`), and every run used that copy, not the repo.
- **The 552 comparison** uses the same code with the old library: 552 songs, only 252 of them rated. The other 300 used their genre's average profile.
- **The choice experiment** is the same as in the accuracy report:
  - 700 bands (7 scenes x 100 seeds), each with ten mastered songs drawn from its scene's top 40, after 16 gigs;
  - each of the ten is released alone from the same saved state, with a small campaign and a radio pitch;
  - each is followed for two years with no more gigs.
- **"x band"** is a song's peak week over the band's median song (the middle of its ten).
- **Flop:** under 1.6 plays per person reached over its life. Or: under 40% of the band's usual early peak, and down to a quarter of its own peak by week 12.
- **Breakthrough:** after week 4, a week at 4x the week before and at least 2x the band's usual early peak.
- **Best of ten:** how often the pick was the band's biggest record. Chance is 10%.
- **Commands** (GigSim in the pinned copy; `--root` picks the library):

```
GigSim choice --seeds 100 [--set FitKnee=0.65,LikeMid=0.29] [--set ResonanceCorrelation=0] [--no-head-start] [--no-promo-bench]
GigSim choice --scenefit
GigSim career --seeds 10 [--set FitKnee=0.65,LikeMid=0.29]
```

- Each choice run takes about 17 s. Each career run takes 2.5 to 3 min.

## 1. Outcome distributions per pick (997 songs)

**Today (record knee 0.45, likeMid 0.25):**

| pick | p10 | p25 | p50 | p75 | p90 | above band median | best of ten | flop | breakthrough |
|---|---|---|---|---|---|---|---|---|---|
| best fit | 0.76 | 0.95 | 1.02 | 1.57 | 3.41 | 56% | 12% | 11% | 7% |
| random | 0.73 | 0.92 | 1.00 | 1.37 | 3.04 | 48% | 10% | 15% | 6% |
| live favourite | 0.96 | 1.04 | 1.50 | 3.56 | 13.38 | 81% | 29% | 4% | 9% |
| most accessible | 0.77 | 0.94 | 1.00 | 1.53 | 3.22 | 53% | 10% | 12% | 7% |
| broadest appeal | 0.80 | 0.96 | 1.01 | 1.68 | 4.38 | 57% | 12% | 14% | 7% |
| most unconventional | 0.73 | 0.92 | 1.00 | 1.38 | 2.59 | 49% | 10% | 14% | 6% |
| worst fit | 0.70 | 0.88 | 1.00 | 1.23 | 2.76 | 44% | 9% | 20% | 7% |

**Recommendation (record knee 0.65, likeMid 0.29):**

| pick | p10 | p25 | p50 | p75 | p90 | above band median | best of ten | flop | breakthrough |
|---|---|---|---|---|---|---|---|---|---|
| best fit | 0.77 | 0.96 | 1.16 | 2.05 | 5.01 | 64% | 14% | 8% | 7% |
| random | 0.67 | 0.88 | 1.00 | 1.45 | 3.43 | 49% | 10% | 15% | 6% |
| live favourite | 0.92 | 1.05 | 1.62 | 3.75 | 13.88 | 80% | 29% | 4% | 9% |
| most accessible | 0.73 | 0.93 | 1.04 | 1.70 | 3.70 | 57% | 11% | 11% | 7% |
| broadest appeal | 0.72 | 0.91 | 1.00 | 1.67 | 4.10 | 53% | 11% | 14% | 7% |
| most unconventional | 0.70 | 0.92 | 1.03 | 1.58 | 3.32 | 55% | 11% | 12% | 6% |
| worst fit | 0.59 | 0.79 | 0.99 | 1.12 | 2.45 | 38% | 7% | 23% | 7% |

- Fit vs peak rank correlation inside a band: 0.09 today, 0.25 recommended. Live reaction vs peak: 0.38 and 0.40.
- Median peaks in listens a week: random 1,582 today, 1,763 recommended; best fit 1,771 and 2,364.

**Histogram, recommendation** (% of releases by x band; one # = 2%):

```
               best fit                    random                      live favourite
<0.25x      0%                          2% #                        0%
0.25-0.5x   3% ##                       3% ##                       1%
0.5-1x     31% ###############         43% #####################   17% #########
1-2x       40% ####################    35% ##################      40% ####################
2-4x       14% #######                  8% ####                    18% #########
4x+        11% ######                   9% ####                    24% ############
```

The full histograms for every pick and both settings are in the run outputs, listed at the end.

## 2. Where the live favourite's lead comes from

There are two possible sources:
- **Correlation:** a song's recorded resonance is drawn 0.5-correlated with its live resonance.
- **Head start:** London crowds who know and like the song from gigs.

For the head start, I searched the Sim for every place a record could read the live history. The only trace is the song's reputation (`Known` x `Attachment`). It feeds the popularity number, which decides the "caught on" milestone and gig text, but never listening, fans, radio or sparks. "Head start off" wipes that reputation from the saved state just before release. The pick itself still uses the crowds' reactions.

Share of live favourites above the band's median song (today's settings, 700 bands):

| | head start on | head start off |
|---|---|---|
| correlation 0.5 | **81%** | 81% (identical outcomes) |
| correlation 0 | 50% | 50% |

- **All of the lead is the correlation.** With it at 0, the live favourite is no better than random (50%, flop 13%, best of ten 10%), and the live reaction vs peak correlation drops from 0.38 to 0.07.
- **The head start does nothing**, because nothing in the listening model reads it. The band's fans hear every song the same way whether or not they sang it at gigs.
- With the recommendation and correlation 0, the live favourite is 53% and best fit 68%. So the knee and the correlation are independent: one rewards reading the scene, the other rewards listening to the crowd.
- **For Yaniv:** if "they already love it live" should help the record, it needs a small new rule. For example, London fans who know the song hear it in the first weeks and like it more (`FanWarmth` scaled by `Known` x `Attachment`). That would make part of the live favourite's lead earned rather than hidden. Not built, since it is a new mechanic.

## 3. Three approaches

- **Informed** = live favourite.
- **Commercial** = most accessible (catchiness + accessibility). This is the closest thing the player can see to "suitable for a wider audience".
  - I also measured **broadest appeal**: fit to every scene, weighted by scene size. That is what the Sim's campaigns treat as "compatible".
  - Broadest appeal helps today (57%) but drops to 53% under the recommendation, because the home scene counts for more. Most accessible is the better commercial proxy.
- **Artistic gamble** = most unconventional (experimentalism + complexity).

| approach | setting | p10 | p50 | p90 | above median | best of ten | flop | breakthrough |
|---|---|---|---|---|---|---|---|---|
| informed | today | 0.96 | 1.50 | 13.38 | 81% | 29% | 4% | 9% |
| informed | recommended | 0.92 | 1.62 | 13.88 | 80% | 29% | 4% | 9% |
| commercial | today | 0.77 | 1.00 | 3.22 | 53% | 10% | 12% | 7% |
| commercial | recommended | 0.73 | 1.04 | 3.70 | 57% | 11% | 11% | 7% |
| gamble | today | 0.73 | 1.00 | 2.59 | 49% | 10% | 14% | 6% |
| gamble | recommended | 0.70 | 1.03 | 3.32 | 55% | 11% | 12% | 6% |
| (random) | recommended | 0.67 | 1.00 | 3.43 | 49% | 10% | 15% | 6% |

- **The first two give useful advantages.** Informed is strong but far from certain: it is the best of ten only 29% of the time. Commercial is a modest edge (+8 points over random) with fewer flops.
- **The gamble is not foolish under the recommendation.** It is a little better than random on the median and on flops (12% vs 15%), with about the same upper tail.
- It has no special upside tail: its p90 (3.32) is about random's (3.43). Today it is slightly worse than random at the top (2.59 vs 3.04), so the recommendation helps it.
- No fix is needed. If Yaniv wants the gamble to feel like a gamble (lower median, bigger tail), the smallest lever would be a little extra recorded-resonance spread for high-experimentalism songs. That is a new rule, not measured here.

## 4. Scene compatibility, 997 vs 552

Library songs each scene likes (fit above 0.2 / 0.4 / 0.6), and the fit at ranks 1, 10, 20 and 40:

| scene | 997: >0.2 / >0.4 / >0.6 | 997: #1 / #10 / #20 / #40 | 552: >0.2 / >0.4 / >0.6 | 552: #1 / #10 / #20 / #40 | 552: rated songs in top 40 |
|---|---|---|---|---|---|
| indie | 373 / 133 / 25 | 0.77 / 0.77 / 0.74 / 0.53 | 319 / 242 / 59 | 0.73 / 0.73 / 0.70 / 0.60 | 24 |
| rock | 399 / 143 / 30 | 0.79 / 0.79 / 0.66 / 0.58 | 362 / 215 / 83 | 0.76 / 0.76 / 0.62 / 0.61 | 20 |
| pop | 419 / 142 / 28 | 0.78 / 0.72 / 0.63 / 0.53 | 318 / 109 / 17 | 0.74 / 0.68 / 0.59 / 0.58 | 19 |
| punk | 200 / 35 / 16 | 0.78 / 0.74 / 0.49 / 0.38 | 275 / 38 / 15 | 0.74 / 0.71 / 0.60 / 0.37 | 20 |
| metal | 128 / 34 / 16 | 0.79 / 0.76 / 0.52 / 0.38 | 69 / 53 / 16 | 0.75 / 0.72 / 0.58 / 0.58 | 16 |
| folk | 293 / 61 / 17 | 0.74 / 0.62 / 0.56 / 0.44 | 285 / 34 / 9 | 0.71 / 0.59 / 0.57 / 0.40 | 22 |
| prog | 142 / 29 / 20 | 0.79 / 0.79 / 0.66 / 0.38 | 156 / 37 / 21 | 0.74 / 0.74 / 0.63 / 0.29 | 23 |

- **The old library was flattered by genre-average songs.** In 552, about half of every top 40 were unrated songs sharing one genre profile.
  - In metal, 24 of the top 40 were unrated, and ranks 20 to 40 all sat at fit 0.58. That is why metal bands' songs looked so uniform (ten-song fit range 0.17).
  - With real ratings, metal's top 40 runs from 0.79 down to 0.38, and the ten-song range is 0.40.
- **Metal and prog are now the narrowest scenes.** Each has only 16 to 20 songs above 0.6 and about 30 above 0.4. Their top 40s reach down to 0.38, so a metal or prog band holds a mix of very good and middling fits.
  - This is where choice should matter most, and it does (table below).
  - If narrow scenes should feel less thin, more rated metal and prog songs would help more than any tuning.
- Indie, rock and pop have 130 to 140 songs above 0.4, so their top 40s are all good fits (range 0.21 to 0.24). Fit can't separate those songs much, whatever the knee.

**Choice gap by scene** (best fit vs random, share above the band's median song):

| scene | 552 today | 552 recommended | 997 today | 997 recommended | 997 ten-song fit range |
|---|---|---|---|---|---|
| indie | 56 / 49 | 69 / 50 | 64 / 49 | 69 / 50 | 0.24 |
| rock | 47 / 49 | 60 / 49 | 49 / 48 | 53 / 49 | 0.21 |
| pop | 47 / 49 | 56 / 50 | 52 / 50 | 60 / 50 | 0.24 |
| punk | 46 / 48 | 56 / 47 | 50 / 48 | 56 / 48 | 0.39 |
| metal | 70 / 47 | 78 / 49 | 63 / 48 | 74 / 49 | 0.40 |
| folk | 54 / 47 | 62 / 48 | 56 / 48 | 68 / 48 | 0.30 |
| prog | 52 / 47 | 64 / 47 | 58 / 48 | 65 / 49 | 0.41 |

- **The recommendation helps in every scene.** Metal (74%), indie (69%), folk (68%) and prog (65%) get the clearest edge.
- **Rock stays weakest (53%).** Its top 40 is the flattest (range 0.21), so the songs are too alike in fit for fit to decide. That is honest: in rock, the crowd's reaction is the better guide (80%).
- The live favourite is 69% to 89% in every scene, under both settings.

## 5. Career check, 997 songs (10 seeds, 910 careers)

Buckets are obscure / modest / niche / major / exceptional.

| | today | recommended |
|---|---|---|
| all releases | 2/6/31/55/6 | 1/3/33/56/7 |
| quarterly | 0/1/29/61/9 | 0/1/29/63/7 |
| frequent | 0/0/13/61/26 | 0/0/16/60/24 |
| live only | 0/13/41/46/0 | 0/13/41/46/0 |
| median single peak | 2,813 | 3,441 |
| quarterly London / elsewhere fans | 6,838 / 6,385 | 6,938 / 7,796 |
| frequent London / elsewhere fans | 9,105 / 22,397 | 8,816 / 22,978 |
| B-side is the career's biggest record | 34% | 30% |
| exceptional by scene (indie, rock, pop, punk, metal, folk, prog) | 13, 11, 16, 2, 2, 2, 1 | 9, 16, 22, 1, 1, 1, 1 |

- **Exceptional careers barely move: 6% to 7%.** The recommendation lifts the typical record and the payoff for good choices, not the jackpot rate.
- **The real ratings themselves changed the live side.** On the same 10 seeds, live-only bands had a median of 5,658 London fans at 552 songs. At 997 it is 4,296. The likely cause is that the narrow scenes' top 40s now hold real middling fits instead of genre averages.
  - Folk falls the most: exceptional 7% at 552 to 2% now, and modest careers 3% to 13%.
  - This comes from the library, not the knee, and is worth a look on its own.

## Run outputs

All in `/private/tmp/claude-501/s/702978758508/scratchpad/sc/`:
- choice runs: `c997-today.txt`, `c997-rec.txt`, `c997-today-corr0.txt`, `c997-today-nohead.txt`, `c997-today-both.txt`, `c997-rec-corr0.txt`, `c552-today.txt`, `c552-rec.txt`;
- scene fit: `fit997.txt`, `fit552.txt`;
- careers: `k997-today.txt`, `k997-rec.txt`.

The pinned copies are `pin997` and `pin552` in the same scratchpad. The only tool changes are in the pinned GigSim's ChoiceCmd.cs: the broadest appeal pick, distributions and histograms, the per-scene gap, `--no-head-start` and `--scenefit`. The repo is untouched.
