# CareerSim albums (2026-12-16)

The first CareerSim run with EPs and albums (T48). It measures only and changes no balance. Anything that looks off is flagged for T49.

Run: 7 scenes, the 8 album strategies, the 7 Q7 approaches and quarterly singles as the baseline. 5 seeds, 5 years, ~93% played. 560 careers in 140 s on this Mac. Code defaults plus `tuning.json`, 997-song library. Q7 bands use rated songs only.

```
cd band-career/tools/GigSim
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll career --strategies quarterly,albums,q7 --years 5 --seeds 5
```

The Q7 approaches choose their own home scene (the scene their songs fit best), so for them the 7 scenes only give 35 different seeds. q7-reinvent starts in each scene and moves to the scene furthest from it for its second record.

## Headlines

- **It all works end to end.** 2,124 records, no format failures, no record over the artist cap. Album news averages 4.8 inbox messages per career-year, with at most 5 in one week.
- **Album careers beat quarterly singles.** An album every 18 months with two advance singles ends year 5 on a median 8,446 home fans (quarterly: 5,805) and 16,799 elsewhere (quarterly: 3,583).
- **Resonance never decides on its own.** Swapping a record's songs for middle-fitting ones costs a median 0.196 appeal. The album's resonance is a median 0.022. Resonance is the bigger of the two on 6% of records.
- **Flag: reassessment only goes up.** 36% of records are reassessed up and none go down.
- **Flag: the eclectic double album has an artistic advantage.** Median acclaim is 0.73, against 0.27 to 0.47 for the other approaches, and its middle half doesn't overlap with five of the six others. Shoegaze sits at the bottom (0.27).
- **Flag: fans drifting is nearly everywhere.** 92% of careers get a "fans drifting" message, including bands that never change their sound.

## 1. Album strategies

Fans are medians at year 5. Acclaim is reception from 0 to 1 over reviewed records, given as p25 / median / p75.

| strategy | records | home fans | elsewhere | acclaim | record peak (median / p90) | major+ careers |
|---|---|---|---|---|---|---|
| quarterly (singles) | - | 5,805 | 3,583 | - | - | 60% |
| debut after 3 singles | 2.9 | 7,315 | 11,462 | 0.32 / 0.43 / 0.54 | 19,919 / 40,968 | 78% |
| every 18 months, 2 advance | 3.9 | 8,446 | 16,799 | 0.33 / 0.46 / 0.60 | 20,555 / 58,424 | 89% |
| EP route | 5.5 | 7,735 | 16,238 | 0.24 / 0.36 / 0.48 | 13,977 / 30,928 | 86% |
| albums only | 5.0 | 7,174 | 13,656 | 0.36 / 0.47 / 0.59 | 12,901 / 43,032 | 85% |
| underground | 4.0 | 1,513 | 7,798 | 0.36 / 0.47 / 0.61 | 9,903 / 31,793 | 31% |
| inconsistent | 3.5 | 5,854 | 13,370 | 0.38 / 0.49 / 0.59 | 15,134 / 40,691 | 71% |
| reinvention | 4.0 | 8,011 | 19,307 | 0.27 / 0.40 / 0.52 | 20,012 / 44,069 | 86% |
| one-hit follow-up | 4.0 | 8,368 | 16,703 | 0.28 / 0.42 / 0.54 | 17,630 / 47,998 | 88% |

Notes:
- Almost every record gets reviewed (93 to 100%), even underground bands with no promotion. Only 25 debuts (1%) went unreviewed.
- Records make fans elsewhere. Album careers end with 2 to 5 times quarterly's fans outside the home city.
- The S2 tables in the raw output count album tracks as singles ("sngl" 30 to 80), so read them with care for album strategies.

## 2. The seven approaches (Q7)

Success means at least one of these:
- high acclaim: a record at 0.70+ reception or standing;
- a devoted following: 1,000+ devoted fans;
- a breakthrough: the shape, or a record peaking at 25,000+ a week.

| approach | home | acclaim p25 / median / p75 | record peak | fans | acclaim | devoted | breakthrough | any |
|---|---|---|---|---|---|---|---|---|
| short punk | punk | 0.38 / 0.47 / 0.56 | 13,663 | 8,457 | 63% | 100% | 83% | 100% |
| long prog | prog | 0.29 / 0.43 / 0.62 | 3,858 | 2,712 | 89% | 97% | 34% | 100% |
| eclectic double | rock | 0.67 / 0.73 / 0.83 | 28,202 | 24,219 | 97% | 100% | 100% | 100% |
| atmospheric shoegaze | folk | 0.19 / 0.27 / 0.35 | 6,792 | 3,572 | 20% | 94% | 49% | 97% |
| commercial singles-led | pop | 0.36 / 0.42 / 0.49 | 29,739 | 38,595 | 46% | 100% | 100% | 100% |
| intimate, no singles | folk | 0.28 / 0.39 / 0.49 | 4,870 | 5,263 | 63% | 97% | 66% | 97% |
| radical reinvention | all 7 | 0.21 / 0.28 / 0.44 | 12,479 | 16,312 | 20% | 100% | 94% | 100% |

- Every approach succeeds in some seeds. The devoted threshold (1,000) is too low to tell them apart; T49 should raise it.
- Audiences and commercial results differ as they should: commercial and eclectic records sell, prog, intimate and shoegaze stay small.
- **Not met: "no inherent artistic advantage."** These pairs have middle halves that don't overlap:
  - eclectic with punk, prog, shoegaze, intimate and reinvention;
  - commercial with eclectic and shoegaze;
  - punk with shoegaze.
- Likely causes, to check in T49:
  - the eclectic double has 20 tracks drawn from every scene's best songs, so each publication finds songs it likes;
  - the shoegaze band lands in folk, whose publications may not like atmosphere.
- The artist cap never blocked a Q7 album: no record went over 3 songs by one artist, and no pick ran short.

## 3. Story shapes

Percent of records with the shape (a record can have several). 2,124 records.

| shape | records | % | how CareerSim measures it |
|---|---|---|---|
| debut with two singles and little else | 7 | 0.3 | first record; its two most played tracks were singles before it; the rest average under a quarter of them |
| cult classic | 99 | 5 | standing 0.6+, peak under 25k, year 2 at 30%+ of the peak |
| breakthrough | 601 | 28 | the record and its new songs at least doubled the band's following, 1,000+ fans |
| difficult follow-up | 344 | 16 | the one before was loved by 30%+ of its listeners; this one under 70% of that |
| late surprise favourite (track 7+) | 398 | 19 | the surprise favourite is track 7 or later |
| obscure debut, no reviews | 25 | 1 | first record, no review at all |
| publication champions early | 507 | 24 | a champion appears on the first or second record |
| reassessed up | 767 | 36 | a checkpoint story "rose" |
| reassessed down | **0** | **0** | a checkpoint story "fell" |
| overlooked masterpiece | 208 | 10 | the band's most acclaimed record (0.55+) had the fewest reviews or listeners |
| one-off, no era | 136 | 6 | a departure that didn't start an era |
| fans won back | 819 | 39 | a "fans returned" message for the record |
| none | 241 | 11 | |

- Every shape except "reassessed down" appears. No shape dominates: the most common, fans won back, is on 39% of records.
- Surprise favourites: 1,164 of 2,124 records (55%), mostly tracks 2 to 4. Track 9 was the favourite 94 times.
- A new era was recognised in only 6% of careers, even though two strategies change sound on purpose. Reinvention mostly makes one-offs: 10% of a-reinvention records, 29% of q7-reinvent's.

## 4. Broken or wildly off (for T49)

1. **Reassessment never goes down** (0 of 2,124 records, 767 up). Either the inputs (caring, rediscovery, development) only push up, or the "fell" threshold can't be reached.
2. **The eclectic double album wins on acclaim**, and atmospheric shoegaze loses (section 2). The spec wants overlapping acclaim.
3. **Fans drifting is too common:**
   - 92% of careers get a "fans drifting" message, including albums-only bands that never change sound;
   - 79% get "fans returned".
   - Either ordinary variety counts as change, or `album.words.lapsedMin` (10) is too low for big bands.
4. **Eras are rare** (6% of careers), even for bands that change scene halfway. Check `identity` era detection against the two reinvention strategies.
5. **Surprise favourites on 55% of records.** It reads as common rather than a surprise, partly because a record with no singles counts any track.
6. **"Debut with two singles and little else" is very rare** (0.3%). It may need a looser measure, or the album gives every track too much of a lift.
7. **Smaller things:**
   - almost every record is reviewed, even underground and unpromoted ones;
   - the devoted-following check (1,000) passes for nearly everyone.

None of these were tuned here.
