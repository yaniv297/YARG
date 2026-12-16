# T146 Releases share the public's attention

**Status:** proposed (start after the T133 runs are read; Yaniv approves the numbers) · **Where:** Mac · **Depends on:** T133 · **Ruling:** DECISIONS "Pacing releases"

**Problem (T133, one excellent indie band, five years):** an album every month reaches 587k people and 21M plays per album; one a year reaches 66k and 13M. Records hardly compete.

**What the code does today**
- Shared already: the band's own fans split their attention between fresh releases (`FollowRates`, attentionSplit 2). Someone who met the band on another record and didn't become a fan converts at 30% (`repeatConversion`). Fans are counted once.
- Not shared: every recording and every album draws from its own full pool of the public (`unheard = world - fans - this record's listeners`), with its own word of mouth, sparks and spill. Press: a publication that has reviewed the band before gets *more* likely to review the next one (`memory`), however recent. So each record gets a complete new public, and a bigger following starts each one higher.

**Proposed**
1. One public per band and scene: the band's fresh records share what strangers hear from it each week (contacts, word of mouth, sparks), by how strong and how new each is. A great new song still takes most of it.
2. Press: a publication that reviewed the band a few months ago is less likely to review the next record, fading over about a year.
3. A good record keeps its share while it is still growing, so supporting it pays (gigs, a later single, promotion; tours with S5).
4. No limit on releases, no penalty on quality.

**Done when:**
- [ ] A single record, alone, does exactly what it does today (same numbers), so hit frequency stays as approved
- [ ] An album every month does clearly worse per album, and no better overall than one every 6-12 months
- [ ] Two albums a year can still be a good career; one every two years gets more from each album
- [ ] A remarkable song still breaks through in a crowded year
- [ ] T133 pacing and singles runs repeated, before and after
