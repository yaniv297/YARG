# Future roadmap (ChatGPT via Yaniv, 2026-12-15): proposed, not agreed

S1 to S5 are agreed. S6 onwards is ChatGPT's suggested order for later grilling.

| Stage | Theme | Covers |
|---|---|---|
| S1 | Live career | gigs, venues, mastery, audiences |
| S2 | Recorded music | singles, discovery, promotion, song popularity |
| S3 | Albums | discography, critics, artistic evolution |
| S4 | A living world | events, opportunities, characters, relationships |
| S5 | The road | cities, tours, festivals, international audiences |
| S6 | The music industry | labels, contracts, producers, studios, management |
| S7 | The business | royalties, budgets, merchandise, money decisions |
| S8 | The wider world | charts (your band, fictional artists and real artists' world-catalogue releases), awards, competing artists, the world catalogue |
| S9 | Legacy | reissues, live albums, anniversaries, career retrospectives |

The five biggest open ideas, in ChatGPT's order: labels and artistic freedom; producers and recording philosophy; the economy; charts, awards and competition; a changing musical world (the least discussed and maybe the most valuable: two similar bands get different careers because they came up in different climates).

## Notes per area
- **Labels:** when labels get interested; indie vs major vs staying independent as different offers, not an upgrade path; competing offers; advances, budgets, royalties; pressure for a commercial single; creative control; being dropped; leaving; who owns the recordings.
- **Producers:** contrasting philosophies (raw, polished, atmospheric, experimental, intimate, rhythm-led, expansive), as archetypes, not real people. A raw punk record may do better cheap. **We play existing recordings, so production changes the fictional presentation and reception, never the sound.**
- **Money:** income (gig fees, tickets, streaming, physical, merch, licensing, advances, festivals) and costs (studio, producers, promotion, touring, gear, management, distribution, crew). The point is choosing what to spend on, not accounting.
- **Charts and awards:** weekly charts per market and genre with believable competition, without simulating the whole real industry. Since "Real songs in the music world" (Yaniv, 2026-12-15) the competition includes real artists releasing real songs from the world catalogue (the default protected catalogue: never a song from your library), next to fictional artists. Fictional equivalents of the Mercury, Grammys, specialist awards, year-end lists, certifications, readers' polls, decade lists. Losing is normal.
- **The wider world:** other bands rise, new scenes form, revivals happen, publications gain and lose influence, festivals appear. A lightweight model of competing releases and contemporaries, real and fictional, not thousands of fully simulated artists. Running musical trends were dropped (The Musical Universe, 2026-12-15): the world evolves without its tastes changing, and genre revivals are rare S4 events.
- **Band members:** levels from cosmetic up to internal politics. ChatGPT is sceptical: no member vetoing your album, no losing mastery because someone left. Light personality and history at most; personnel management optional.
- **Physical releases and merch:** formats, limited pressings, reissues, box sets; the debut becoming a collector's item.
- **More release formats:** live album (from real historic gig results), greatest hits, B-sides, rarities, deluxe, anniversary reissue, acoustic, split EP, double album, soundtrack, covers album.
- **The late game** should be new experiences, not bigger venues: choosing between major opportunities, generations of fans, commercial expectations, escaping your identity, headlining festivals, managing a legacy. Success buys creative freedom ("disappear for two years and make a bizarre experimental double record").
- **History and presentation:** full discography, every setlist and gig result, most and least played songs, release records, milestones, a touring map, relationships, reviews over time, an era timeline, and a generated retrospective like a band's Wikipedia article from what really happened in the save.
- **Play it first:** we haven't played the integrated game yet. On the laptop, playtesting with a guitar in hand comes before more design.

## Build-side notes (Claude)
- "A complete discography with personal rankings" clashes with Yaniv's ruling that there's no ranking feature (DECISIONS, S3 round 3). Keep the discography and stats, without a ranking screen, unless he changes his mind.
- Live albums from real gig results are cheap: every gig's songs, takes and reactions are already saved.
- Charts need competition to exist (S8): fictional artists plus real artists' world-catalogue releases. Without it a chart shows only your band, so charts wait for the wider world.
- **What the world catalogue needs (S8):**
  - **A data file** of real songs by real artists, larger than needed (2,000-3,000 to start is enough for years of charts, reviews and news). Where it comes from is open: per-artist top tracks from Last.fm, MusicBrainz release data, or ChatGPT drafts that Yaniv edits. It isn't only famous singles: the library already holds most big songs, so the world uses what's left, and deep cuts are welcome.
  - **A runtime exclusion** in the game against the scanned library (artist|title keys, like song keys), not against a snapshot, because Claude's copy of the library is out of date. The whole playable library is excluded, not just adopted songs.
  - **A per-save world-release log** by song key. History is kept: a song released in the save's world before its chart was added to the library stays released in that save, and is free in any new career.
  - **The adoption check:** adopting a song reads the log, so a song already released by a real artist in this save can't be adopted as original material.
  - **Real albums only when no track conflicts:** a real album title only when none of its tracks is in the player catalogue; otherwise the album stays abstract (no tracklist). Singles come first. Fictional artists can have full singles and albums.
  - **Success from the save, not real fame:** a world song's success comes from the artist's career state and luck in the save, so an obscure Bowie song can become a hit in this alternate history.
  - **World options per save:** protected catalogue is the default and built first. Artists claiming library songs you haven't adopted is a save modifier that can be switched on (the shared musical universe; adopted songs stay protected), never the only way to play. The abstract world (real artists' releases stay unnamed) stays an option.
