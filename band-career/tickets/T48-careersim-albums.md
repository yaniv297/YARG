# T48 CareerSim albums

**Status:** done (measures; three checks flagged for T49) · **Where:** Mac (needs dotnet) · **Depends on:** T47, T34 · **Spec:** S3-albums "CareerSim"

Album strategies (debut after singles, album every 18 months with advance singles, EP route, albums only, underground, inconsistent, reinvention, one-hit follow-up) and the seven Q7 approaches built from rated songs. Reports outcome distributions and counts of the story shapes.

**Done when:**
- [ ] Each Q7 approach succeeds in some seeds and none has an inherent artistic advantage (succeeds: yes, 97-100% of seeds; advantage: no, the eclectic double album's acclaim is clearly higher, flagged for T49)
- [ ] Every story shape appears somewhere, none dominates (none dominates; "reassessed down" never happens, flagged for T49)
- [x] Album resonance never outweighs the tracklist across seeds; the artist cap never blocks a Q7 album

**Built (band-career/tools/GigSim, CareerAlbums.cs plus hooks in CareerCmd.cs):**
- Album strategies:
  - `debut`: three quarterly singles, then a debut album with the last two on it, then an album every 18 months;
  - `every18`: an album every 18 months with two advance singles;
  - `eproute`: three EPs six months apart, then albums;
  - `albumsonly`: a yearly album, no singles;
  - `a-underground`: small rooms, no singles, no promotion;
  - `a-inconsistent`: breaks, random gaps, sizes and promotion;
  - `a-reinvention`: another scene's songs halfway through;
  - `a-followup`: after a hit, the next record comes at once, made of songs that sound like the hit.
- The seven Q7 approaches (`q7-punk`, `q7-prog`, `q7-eclectic`, `q7-shoegaze`, `q7-commercial`, `q7-intimate`, `q7-reinvent`):
  - built from rated library songs by attributes and length (punk 3.3 minutes or less, prog 6 minutes or more);
  - each band's home is the scene its songs fit best;
  - the eclectic double takes 20 tracks round-robin over every scene's best songs;
  - the commercial record has three promoted advance singles;
  - q7-reinvent's second record moves to the scene furthest from its first.
- Group names `--strategies albums`, `q7`, `s2`.
- Records are recorded in the days between booked gigs (studio sessions never overwrite a gig). Advance singles come out three weeks apart on `c.EarliestRelease` Fridays, and the record three weeks after the last one.
- Report sections:
  - outcome distributions per strategy (acclaim and record peaks as p10 to p90, committed listeners, fans, buckets);
  - story shape counts and examples;
  - surprise favourite positions, eras, one-offs, fans drifting and returning;
  - album news per career-year in the inbox;
  - the resonance check;
  - format failures and the artist cap;
  - Q7 success rates and acclaim overlap.
- S2 runs unchanged: the punk/folk quarterly smoke test matches the T47 build exactly.

**Report:** reports/careersim-albums-2026-12-16.md (7 scenes, albums + Q7 + quarterly, 5 seeds, 5 years, 560 careers, 140 s).

**Choices made:**
- Shapes are CareerSim's own measures, for reporting only. The definitions are in the report table: breakthrough means the record and its new songs doubled the band's following, and late favourite means track 7 or later.
- Resonance check: the same record with its songs swapped for the middle-fitting rated songs of its best scene, compared on the appeal parts. The appeal drives outcomes, so the parts are compared rather than rerunning careers.
- Q7 success: acclaim 0.70+, 1,000+ devoted fans, or a breakthrough (the shape, or a 25k+ week).
- For Q7 the scene list only varies the seed (seed + 100 x scene index), since the approach picks its home.

**Left (T49):**
- reassessment never moves a record down (0 of 2,124);
- the eclectic double album has an acclaim advantage and shoegaze sits low;
- "fans drifting" messages reach 92% of careers;
- eras are rare (6%);
- surprise favourites are on 55% of records;
- "debut with two singles and little else" is very rare (0.3%);
- the 1,000-devoted success bar is too low to tell approaches apart.

