# T78 Live familiarity helps a record's reach

**Status:** done 2026-12-16 (tests; numbers in the next choice run) · **Where:** Mac (needs dotnet) · **Depends on:** T52 · **Spec:** S2 records; DECISIONS "Overnight review: rulings (2026-12-16)"

Today a song's live history reaches the record only through the hidden live/recorded resonance correlation. Crowds who already know the song change nothing (reports/single-choice-2026-12-16.md, section 2). The ruling: live familiarity helps **reach**, not appeal.

- People in a city who know and like the song from gigs (`Known` x `Attachment`) are much more likely to hear the release in its **opening weeks** (extra early listeners from that city's band fans and regulars).
- They talk about it: a word-of-mouth boost in those weeks, scaled the same way.
- Whether each listener likes it is still the recording's own appeal. Nobody's liking is raised, and new audiences judge it without its live history.
- A small knob on each in `release` (tuning.json and the C# defaults).

**Done when:**
- [ ] Tests: a song played often to warm crowds gets more first-month listeners than the same song unheard, with the same like rate; an unknown song is unchanged
- [ ] The choice experiment's `--no-head-start` now shows a gap; report the live favourite's lead split into head start and correlation
- [ ] The live favourite still flops sometimes, and recording an unheard song is still a fair choice (the report says how often each happens)
- [ ] Record the numbers in the single-choice report
