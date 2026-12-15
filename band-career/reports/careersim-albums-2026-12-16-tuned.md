# CareerSim albums, tuned (2026-12-16)

T49, Mac part. This works through the seven flags in the first album report (`careersim-albums-2026-12-16.md`, kept as is). Five of them were rules misbehaving, not numbers. Each rule fix was made test-first, then the new S3 placeholders were tuned with CareerSim.

Run: same as the first report. 7 scenes, the 8 album strategies, the 7 Q7 approaches and quarterly singles. 5 seeds, 5 years, ~93% played, 560 careers in about 120 s. Code defaults plus `tuning.json`.

```
cd band-career/tools/GigSim
~/.dotnet/dotnet bin/Release/net10.0/GigSim.dll career --strategies quarterly,albums,q7 --years 5 --seeds 5 --diag
```

`--diag` is new. It prints why each flag happens:
- felt change at release and the lapses after it;
- era distances;
- surprise favourite ratios;
- the reassessment terms;
- the press tracks part against the average track.

## Headlines

| flag | before | after | what it was |
|---|---|---|---|
| 1. reassessment never goes down | up 36%, down 0% of records | up 13%, down 6% | rule: rediscovery could only push up |
| 2. eclectic double dominates acclaim | median 0.73 (others 0.27 to 0.47) | 0.41 (others 0.22 to 0.45) | rule: each publication heard only its favourite tracks |
| 3. fans drifting everywhere | lapsed message in 92% of careers, returned in 79% | 11% and 10%, nearly all reinvention bands | rule: every single and odd album track counted as a change |
| 4. eras rare | 6% of careers | 11%; q7-reinvent 86%, a-reinvention 57%, steady bands 0 to 6% | rule: singles broke a change in progress, plus eraDistance |
| 5. surprise favourites common | 55% of records | 31% | rule and numbers: any lead counted, at any time |
| 6. two singles and little else | 0.3% | 0.3% (4% of debuts with a looser measure) | left as is, design question |
| 7. 1,000-devoted bar too low | 94 to 100% pass | new measure: 0 to 91%, separates approaches | measure, proposed below |

- Sim tests 374 passed (was 367). Save tests 36 passed.
- No S1 or S2 balance value was touched. One S3 rule does change singles-only careers: quarterly bands now lose fewer fans to "change" (section 6).
- Album news in the inbox fell from 4.8 to 3.2 messages per career-year, with at most 4 in a week (was 5), mostly because the drifting messages went.

## 1. Reassessment goes both ways

**Cause.** The rediscovery term was `weight x min(1, share of committed listeners who are new since the last look / 0.25)`. The typical share is 0.38, so nearly every record got the full +0.15 at every checkpoint, and no other term could pull it down.

**Fix.** Rediscovery is now measured against the usual trickle:
- `weight x clamp((share - rediscoveryMid) / rediscoveryFull, -1, 1)`, with the new `album.reassess.rediscoveryMid` 0.42;
- a record nobody new finds fades, one that keeps being found rises, and the usual trickle moves nothing;
- the development term now compares eras by their EPs and albums (see section 4).

Test: `ReassessTests.ARecordNobodyNewFindsFadesAndOneThatKeepsBeingFoundRises`.

| | before | after |
|---|---|---|
| reassessed up (story) | 767 (36%) | 284 (13%) |
| reassessed down (story) | 0 | 127 (6%) |
| after minus before at a checkpoint, p10 / median / p90 | always up | -0.13 / +0.02 / +0.21 |

Up is still about twice as common as down. Down needs a record whose listeners stopped coming. Up also has reconsideration and development behind it. See question 3.

## 2. Acclaim: the eclectic double no longer wins

**Cause.** A publication scored the tracks part with each of its scenes' ears separately and summed them. Each ear found its own favourite tracks, so a 20-track record with something for every scene scored high with every ear. The diag showed the eclectic record's best few tracks sat 0.43 above its average track. A normal record's gap is about 0.10.

**Fix (Press.Taste).**
- A publication hears each track once, with all its ears blended: per-track appeal is the taste-weighted mean over its scenes.
- The best few tracks then count, less `album.press.fillerWeight` (0.3) times how far the average track falls below them, past `fillerFree` (0.2). A long record with a lot of tracks nobody at that publication likes pays a little for it.
- Leanings, shape taste and resonance are unchanged.

Test: `AlbumPressTests.APublicationWithSeveralScenesEarsHearsEachTrackWithAllOfThem`. In it, big-mag's taste for a mixed record went from 0.26 (best single-scene record 0.14) to 0.147 against 0.139.

**Publications** (`publications.json`), small changes for the atmospheric record:
- static-hum: folk reach 0.01 to 0.02, and a shape taste that likes consistency (variation -0.5);
- long-field: leans to atmosphere (0.2).

These moved shoegaze only a little (median acclaim 0.27 before, 0.22 after all changes). See question 1.

### Q7 acclaim (reviewed records, p25 / median / p75)

| approach | before | after | high acclaim (a record at 0.70+), before / after |
|---|---|---|---|
| short punk | 0.38 / 0.47 / 0.56 | 0.33 / 0.41 / 0.50 | 63% / 20% |
| long prog | 0.29 / 0.43 / 0.62 | 0.31 / 0.45 / 0.66 | 89% / 69% |
| eclectic double | 0.67 / 0.73 / 0.83 | 0.32 / 0.41 / 0.51 | 97% / 17% |
| atmospheric shoegaze | 0.19 / 0.27 / 0.35 | 0.16 / 0.22 / 0.29 | 20% / 6% |
| commercial singles-led | 0.36 / 0.42 / 0.49 | 0.34 / 0.39 / 0.46 | 46% / 26% |
| intimate, no singles | 0.28 / 0.39 / 0.49 | 0.25 / 0.37 / 0.49 | 63% / 49% |
| radical reinvention | 0.21 / 0.28 / 0.44 | 0.19 / 0.26 / 0.39 | 20% / 3% |

Acclaim overlap (middle halves that don't overlap):
- before: 8 pairs (eclectic with five others, commercial with eclectic and shoegaze, punk with shoegaze);
- after: 4 pairs, all with shoegaze (punk, prog, eclectic and commercial).

Album strategies moved only slightly: medians 0.35 to 0.44, against 0.36 to 0.49 before.

## 3. Fans drift only on a felt change

**Causes.**
- Listening felt change per track against each song's own sound. Any album track or single a little off the band's usual sound counted as a change, so steady bands lost about 130 fans a record.
- Singles on their own were compared with the same room as a whole record's average, although one song always strays further.

**Fix (ChangeModel.FeltFor).**
- A track on an EP or album, advance singles included, is felt as its record: the tracks' average sound, with the usual `change.free`.
- A song on its own is felt only past the new `album.change.songFree` (2.6).

Tests: `ChangeTests.ASongALittleOffTheBandsUsualSoundLosesNobody` (was 18 lapsed) and `AnAlbumInTheBandsSoundLosesNobodyThroughItsOddTracks` (was 268).

| | before | after |
|---|---|---|
| careers with a "fans drifting" message | 92% | 11% |
| careers with a "fans returned" message | 79% | 10% |
| records with "fans won back" | 39% | 4% (q7-reinvent 34%, a-reinvention 11%) |
| albums-only and underground bands, lapses per record | about 130 | 0 |
| q7-reinvent, lapses per record | | 201 (833 when felt is 0.3+) |

## 4. Eras: a real reinvention becomes one

**Causes (diag).**
- A reinvention record was 2.3 to 3.6 from its era, and steady bands' records sat at 0.9 (p90 1.5). So the distance was fine, but singles got in the way:
  - early singles made the first era, and the debut album then looked like a change;
  - a single in the new sound between two new-sound records broke the chain of changes waiting, so each record became a one-off.

**Fixes (IdentityWeek).**
- An era without an EP or album is joined by the first EP or album and anything pending. Early singles no longer make the debut a change.
- Eras and pending changes are compared by their EPs and albums (`IdentityModel.SoundOfRecords`), falling back to all releases.
- A single has more room: `eraDistance + album.identity.singleSlack` (0.6). It never ends a change in progress. It joins the era if it's close, otherwise it joins the changes waiting, or is a one-off if it's far from those too.
- `album.eraDistance` 2.0 to 1.7.

Tests: `IdentityTests.EarlySinglesDontMakeTheFirstRecordAChange` and `AnOddSingleDuringAChangeDoesntUndoIt`.

| | before | after |
|---|---|---|
| careers with a new era (all) | 6% | 11% |
| q7-reinvent | mostly one-offs (29% of records) | new era in 86% of careers, one-offs on 7% of records |
| a-reinvention | mostly one-offs (10% of records) | new era in 57%, one-offs on 9% |
| steady strategies (albums only, underground, followup, every18, Q7 others) | | 0 to 6% |

## 5. Surprise favourites are rarer

**Fix (AlbumWeek.SurpriseFavourite).**
- A non-single track must be clearly ahead: `album.surpriseMargin` (4) times the best single's engaged listeners.
- It must happen within the record's first `album.surpriseWeeks` (26) weeks. Overtaking singles that faded years later is no surprise.

Test: `AlbumListeningTests.ASurpriseFavouriteIsClearlyAheadOfTheSinglesAndFoundInTheRecordsFirstMonths`.

| | before | after |
|---|---|---|
| records with a surprise favourite | 1,164 (55%) | 657 (31%) |
| late favourite (track 7+) | 19% | 12% |
| by approach | | commercial 22%, shoegaze 34%, normal strategies 37 to 54%, punk 63%, eclectic 69% |

A record with no singles still counts any clear favourite. The margin has diminishing returns: 1.5 gave 45%, 2.5 gave 38%, 4 gives 31%. Singles hold fewer engaged listeners than the best of eight or more other tracks, by structure. Punk (12 short tracks) and eclectic (20) have many tracks, so one of them is often far ahead. See question 2.

## 6. Two singles and little else, and S2 side effects

"Debut with two singles and little else" is still 7 records (0.3%). A looser measure (the rest average under half the smaller single, not a quarter) finds 23 of 525 debuts (4%). The album lifts every track: fans who heard the singles hear the whole record. That is the S3 design working. Question 4.

**SongFree reaches singles-only careers.** Quarterly singles bands lost fans to every off-sound single before this fix. Quarterly at year 5, median:

| | first S3 report | tuned |
|---|---|---|
| London fans | 5,805 | 5,953 |
| fans elsewhere | 3,583 | 4,347 |
| major+ careers | 60% | 58% |

The S2 accuracy report (before T46 added lapses) had quarterly at 6,851 London and 5,457 elsewhere. So this moves S2 back towards its tuned numbers rather than away.

## 7. Q7 success: a better devoted measure

1,000+ devoted fans passes for 94 to 100% of every approach, because every band that plays for five years gets there.

The proposed measure: **40%+ of the band's fans are devoted** (and still 1,000+). It asks whether the people who follow the band care deeply, which is what a devoted following means. It doesn't reward size, which breakthrough already covers.

| approach | devoted share p25 / median / p75 | old: 1,000+ devoted | new: 40%+ devoted | any success, old | any success, new |
|---|---|---|---|---|---|
| short punk | 0.28 / 0.33 / 0.41 | 100% | 26% | 100% | 97% |
| long prog | 0.49 / 0.54 / 0.65 | 97% | 91% | 100% | 100% |
| eclectic double | 0.18 / 0.22 / 0.24 | 100% | 0% | 100% | 100% |
| atmospheric shoegaze | 0.39 / 0.44 / 0.56 | 94% | 63% | 94% | 89% |
| commercial singles-led | 0.19 / 0.22 / 0.25 | 100% | 0% | 100% | 97% |
| intimate, no singles | 0.24 / 0.33 / 0.43 | 97% | 26% | 100% | 97% |
| radical reinvention | 0.24 / 0.29 / 0.37 | 100% | 14% | 100% | 100% |

Two other measures were tried and dropped:
- a record's core listeners as a share of everyone who tried it: medians 0.006 to 0.04, and it favours the big records;
- careers with a record whose core is 5%+: 0 to 31%, also led by the big sellers.

With the new measure each approach has its own strengths:

| approach | high acclaim | devoted (new) | breakthrough | fans (median) | strength |
|---|---|---|---|---|---|
| short punk | 20% | 26% | 80% | 9,056 | breakthroughs in a small scene |
| long prog | 69% | 91% | 34% | 3,136 | acclaim and a devoted core, small audience |
| eclectic double | 17% | 0% | 100% | 33,808 | big audience, no core |
| atmospheric shoegaze | 6% | 63% | 46% | 3,694 | a devoted core only |
| commercial singles-led | 26% | 0% | 97% | 37,406 | the biggest peaks: 34% of careers exceptional |
| intimate, no singles | 49% | 26% | 69% | 5,373 | acclaim, some devotion |
| radical reinvention | 3% | 14% | 97% | 18,034 | new audiences, little acclaim |

## 8. Outcome distributions (tuned)

Year 5 medians. Acclaim is over reviewed records.

| strategy | records | London | elsewhere | acclaim p25 / median / p75 | record peak median / p90 | major+ (before) |
|---|---|---|---|---|---|---|
| quarterly (singles) | - | 5,953 | 4,347 | - | - | 58% (60%) |
| debut after 3 singles | 2.9 | 7,511 | 13,132 | 0.30 / 0.39 / 0.53 | 19,592 / 43,361 | 88% (78%) |
| every 18 months | 4.0 | 7,939 | 17,950 | 0.28 / 0.43 / 0.55 | 20,751 / 52,898 | 89% (89%) |
| EP route | 5.5 | 7,680 | 18,119 | 0.22 / 0.35 / 0.49 | 13,495 / 32,376 | 86% (86%) |
| albums only | 5.0 | 7,321 | 13,854 | 0.31 / 0.44 / 0.56 | 13,525 / 43,492 | 82% (85%) |
| underground | 4.0 | 1,757 | 8,312 | 0.33 / 0.44 / 0.55 | 9,201 / 30,187 | 32% (31%) |
| inconsistent | 3.5 | 5,556 | 13,906 | 0.29 / 0.43 / 0.56 | 13,758 / 41,261 | 71% (71%) |
| reinvention | 4.0 | 8,299 | 20,747 | 0.22 / 0.36 / 0.47 | 19,227 / 37,087 | 94% (86%) |
| one-hit follow-up | 4.0 | 8,612 | 21,639 | 0.26 / 0.41 / 0.56 | 18,251 / 52,530 | 91% (88%) |

Steady bands gained the most fans, because they no longer lose any to change.

## 9. Story shapes (tuned)

2,121 records, % with the shape.

| shape | before | after |
|---|---|---|
| two singles and little else | 0.3 | 0.3 |
| cult classic | 5 | 3 |
| breakthrough | 28 | 29 |
| difficult follow-up | 16 | 15 |
| late surprise favourite | 19 | 12 |
| obscure debut, no reviews | 1 | 1 |
| publication champions early | 24 | 21 |
| reassessed up | 36 | 13 |
| reassessed down | 0 | 6 |
| overlooked masterpiece | 10 | 8 |
| one-off, no era | 6 | 3 |
| fans won back | 39 | 4 |
| none | 11 | 36 |

Every shape appears, and none dominates. The most common, breakthrough, is on 29% of records (44% of records with any shape).

Other checks are unchanged:
- resonance is bigger than the tracklist swap on 7% of records (6% before);
- no format failures;
- no record went over the artist cap.

## Rule and tuning changes

Rules (all test-first; Sim tests 367 to 374):
- `Reassess`: two-sided rediscovery around `rediscoveryMid`; development compares eras by their records.
- `ChangeModel.FeltFor` (used by `Listening`): album and EP tracks are felt as their record; a song on its own is felt past `songFree`.
- `IdentityWeek`: the first record joins a singles-only era; eras compared by records; singles get `singleSlack` and never end a change in progress.
- `AlbumWeek.SurpriseFavourite`: margin and first-weeks window.
- `Press.Taste`: blended ears per track, plus a filler cost. `AlbumAppeal.Peak` was factored out for it.

New and changed S3 values (C# defaults and `tuning.json`, mirror tests pass):

| value | before | after |
|---|---|---|
| album.reassess.rediscoveryMid | (new) | 0.42 |
| album.surpriseMargin | (new) | 4.0 |
| album.surpriseWeeks | (new) | 26 |
| album.press.fillerWeight | (new) | 0.3 |
| album.press.fillerFree | (new) | 0.2 |
| album.change.songFree | (new) | 2.6 |
| album.identity.singleSlack | (new) | 0.6 |
| album.eraDistance | 2.0 | 1.7 |
| publications: static-hum | | folk reach 0.02, likes consistency |
| publications: long-field | | leans to atmosphere 0.2 |

GigSim: `--diag` (CareerAlbumDiag.cs, plus a `Player.OnContinue` hook), the new devoted measure, and the looser two-singles count. The tools-only `InternalsVisibleTo GigSim` was added to the Sim project.

Not touched: almost every record is still reviewed (92 to 100%), even underground and unpromoted ones. That is S2/S3 review reach, so it is left for the design pass.

## For Yaniv and ChatGPT

1. **Should an atmospheric record have a press home?** Shoegaze is the one approach whose acclaim stays apart from the others (median 0.22). Its songs fit folk best, and folk publications don't value atmosphere. Small publication tweaks barely moved it. *Recommendation:* add one made-up publication that champions atmospheric, slow, consistent records across indie and folk, rather than bending the existing ones.
2. **How common should a surprise favourite be?** Now 31% of records (punk and eclectic over 60%, because they have many tracks). *Recommendation:* about one record in four or five. Count a favourite only on records that had advance singles, and raise the margin with track count. Records with no singles would then show "the fans' favourite" as an ordinary fact, not a surprise.
3. **Should reassessment favour going up?** Now 13% up and 6% down. *Recommendation:* keep up ahead. Time is kind to records people still find, and that reads better in a career. But "down" should stay a real story for records that were hyped and then forgotten.
4. **"Debut with two singles and little else" is 0.3%.** The album model lifts every track once fans hear the record. *Recommendation:* keep the model and let the shape be rare. If the story matters, use the looser test (rest under half the singles, 4% of debuts with two early singles).
5. **The Q7 devoted measure.** *Recommendation:* replace 1,000+ devoted with "40%+ of the band's fans are devoted (and 1,000+)". It separates the approaches (prog 91%, shoegaze 63%, punk and intimate 26%, eclectic and commercial 0%) and gives each its own strength. Every approach still succeeds in 89 to 100% of seeds.
