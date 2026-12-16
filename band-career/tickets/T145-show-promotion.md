# T145 Money: promoting a show

**Status:** done · **Where:** Mac · **Depends on:** T143, T144 · **Source:** DECISIONS "Tickets and what money is for" (Yaniv, 12-16)

`Career.PromoteShow(state, bookingId, pounds)` any time before a booked show, in any amount, more than once; `ShowPromoForecast` shows the crowd before paying. Newcomers = `showPromoReach` 2 x pounds ^ 0.7 x fit, spread over the scenes the band suits; casual fans up to +25%. No cap, diminishing; money spent on other shows here in the last 60 days counts as already spent. Not refunded on cancellation. Exposure only.

Results: an indie band that only gigs has 1,650 fans after 100 gigs; putting 10% of its money into each show, 3,900. Two years with a debut album, 5% per show: indie 4,000 / 3,900 fans -> 5,800 / 9,300; metal 2,300 / 1,700 -> 3,500 / 2,200; cash GBP 57k-134k -> 38k-143k. GigSim: `--showpromo 0.05` (share of the money available per show above a pub). Data: `sim-data/gigmoney-2026-12-16/`.

Left: GigSim picks the venue before it promotes, so part of the promotion is turned away at small venues. Screens: T134.
