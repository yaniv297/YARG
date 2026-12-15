# CareerSim part 1: the fan model before and after T78-T89 (2026-12-16)

Part 1 of 2. Weekly-gigging careers on today's code against the code just before T78 (commit a69bce7), same seeds. Part 2 (balanced booking, monthly and studio-first gigging, album routes) follows.

**Read this as old against new for the fan model, not as realistic careers.** Both runs use the old CareerSim player, which books the biggest room that accepts (about twice its draw) and so rarely sells a room out. The studio-first diagnostic below shows why that matters, and part 2 uses a sensible player.

## How it was run

- 7 scenes x 13 approaches x 10 seeds, 5 years, ~93% played; one scene per run (memory).
- `GigSim career --scenes <scene> --seeds 10 --scene-table`, today's build and the a69bce7 build with the same reporting code.
- Today's code adds: T78 (live favourites heard sooner), T87 (fan tiers), T88 (fans climb through meaningful encounters; album fans' depth from attachment), T89 (dormancy). Also the power pop move to indie.
- Single choice: `GigSim choice --seeds 100`, with and without `--no-head-start`.

## 1. The fan mix changed as intended; the live side slowed a little

| scene | London fans, old > new | gig attendance, old > new | devoted share, old > new |
|---|---|---|---|
| folk | 3,888 > 3,822 | 893 > 691 | 89% > 54% |
| indie | 8,113 > 8,505 | 2,073 > 1,786 | 89% > 61% |
| rock | 8,904 > 9,439 | 2,144 > 1,832 | 88% > 61% |
| pop | 6,896 > 7,576 | 1,432 > 1,305 | 89% > 47% |
| punk | 6,337 > 5,877 | 1,449 > 1,042 | 91% > 53% |
| metal | 3,903 > 3,969 | 1,081 > 976 | 89% > 57% |
| prog | 3,979 > 3,789 | 871 > 625 | 88% > 43% |

- **Devotion is no longer automatic.** Nearly every fan used to end up devoted within five years (88 to 91% everywhere). Now it's 43 to 61%: the other fans are casual or established. This is what the FANS spec asked for.
- **Fan numbers are about the same** (within about 10% in every scene).
- **Gig attendance is down 10 to 30%,** because established fans come less often than devoted ones did, and dormant fans rarely. Punk and prog drop most.

## 2. Room sizes over time (old player, so mostly half-full rooms)

Medians over the seven scenes, per approach.

| approach | months to first sell-out of a room up to 1,000, old > new | careers selling out a 2,500 room, old > new | careers selling out a 5,000 room, old > new | all listens over 5 years, old > new |
|---|---|---|---|---|
| live only | 16 > 22 | 100% > 90% | 30% > 10% | none |
| quarterly singles | 14 > 16 | 100% > 100% | 80% > 60% | 2.7M > 4.1M |
| one big single | 15 > 18 | 100% > 100% | 30% > 20% | 0.41M > 0.41M |
| frequent singles | 14 > 16 | 100% > 100% | 100% > 60% | 8.6M > 9.7M |
| live favourites | 14 > 16 | 100% > 100% | 90% > 50% | 4.2M > 4.2M |
| inconsistent | 20 > 23 | 100% > 80% | 40% > 10% | 2.3M > 1.9M |
| yearly big single | 15 > 18 | 100% > 100% | 80% > 30% | 2.5M > 2.2M |

- **The first full room comes 2 to 6 months later,** live-only bands slowest (16 to 22 months).
- **The biggest rooms are rarer,** about half as many careers sell out a 5,000 room. Expected: fewer devoted fans come to every show.
- **The record side held up or grew:** listens are the same or higher for most approaches.
- **Underground bands** (small rooms only) still never sell out a 1,000 room, by design.

## 3. Studio first: records do build ticket demand

One indie band starting its live career with London fans from records, 14 gigs:

| record fans | ambitious player (books the biggest room that accepts) | balanced player (books rooms it expects about three-quarters full) |
|---|---|---|
| 0 | 80 to 150 people in 200 to 350 rooms, never full | 20 to 40 people in 70 to 120 pubs, never full |
| 500 | about 400 in 800 rooms, half full | sells out the 200-capacity Lexington at gig 1; Camden Assembly, Water Rats, Moth Club after |
| 2,000 | about 1,000 in 1,500 to 2,000 rooms | sells out the 800-capacity Scala at gig 1, and most shows after |
| 5,000 | about 2,500 in 3,300 rooms | sells out KOKO, Shepherd's Bush Empire, the Astoria |

- **The audience model is fine:** record fans turn into demand (500 fans give about 300 to 450 people wanting a ticket), and venues accept an untested band with fans.
- **The CareerSim player was the problem:** it booked rooms twice its draw. That alone explains "no early small sell-outs" and "studio first is slow".
- **The real design gap:** from zero, playing bigger rooms grows a band faster (more walk-in regulars), and nothing rewards a packed small room. Spec PACKED-rooms (T97-T98) answers that.

## 4. Live favourites: the head start barely registers

| pick (700 bands, ten mastered songs each) | median peak | beats the band's typical song | best of ten | flop |
|---|---|---|---|---|
| live favourite, with the head start (T78) | 3,572 | 80% | 28% | 4% |
| live favourite, without it | 3,548 | 80% | 28% | 4% |
| best fit | 2,408 | 64% | 15% | 8% |
| random | 1,795 | 49% | 10% | 15% |

- **T78 works but hardly matters here:** the band's fans hear a new single anyway, so hearing it sooner adds about 1% to the peak. Nearly all of the live favourite's lead still comes from the song itself.
- **If live familiarity should matter more,** it has to reach people beyond the band's fans: fans who loved it live bringing friends, or locals who heard it at gigs looking it up. Today only the band's fans get the head start.

## Not yet checked

- Album outcomes on the new code, and single choice at correlation 0.8: in the queue after part 2.
- Hiatus, comeback and the six FANS strategies: T95, after T90-T92.
