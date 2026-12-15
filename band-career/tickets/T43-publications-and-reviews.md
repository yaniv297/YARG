# T43 Publications and reviews

**Status:** done · **Where:** Mac · **Depends on:** T42 · **Spec:** S3-albums "Publications and reviews"

Per release, each publication decides whether to review it (relevance in its scenes, memory of the band, interest to its taste, attention threshold; late reviews for growing records); its verdict from its taste over tracks and shape, album resonance, temperament, history and noise; quote-style lines in words; champions, souring and late discovery in publication memory; reviews as contacts in its scenes by reach and warmth. Critical attention kept separate from acclaim.

**Done when:**
- [x] An obscure band's debut can get no reviews; a known band's album gets several
- [x] Two publications can disagree on one record
- [x] A champion is likelier to review the next record; a great punk, pop or folk record can get top reviews

**Built 12-15:** `Rules/Albums/Press.cs` (`PressWeek.Run` on Mondays after the album tick; `Career.Reviews` summary with attention, readers and acclaim kept apart; `Career.ReviewChance` breakdown), review lines in `Rules/Words/AlbumWordTemplates.cs` (plain, fan and critic styles, five verdict bands: rave, warm, mixed, cool, pan), press tuning `album.press`. Events `Reviewed`, `Championed`, `Soured`. Release reception (`Standing.Reception`) = acclaim.
**Tests:** `Albums/AlbumPressTests.cs` (11 tests: the three checks above plus attention vs acclaim, lines vary, a champion can sour, late discovery, late reviews for growing records, reviews bring listeners but not liking, same save same reviews), `AlbumLiveTests.RealPressHearsRealRecordsThroughTheirScenes`, WordsTests fills.

**Choices made:**
- Only EPs and albums get reviewed; singles don't.
- Chance to review = logistic(relevance + memory + interest - threshold): relevance from the band's fans where it reaches (by reach), buzz and how far advance singles caught on; memory = champion or reviewed before; interest = how far the record is from its taste. Release week decides; publications that passed may come back while the record is still growing (late reviews, at `lateFactor` of the chance, up to `lateWeeks`).
- Verdict = logistic over its taste (its scenes' album appeal + its shape and attribute leanings + album resonance) with generosity, contrarianism (harsher on big bands), fashion (follows hype), history and loyalty, and noise.
- Champion: a warm review (`championVerdict`) of a band it found early (relevance under `championRelevance`) or as its first review of them. Souring: a champion whose verdict without loyalty falls under `sourBelow`.
- Review exposure: readers = reach x `readShare` x warmth (min `warmthMin`) into the album's pending contacts in that scene. It brings listeners; it never changes liking.
- Artistic reputation isn't in relevance yet (T44).
- Placeholders: all `album.press` numbers. Live-data check 12-15 moved `verdictMid` 0.3 to 0.22, `verdictWidth` 0.06 to 0.08 and `interestWeight` 0.5 to 1.0, so a record of strong punk songs gets raves from punk zines and cooler words from broad outlets, and off-genre zines rarely pick up obscure records.

**Left:** reviews in the inbox and the story (T47); regional press (T103). Artistic reputation now feeds relevance (T44); the difficult follow-up docks verdicts (T46, `press.stakesWeight`).
