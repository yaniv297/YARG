# CareerSim part 2: career rhythms with a sensible player (2026-12-16)

Part 2 of 2. Same fan model as part 1's "new" code (T78-T89), but with a **balanced** booking player (books the biggest room it expects about three-quarters full) and three gig rhythms. Packed rooms (T97), T90-T92 and the money ledger (T127) came later and are **not** in these runs.

## How it was run

- 7 scenes x 10 seeds, 5 years, ~93% played; one scene per run.
- `GigSim career --scenes <scene> --seeds 10 --booking balanced` with `--gigs weekly | monthly | studiofirst`, the 13 single approaches; `--strategies albums` for the 8 album routes; `--booking conservative` for indie, punk and folk.
- Medians over the seven scenes. "x%/Nmo" = share of careers that got there / median months from the start among those that did. Weekly gigging is about 4.3 gigs a month (about 250 gigs in five years).

## 1. Weekly gigs: the first full room takes about 20 months

| approach | sold out a room up to 150 | up to 1,000 | up to 2,500 | first crowd of 100 | first crowd of 250 |
|---|---|---|---|---|---|
| live only | 30%, 30 mo | 30%, 49 mo | 0% | 19 mo | 30% of bands, 30 mo |
| quarterly singles | 100%, 20 mo | 100%, 31 mo | 60%, 43 mo | 10 mo | 21 mo |
| frequent singles | 100%, 24 mo | 100%, 29 mo | 60%, 40 mo | 12 mo | 22 mo |
| one big single | 100%, 22 mo | 90%, 36 mo | 10%, 49 mo | 14 mo | 27 mo |
| live favourites | 100%, 20 mo | 100%, 37 mo | 40%, 37 mo | 9 mo | 21 mo |
| niche | 100%, 19 mo | 100%, 26 mo | 50%, 39 mo | 10 mo | 19 mo |
| underground (small rooms only) | 100%, 25 mo | 0% | 0% | 16 mo | 27 mo |
| inconsistent | 100%, 30 mo | 70%, 42 mo | 20%, 52 mo | 20 mo | 33 mo |

- **Far from the agreed targets.** The first small sell-out comes at about 20 months, roughly 85 gigs; the target is gig 10-20 (two to five months). The first crowd of 100 takes about 10 months (about 43 gigs). The early career is four to six times too slow.
- **Live only stalls as Yaniv wanted, but too low:** 30% ever fill a 150 room in five years; most never play to 250. "Modest" was the intent, not "hopeless".
- The rest of the curve looks reasonable: a 1,000 room in two and a half years, a 2,500 room for about half the bands in year three or four.

## 2. Monthly gigs: the career doesn't start

| approach | sold out a 150 room | first crowd of 100 | singles in five years |
|---|---|---|---|
| quarterly singles | 10% | 10% of bands, about 4 years | 2 |
| frequent singles | 10% | 10%, about 4 years | 3 |
| live favourites | 30% | 20%, about 2 years | 2 |
| live only, one big single, yearly big single | 0% | 0% | 0-1 |

- **Almost nothing happens.** A pub nets about £20; a single costs £400 plus promotion; with £500 to start and no other income, a monthly band releases two or three singles in five years and barely grows. This is the undesigned economy (fixed by MONEY: day jobs are now in, T127; record income, cheap recording and venue deals to come).

## 3. Studio first: still slower than gigging from day one

| approach | sold out a 150 room | up to 1,000 | first crowd of 100 |
|---|---|---|---|
| quarterly singles | 100%, 35 mo | 100%, 42 mo | 21 mo |
| frequent singles | 90%, 37 mo | 80%, 41 mo | 25 mo |
| live favourites | 100%, 32 mo | 90%, 38 mo | 20 mo |

- Gigs start at month 12, and the first full room still takes nearly two more years, longer than for bands who gigged from the start. A year of records builds fans mostly outside London (only about 15% of record fans live there) and in small numbers, so the first gigs don't fill. Records should lean local early (ruling: through how they're found).

## 4. Album routes are the healthiest

| route | sold out a 150 room | up to 1,000 | up to 2,500 | records |
|---|---|---|---|---|
| EP route | 100%, 14 mo | 100%, 19 mo | 100%, 31 mo | 9 singles, 6 EPs and albums |
| debut album | 100%, 18 mo | 100%, 19 mo | 90%, 33 mo | 5 singles, 3 |
| album every 18 months | 100%, 21 mo | 100%, 22 mo | 80%, 25 mo | 8, 4 |
| albums only | 100%, 21 mo | 100%, 24 mo | 80%, 28 mo | 0, 5 |
| underground albums | 100%, 21 mo | 0% | 0% | 0, 4 |

- Albums make bigger jumps: once a band sells out a 150 room, a 1,000 room follows within months. The EP route is the fastest career in the whole run. Still the same slow start as everyone else.

## 5. Booking style: balanced beats conservative everywhere

Indie, punk, folk; share of careers / months:

| approach | conservative: 400 / 1,000 / 2,500 | balanced: 400 / 1,000 / 2,500 |
|---|---|---|
| quarterly | 100%, 20 / 80%, 42 / 20%, 49 | 100%, 20 / 100%, 35 / 60%, 43 |
| frequent | 100%, 21 / 90%, 28 / 40%, 54 | 100%, 21 / 100%, 24 / 60%, 43 |
| live favourites | 100%, 21 / 80%, 41 / 10%, 33 | 100%, 20 / 100%, 39 / 40%, 37 |
| live only | 30%, 31 / 0% / 0% | 50%, 30 / 40%, 50 / 20%, 57 |

- Booking rooms you're sure to sell out never pays off: no reward for a packed room existed in these runs. Packed rooms (T97, now built) are meant to give the careful style its own advantages; the booking check (T98) will test it.

## What to do

1. **The early career, first:** the biggest lever is how fast gigs turn new faces into fans and how word spreads between gigs (today about 43 gigs to a crowd of 100). Packed rooms help at the margins only.
2. **Money (in progress):** day jobs are in; record income, cheap home recording and venue deals next. Monthly gigging should then afford records.
3. **Records lean local early**, through how they're found (local radio, friends, local press).
4. **Then re-run:** weekly, monthly, studio first and album routes with every new piece in, reported by effort (20, 50, 100, 250 songs played) as well as months.
