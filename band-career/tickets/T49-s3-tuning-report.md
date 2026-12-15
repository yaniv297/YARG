# T49 S3 tuning report

**Status:** Mac part done, waiting on Yaniv + ChatGPT · **Where:** Mac, then Yaniv + ChatGPT · **Depends on:** T48

Tune the `album` numbers and publications with CareerSim; write `reports/careersim-albums-<date>.md` for the vision side.

**Done when:**
- [x] The seven T48 flags worked through: rules fixed test-first where a rule misbehaved, S3 placeholders tuned
- [x] Report with before and after for each flag, outcomes, story shapes, Q7 success (old and new measure) and acclaim overlap
- [ ] Yaniv + ChatGPT answer the design questions at the end of the report

**Built (Mac):**
- Reassessment goes both ways: rediscovery is measured against the usual trickle (`album.reassess.rediscoveryMid` 0.42). Up 36% / down 0% became up 13% / down 6%.
- Press hears each track once with all of a publication's ears blended, plus a small filler cost (`album.press.fillerWeight` 0.3, `fillerFree` 0.2). The eclectic double's acclaim median went from 0.73 to 0.41. Non-overlapping acclaim pairs went from 8 to 4, all with shoegaze.
- Felt change: EP and album tracks are felt as their record, and a song on its own only past `album.change.songFree` 2.6. "Fans drifting" went from 92% of careers to 11%, nearly all reinvention bands.
- Eras:
  - singles-only eras are joined by the first record;
  - eras are compared by their records;
  - singles get `album.identity.singleSlack` 0.6 and never end a change in progress;
  - `album.eraDistance` 2.0 to 1.7.
  - New eras went from 6% to 11% of careers (q7-reinvent 86%, a-reinvention 57%, steady bands 0 to 6%).
- Surprise favourite: 4x the best single's engaged listeners (`album.surpriseMargin`), within the first 26 weeks (`album.surpriseWeeks`). It went from 55% of records to 31%.
- publications.json: static-hum (folk reach 0.02, likes consistency) and long-field (leans to atmosphere).
- GigSim:
  - `--diag` (CareerAlbumDiag.cs);
  - Q7 new devoted measure (40%+ of fans devoted, and 1,000+);
  - looser two-singles count.
- Tests: Sim 374 (7 new), Save 36.

**Report:** reports/careersim-albums-2026-12-16-tuned.md (the first report, careersim-albums-2026-12-16.md, is kept as is).

**Choices made:**
- No S1/S2 values touched. `songFree` also helps quarterly singles bands (elsewhere fans 3,583 to 4,347), back towards the S2 report's numbers.
- "Two singles and little else" left rare (0.3%); a looser measure gives 4% of debuts. It's a design question.
- Review reach (almost every record reviewed) not touched; it's an S2/S3 reach question.

**Left (Yaniv + ChatGPT), five questions in the report:**
- a press home for atmospheric records (shoegaze acclaim stays low);
- how common surprise favourites should be;
- whether reassessment should favour going up;
- whether "two singles and little else" should stay rare;
- adopt the 40%-devoted measure for Q7 success.
